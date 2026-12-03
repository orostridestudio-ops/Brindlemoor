using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive boss: the Hive Queen, a bee as big as a cart, hanging in the air over her hall out of reach. Her moves
    /// come in random order (never the same twice running):
    /// - Dive (twice as often as the rest): she draws up and shivers (the tell), then stoops straight at where the
    ///   player stood (2). Her sting goes into the floor and holds her there a moment: the opening - strike her then.
    ///   Below half health she dives twice running.
    /// - Honey: she sweeps over the hall dropping globs of honey on the player and to either side of them (1); where
    ///   one lands a puddle spreads that slows whoever walks in it, and dries up a few seconds on.
    /// - Brood: she calls two worker bees (never more than three about).
    /// - Stingers: three stingers in a fan at the player.
    /// Touching her does nothing; only the dive, the stingers and the honey hurt.
    /// </summary>
    public class HiveQueen : Boss
    {
        [Tooltip("How high over the floor she hangs.")] public float hoverHeight = 4.4f;
        public float hoverSpeed = 4.5f;
        public float idleTime = 1.5f;
        [Header("Dive")]
        public float diveTell = 0.6f;
        [Tooltip("Speed of the stoop (the player runs at about 6.4).")] public float diveSpeed = 15f;
        [Tooltip("Seconds her sting holds her in the floor: the opening.")] public float stuckTime = 1.45f;
        public float climbSpeed = 5.5f;
        [Header("Honey")]
        public string honeyId = "queenhoney";
        public int globs = 3, globsLow = 4;
        public float globSpacing = 3f;
        public float globFlight = 0.85f;
        [Header("Brood")]
        public string broodId = "bee";
        public int broodCount = 2, broodMax = 3;
        [Header("Stingers")]
        public string stingerId = "stinger";
        public int stingers = 3;
        public float stingerSpeed = 9f;
        public float volleyTell = 0.5f;
        [Tooltip("Pictures: 0 / 1 hovering (wings), 2 diving, 3 stuck by the sting, 4 calling.")] public Sprite[] frames;

        enum State { Hover, DiveTell, Dive, Stuck, Climb, Honey, Brood, Volley }
        State state;
        float timer, floorY, flap, honeyX;
        int divesLeft, globsLeft, sweepDir;
        Vector2 diveTo;

        /// <summary>Tests: no move of her own choosing; DiveNow / HoneyNow / BroodNow / VolleyNow start one.</summary>
        [System.NonSerialized] public bool holdMoves;
        public bool Stuck => state == State.Stuck;
        public bool Diving => state == State.Dive;
        public bool Hovering => state == State.Hover;
        public bool Busy => state != State.Hover;
        public float FloorY => floorY;
        public override bool Attacking => state == State.Dive;
        public override int ContactDamage => Attacking ? contactDamage : 0;

        public void DiveNow() { divesLeft = HealthFraction < 0.5f ? 2 : 1; StartDiveTell(); }
        public void HoneyNow() => StartHoney(Target);
        public void BroodNow() { state = State.Brood; timer = 0.7f; Tell(); Sfx.Play("bee_buzz", pos, 1f, 0.6f); }
        public void VolleyNow() => StartVolley();

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            floorY = pos.y;
            pos.y += hoverHeight;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Hover; timer = 1.6f;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt, false)) return;      // busy answering a stomp
            var p = Target;
            timer -= dt;
            flap += dt * 14f;
            Vector2 want = Vector2.zero;
            switch (state)
            {
                case State.Hover:
                {
                    // over the player, a little to one side
                    float px = p != null ? p.pos.x : pos.x;
                    var spot = new Vector2(px + (pos.x >= px ? 1.8f : -1.8f), floorY + hoverHeight + Mathf.Sin(flap * 0.25f) * 0.3f);
                    want = (spot - pos) * 2.2f;
                    if (want.magnitude > hoverSpeed) want = want.normalized * hoverSpeed;
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f && p != null && !holdMoves)
                    {
                        switch (NextMove(0, 0, 1, 2, 3))
                        {
                            case 0: case 1: DiveNow(); break;
                            case 2: StartHoney(p); break;
                            case 3:
                                if (CountAlive<Shrike>() >= broodMax) { StartVolley(); break; }
                                BroodNow();
                                break;
                            default: StartVolley(); break;
                        }
                    }
                    break;
                }
                case State.DiveTell:
                    // draws up and shivers: the tell
                    want = new Vector2(Mathf.Sin(flap * 3f) * 2f, 0.8f);
                    if (p != null) { diveTo = p.Center; facing = diveTo.x >= pos.x ? 1 : -1; }
                    if (timer <= 0f)
                    {
                        state = State.Dive;
                        var d = diveTo - Center;
                        vel = (d.sqrMagnitude > 0.01f ? d.normalized : Vector2.down) * diveSpeed;
                        Sfx.Play("queen_dive", pos, 1f);
                    }
                    break;
                case State.Dive:
                    want = vel;
                    if (timer <= -1.2f) state = State.Climb;
                    break;
                case State.Stuck:
                    want = Vector2.zero; vel = Vector2.zero;
                    if (timer % 0.25f < dt) Fx.Dust(pos, 1);
                    if (timer <= 0f)
                    {
                        Fx.Dust(pos, 5);
                        state = State.Climb;          // (a second dive starts from up there too: never a flat lunge along the floor)
                    }
                    break;
                case State.Climb:
                    want = new Vector2(0f, climbSpeed);
                    if (pos.y >= floorY + hoverHeight - 0.2f)
                    {
                        if (divesLeft > 0 && p != null) StartDiveTell(0.5f);
                        else { state = State.Hover; timer = Rest(idleTime); }
                    }
                    break;
                case State.Honey:
                    // across the hall high up, dropping honey over the player and to either side of them
                    want = new Vector2(sweepDir * hoverSpeed * 1.3f, (floorY + hoverHeight + 0.8f - pos.y) * 2f);
                    facing = sweepDir;
                    if (timer <= 0f && globsLeft > 0)
                    {
                        DropGlob(p, (HealthFraction < 0.5f ? globsLow : globs) - globsLeft);
                        globsLeft--; timer = 0.22f;
                    }
                    if (globsLeft <= 0 && timer <= 0f) { state = State.Hover; timer = Rest(idleTime); }
                    break;
                case State.Brood:
                    want = new Vector2(0f, Mathf.Sin(flap) * 0.6f);
                    if (timer <= 0f)
                    {
                        int n = Mathf.Min(broodCount, broodMax - CountAlive<Shrike>());
                        for (int i = 0; i < n; i++)
                        {
                            var w = World.SpawnById(broodId, new Vector2(pos.x + (i == 0 ? -1f : 1f), pos.y + 0.3f)) as Enemy;
                            if (w != null) { w.summoned = true; w.goldDrop = 0; w.heartDropChance = 0f; }
                        }
                        Fx.Debris(Center, new Color(0.95f, 0.75f, 0.3f), 6);
                        state = State.Hover; timer = Rest(idleTime);
                    }
                    break;
                case State.Volley:
                    want = Vector2.zero;
                    if (timer <= 0f)
                    {
                        if (p != null) FanAt(new Vector2(pos.x, pos.y + 0.3f), p.Center, stingers, 14f, stingerSpeed, stingerId);
                        Sfx.Play("bee_dart", pos, 1f, 0.7f);
                        state = State.Hover; timer = Rest(idleTime);
                    }
                    break;
            }
            if (state != State.Dive && state != State.Stuck) vel = Vector2.MoveTowards(vel, want, 30f * dt);
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos; vel = b.vel;
            if (state == State.Dive && (b.landed || b.hitLeft || b.hitRight || pos.y <= floorY + 0.02f))
            {
                // the sting goes into the floor (or the wall): held there - the opening
                state = State.Stuck; timer = stuckTime; vel = Vector2.zero;
                divesLeft--;
                Fx.Shake(0.65f); Fx.Dust(pos, 14);
                Fx.Debris(new Vector2(pos.x, pos.y + 0.2f), new Color(0.98f, 0.82f, 0.45f), 14);
                Fx.Debris(new Vector2(pos.x, pos.y + 0.2f), HoneyCoat.Amber, 10);
                Sfx.Play("thud", pos, 1f, 0.8f);
                Sfx.Play("queen_dive", pos, 0.8f, 0.6f);
            }
            if (state == State.Honey && (b.hitLeft || b.hitRight)) { globsLeft = 0; timer = 0f; }
        }

        void StartDiveTell(float tell = -1f)
        {
            state = State.DiveTell; timer = tell > 0f ? tell : diveTell;
            Tell();
            Sfx.Play("bee_buzz", pos, 1f, 0.5f);
        }

        void StartVolley()
        {
            state = State.Volley; timer = volleyTell; Tell();
        }

        void StartHoney(PlayerController p)
        {
            state = State.Honey; timer = 0.35f;
            globsLeft = HealthFraction < 0.5f ? globsLow : globs;
            sweepDir = p != null && p.pos.x >= pos.x ? 1 : -1;
            honeyX = p != null ? p.pos.x : pos.x;          // where the player stood: the globs fall round that spot
            Tell();
        }

        /// <summary>The glob for the n-th spot: over where the player stood first, then in turn to either side of it.</summary>
        void DropGlob(PlayerController p, int n)
        {
            float px = honeyX;
            int ring = (n + 1) / 2, side = n % 2 == 1 ? 1 : -1;
            float x = Mathf.Floor(px + side * ring * globSpacing) + 0.5f;
            var g = World.Grid;
            if (x < 1.5f || x > g.Width - 1.5f) return;
            var from = new Vector2(pos.x, pos.y);
            var s = World.SpawnById(honeyId, from) as BossShot;
            if (s == null) return;
            s.owner = this;
            s.vel = Lob(from, new Vector2(x, floorY + 0.1f), s.fall > 0f ? s.fall : 30f, globFlight);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 5) return;
            int f;
            switch (state)
            {
                case State.Dive: f = 2; break;
                case State.Stuck: f = 3; break;
                case State.Brood: case State.Volley: case State.DiveTell: f = 4; break;
                default: f = (int)(flap / 3f) % 2 == 0 ? 0 : 1; break;
            }
            sr.sprite = frames[f];
            sr.transform.localPosition = state == State.DiveTell ? new Vector3(Mathf.Sin(Time.time * 60f) * 0.06f, 0f, 0f) : Vector3.zero;
        }
    }
}
