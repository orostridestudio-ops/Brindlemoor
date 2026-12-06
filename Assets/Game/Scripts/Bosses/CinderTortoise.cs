using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera boss: the Cinder Tortoise, a tortoise as big as a cottage with a volcano on its back. Its
    /// shell turns every blow (a clink and sparks) - only its head, laid down, can be hurt: after an eruption it is
    /// spent (the crater dark, head flat on the floor: the opening), and while it drinks from a lava pool at the side
    /// of its hall it has its head down too. A bomb takes its point any time. Its moves, in random order:
    /// - Stomp: it rears a front foot (the tell) and brings it down: a shockwave runs along the floor both ways (2):
    ///   jump it. Below half health it stomps twice.
    /// - Eruption: the crater glows and smokes (the tell) while glowing marks show on the floor round the player;
    ///   then it throws a lava bomb onto each mark (2), and each mark burns a moment after. Then it is spent.
    /// - Snap: with the player close in front of its head it pulls its head into its shell (the tell), then shoots
    ///   its neck out along the floor (2): step back out of reach. Its neck lies on the floor after - an opening.
    /// When its crater is empty (two eruptions) it walks to the nearer side pool and drinks (it refills the crater).
    /// It walks slowly after the player meanwhile; touching it does nothing. Lava does not burn it.
    /// </summary>
    public class CinderTortoise : Boss
    {
        public float walkSpeed = 1.2f;
        public float idleTime = 1.4f;
        [Header("Stomp")]
        public float stompTell = 0.65f;
        public float shockSpeed = 8f;
        public float stompReach = 9f;
        [Header("Eruption")]
        public float eruptTell = 0.9f;
        public float eruptTime = 0.5f;
        [Tooltip("Seconds a bomb is in the air.")] public float bombFlight = 0.85f;
        public string bombId = "lavabomb";
        public string markId = "lavamark";
        public int bombs = 3, bombsLow = 5;
        public float bombSpacing = 3f;
        [Tooltip("Eruptions before the crater is empty and it goes to drink.")] public int ammo = 2;
        [Header("Snap")]
        public float snapTell = 0.55f;
        [Tooltip("Cells in front of its shell its bite reaches.")] public float snapReach = 2f;
        public int snapDamage = 2;
        [Tooltip("Seconds its neck lies on the floor after the snap (an opening).")] public float snapRest = 1.1f;
        [Header("Openings")]
        [Tooltip("Seconds it lies spent after an eruption (head on the floor): the opening.")] public float spentTime = 2.6f;
        [Tooltip("Seconds it drinks at a pool (head down): an opening too.")] public float drinkTime = 1.8f;
        [Tooltip("Pictures: standing, walking, crater glowing (tell), erupting, drinking, foot raised (stomp tell), spent, head drawn in (snap tell).")] public Sprite[] frames;

        public enum State { Walk, StompTell, Stomp, EruptTell, Erupt, Spent, GoDrink, Drink, SnapTell, Snap, SnapRest }
        public State Now { get; private set; }
        float timer, floorY, step;
        int ammoLeft, stompsLeft;
        float drinkX; int drinkDir;
        bool bit;
        readonly float[] spots = new float[8];
        int spotCount;

        /// <summary>Tests: no move of its own choosing; StompNow / EruptNow / DrinkNow start one.</summary>
        [System.NonSerialized] public bool holdMoves;
        /// <summary>Its head is down (spent or drinking): the player's blows count.</summary>
        public bool Open => Now == State.Spent || Now == State.Drink || Now == State.SnapRest;
        public bool Spent => Now == State.Spent;
        public bool Drinking => Now == State.Drink;
        public int Ammo => ammoLeft;
        public bool SnapTelling => Now == State.SnapTell;
        public bool Snapping => Now == State.Snap;
        public bool NeckDown => Now == State.SnapRest;
        /// <summary>Where its bite reaches: in front of its shell, low.</summary>
        public Rect SnapBox => new Rect(facing > 0 ? pos.x + size.x * 0.5f - 0.3f : pos.x - size.x * 0.5f - snapReach, floorY, snapReach + 0.3f, 2.2f);
        public int ShellBlocks { get; private set; }
        public float FloorY => floorY;
        public override bool LavaProof => true;
        public override bool Attacking => false;              // the shockwave and the bombs do the harm
        public override int ContactDamage => 0;

        public void StompNow() { Now = State.StompTell; timer = stompTell; stompsLeft = HealthFraction < 0.5f ? 2 : 1; Tell(); Sfx.Play("toad", pos, 1f, 0.35f); }
        public void EruptNow() { if (ammoLeft <= 0) { DrinkNow(); return; } Now = State.EruptTell; timer = eruptTell; Tell(); MarkSpots(); Sfx.Play("lava_hiss", pos, 1f, 0.5f); }
        public void SnapNow() { Now = State.SnapTell; timer = snapTell; bit = false; Tell(); Sfx.Play("lava_hiss", pos, 0.9f, 0.8f); }
        public void DrinkNow() { if (!FindPool()) { ammoLeft = ammo; Now = State.Walk; timer = Rest(idleTime); return; } Now = State.GoDrink; timer = 8f; }

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            floorY = pos.y;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            Now = State.Walk; timer = 2f;
            ammoLeft = ammo;
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            bool fromPlayer = d.type == DamageType.Whip || d.type == DamageType.Stomp || d.type == DamageType.Thrown;
            if (fromPlayer && !Open)
            {
                // the shell turns it
                ShellBlocks++;
                Sfx.Play("metal_clank", pos, 0.6f, 0.7f);
                Fx.Sparks(new Vector2(Mathf.Clamp(d.source != null ? d.source.pos.x : pos.x, pos.x - size.x * 0.5f, pos.x + size.x * 0.5f), pos.y + size.y * 0.7f), new Color(1f, 0.7f, 0.3f), 6, 3f);
                return false;
            }
            return base.TakeDamage(d);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;
            var p = Target;
            timer -= dt;
            float want = 0f;
            switch (Now)
            {
                case State.Walk:
                    if (p != null)
                    {
                        float dx = p.pos.x - pos.x;
                        if (Mathf.Abs(dx) > 1f) facing = dx > 0f ? 1 : -1;
                        if (Mathf.Abs(dx) > size.x * 0.5f + 1f && !BlockedAhead(facing)) want = facing * walkSpeed;
                    }
                    if (timer <= 0f && p != null && !holdMoves)
                    {
                        bool near = Mathf.Abs(p.pos.x - pos.x) < stompReach;
                        float ahead = (p.pos.x - pos.x) * facing - size.x * 0.5f;      // how far in front of its shell
                        bool inFront = ahead > -0.5f && ahead < snapReach + 0.5f;
                        switch (NextMove(0, 0, 1, 2))
                        {
                            case 0: case 1: if (near) StompNow(); else EruptNow(); break;
                            case 2: EruptNow(); break;
                            default: if (inFront) SnapNow(); else if (near) StompNow(); else EruptNow(); break;
                        }
                    }
                    break;
                case State.StompTell:
                    if (timer <= 0f)
                    {
                        Shockwave(shockSpeed, new Color(1f, 0.55f, 0.2f));
                        // the weight of it: the hall shakes, rock flies up off the floor both ways, a flash of the lava
                        float fx = pos.x + facing * (size.x * 0.5f - 0.6f);
                        Fx.Shake(0.85f);
                        Fx.Dust(new Vector2(fx, floorY), 14); Fx.Debris(new Vector2(fx, floorY + 0.2f), new Color(0.3f, 0.24f, 0.22f), 12);
                        Fx.Debris(new Vector2(pos.x - size.x * 0.5f, floorY + 0.2f), new Color(0.3f, 0.24f, 0.22f), 6); Fx.Debris(new Vector2(pos.x + size.x * 0.5f, floorY + 0.2f), new Color(0.3f, 0.24f, 0.22f), 6);
                        Fx.Embers(new Vector2(fx, floorY + 0.3f), 10);
                        LevelLighting.Flash(new Vector2(fx, floorY + 0.5f), new Color(1f, 0.55f, 0.2f), 7f, 1.4f, 0.35f);
                        Sfx.Play("thud", pos, 1f, 0.45f); Sfx.Play("lava_burst", pos, 0.9f, 0.6f);
                        stompsLeft--;
                        Now = State.Stomp; timer = 0.45f;
                    }
                    break;
                case State.Stomp:
                    if (timer <= 0f)
                    {
                        if (stompsLeft > 0) { Now = State.StompTell; timer = stompTell * 0.8f; Tell(); }
                        else { Now = State.Walk; timer = Rest(idleTime); }
                    }
                    break;
                case State.EruptTell:
                    if (World.Frame % 4 == 0) Fx.Smoke(new Vector2(pos.x - facing * 0.4f, pos.y + size.y + 0.4f), 1);
                    if (timer <= 0f)
                    {
                        Throw();
                        ammoLeft--;
                        Now = State.Erupt; timer = eruptTime;
                        Fx.Shake(0.35f);
                        Sfx.Play("lava_burst", pos, 1f, 0.7f);
                    }
                    break;
                case State.Erupt:
                    if (timer <= 0f) { Now = State.Spent; timer = spentTime; Sfx.Play("lava_hiss", pos, 0.7f, 0.6f); }
                    break;
                case State.Spent:
                    if (timer <= 0f)
                    {
                        if (ammoLeft <= 0) DrinkNow();
                        else { Now = State.Walk; timer = Rest(idleTime); }
                    }
                    break;
                case State.SnapTell:
                    if (World.Frame % 6 == 0) Fx.Smoke(new Vector2(pos.x + facing * (size.x * 0.5f - 0.2f), pos.y + 1.6f), 1);
                    if (timer <= 0f) { Now = State.Snap; timer = 0.22f; Sfx.Play("toad", pos, 1f, 0.6f); }
                    break;
                case State.Snap:
                    if (!bit && p != null && SnapBox.Overlaps(p.Bounds))
                    {
                        bit = true;
                        p.TakeDamage(new DamageInfo(snapDamage, DamageType.Contact, this, new Vector2(facing * 6f, 4f), "a bite"));
                    }
                    if (timer <= 0f) { Now = State.SnapRest; timer = snapRest; Fx.Dust(new Vector2(pos.x + facing * (size.x * 0.5f + 1f), floorY), 6); Sfx.Play("thud", pos, 0.7f, 0.9f); }
                    break;
                case State.SnapRest:
                    if (timer <= 0f) { Now = State.Walk; timer = Rest(idleTime); }
                    break;
                case State.GoDrink:
                {
                    float dx = drinkX - pos.x;
                    facing = drinkDir;
                    if (Mathf.Abs(dx) > 0.15f) want = Mathf.Sign(dx) * walkSpeed * 1.6f;
                    if (Mathf.Abs(dx) <= 0.15f || timer <= 0f || (Mathf.Sign(dx) == drinkDir && BlockedAhead(drinkDir)))
                    {
                        Now = State.Drink; timer = drinkTime;
                        Sfx.Play("lava_hiss", pos, 0.8f, 0.4f);
                    }
                    break;
                }
                case State.Drink:
                    if (World.Frame % 5 == 0) Fx.Sparks(new Vector2(pos.x + drinkDir * (size.x * 0.5f + 0.6f), floorY), new Color(1f, 0.55f, 0.15f), 1, 2f);
                    if (timer <= 0f) { ammoLeft = ammo; Now = State.Walk; timer = Rest(idleTime); }
                    break;
            }
            if (grounded) vel.x = Mathf.MoveTowards(vel.x, want, 10f * dt);
            step += Mathf.Abs(vel.x) * dt;
            var b = StepPhysics(dt, gravity);
            if (b.landed) floorY = pos.y;
        }

        /// <summary>Glowing marks on the floor: under the player and to either side of them, every 'bombSpacing'.</summary>
        void MarkSpots()
        {
            var p = Target;
            float px = p != null ? p.pos.x : pos.x;
            int n = HealthFraction < 0.5f ? bombsLow : bombs;
            spotCount = 0;
            var g = World.Grid;
            for (int i = 0; i < n && spotCount < spots.Length; i++)
            {
                int ring = (i + 1) / 2, side = i % 2 == 1 ? 1 : -1;
                float x = Mathf.Floor(px + side * ring * bombSpacing) + 0.5f;
                int cx = Mathf.FloorToInt(x);
                if (cx < 1 || cx > g.Width - 2) continue;
                int y = FloorAt(cx);
                if (y < 0) continue;
                spots[spotCount++] = x;
                var m = World.SpawnById(markId, new Vector2(x, y)) as FirePatch;
                if (m != null) m.Arm(eruptTell + bombFlight, 1.1f);
            }
        }

        /// <summary>The open cell over the floor in column x, near the boss's own floor (-1: none, or lava).</summary>
        int FloorAt(int x)
        {
            var g = World.Grid;
            int fy = Mathf.RoundToInt(floorY);
            for (int y = fy + 3; y >= fy - 3; y--)
                if (y >= 1 && g.IsEmpty(x, y) && g.IsSolid(x, y - 1) && !g.IsLava(x, y)) return y;
            return -1;
        }

        void Throw()
        {
            var from = new Vector2(pos.x - facing * 0.4f, pos.y + size.y + 0.3f);
            for (int i = 0; i < spotCount; i++)
            {
                int y = FloorAt(Mathf.FloorToInt(spots[i]));
                if (y < 0) continue;
                var s = World.SpawnById(bombId, from) as BossShot;
                if (s == null) continue;
                s.owner = this;
                s.vel = Lob(from, new Vector2(spots[i], y + 0.2f), s.fall > 0f ? s.fall : 30f, bombFlight);
            }
        }

        /// <summary>The nearer lava pool along its floor: where to stand to drink from it.</summary>
        bool FindPool()
        {
            var g = World.Grid;
            float best = float.MaxValue; bool found = false;
            for (int i = 0; i < g.PoolCount; i++)
            {
                var pl = g.GetPool(i);
                if (!pl.lava || Mathf.Abs(pl.level - floorY) > 1.5f) continue;
                // stand beside it, on the side towards the hall
                bool left = pl.xMax + 1 <= pos.x;
                float x = left ? pl.xMax + 1 + size.x * 0.5f : pl.xMin - size.x * 0.5f;
                float d = Mathf.Abs(x - pos.x);
                if (d < best) { best = d; drinkX = x; drinkDir = left ? -1 : 1; found = true; }
            }
            return found;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 8) return;
            int f;
            switch (Now)
            {
                case State.StompTell: f = 5; break;
                case State.EruptTell: f = 2; break;
                case State.Erupt: f = 3; break;
                case State.Spent: f = 6; break;
                case State.Drink: f = 4; break;
                case State.SnapTell: f = 7; break;
                case State.Snap: case State.SnapRest: f = 6; break;
                default: f = Mathf.Abs(vel.x) > 0.1f && ((int)(step * 1.6f)) % 2 == 1 ? 1 : 0; break;
            }
            sr.sprite = frames[f];
            // (shaking on the tells; on the snap the whole beast lunges a little after its head)
            float x = Now == State.EruptTell || Now == State.SnapTell ? Mathf.Sin(Time.time * 50f) * 0.05f : Now == State.Snap ? facing * 0.5f : Now == State.SnapRest ? facing * 0.3f : 0f;
            sr.transform.localPosition = new Vector3(x, 0f, 0f);
        }
    }
}
