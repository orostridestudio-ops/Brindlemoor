using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Briarwood's second boss (fought when the canopy comes third or fourth in a run - the Monkey King rules it
    /// earlier): the Elderbark, an ancient tree that fills the back wall of its hall and never moves. Its face is in
    /// the bark; its weapons are its roots, coming up out of the floor. The bark turns every blow - except at the
    /// heartwood knot low on its trunk, and that only while the knot is split open. Its moves, in random order (never
    /// the same twice running):
    /// - Spears (twice as often): it glares (the tell); the floor cracks under the player and at spots to either side
    ///   of them, and a moment later thorned roots burst up there, taller than a jump (2) - step off the cracks.
    /// - Lash: a long root rears up out of the floor beside the player, arching over them, sways (the tell) and comes
    ///   down along the floor (2), throwing a wave on ahead of its tip: get behind its base, or jump the wave.
    ///   Below half health a second lash follows from the other side.
    /// - Sweep: a ripple of short roots runs along the floor from one wall to the other (2): jump it as it comes.
    /// - Shake: it shakes its crown, and seed pods drop out of the canopy around the player (1; the dust shows where),
    ///   leaving brambles that wither soon.
    /// - Gale: it roars a gale of leaves that pushes the player away from the trunk, and spears crack the floor near
    ///   the walls: walk into the wind.
    /// After every few moves it is spent: its eyes dim and the heartwood knot splits open, glowing - the opening.
    /// Even then a root now and then comes up under the player.
    /// </summary>
    public class Elderbark : Boss
    {
        public float idleTime = 1.4f;
        public float tellTime = 0.6f;
        [Tooltip("Moves it makes before it is spent and the heartwood opens.")] public int movesPerOpening = 3;
        [Tooltip("Seconds the heartwood stays open: the opening.")] public float openTime = 3.4f;
        [Tooltip("While open, a spear comes up under the player this often.")] public float openSpearEvery = 1.6f;
        [Header("Spears")]
        public string spearId = "rootspike";
        [Tooltip("Seconds the floor cracks before a spear bursts up: the warning.")] public float spearWarn = 0.8f;
        public float spearSpacing = 3.3f;
        public int spears = 3, spearsLow = 5;
        [Header("Lash")]
        public string lashId = "rootlash";
        [Tooltip("How far from the player its base comes up (it arches over them towards the tip).")] public float lashBack = 2.6f;
        [Tooltip("Seconds between the two lashes below half health.")] public float secondLash = 0.7f;
        [Header("Sweep")]
        public float sweepSpeed = 10f;
        [Tooltip("How high the short roots of the sweep reach (a jump clears them).")] public float sweepHeight = 1.1f;
        public float sweepWarn = 0.12f, sweepUp = 0.2f;
        [Header("Shake")]
        public string podId = "seedpod";
        public int pods = 3, podsLow = 5;
        [Tooltip("Seconds the dust trickles from the ceiling before a pod drops.")] public float podWarn = 0.6f;
        [Header("Gale")]
        public float galeTime = 1.8f;
        [Tooltip("How fast the gale pushes the player (a run is 6.4).")] public float galePush = 3.2f;
        [Tooltip("How far in from each wall the gale's spears come up.")] public float galeSpearIn = 1.5f;
        [Tooltip("Pictures: 0 watching, 1 roaring (a tell, a move), 2 spent with the heartwood open.")] public Sprite[] frames;

        enum State { Idle, SpearTell, LashTell, Lashing, SweepTell, Sweeping, ShakeTell, Shaking, GaleTell, Gale, Open }
        State state;
        float timer, openSpearT, sweepFront, lash2T;
        int movesSinceOpen, sweepDir, lash2Side;
        float minX, maxX;
        readonly List<(float x, float at)> podQueue = new List<(float, float)>();
        static readonly Color Bark = new Color(0.45f, 0.32f, 0.2f);
        static readonly Color Leaf = new Color(0.42f, 0.66f, 0.3f);

        /// <summary>Tests: no move of its own choosing; SpearsNow / LashNow / SweepNow / ShakeNow / GaleNow / OpenNow start one.</summary>
        [System.NonSerialized] public bool holdMoves;
        public bool Busy => state != State.Idle || podQueue.Count > 0 || lash2T > 0f;
        public bool HeartOpen => state == State.Open;
        public bool Sweeping => state == State.Sweeping;
        public bool Gale => state == State.Gale;
        /// <summary>Where the sweep's ripple has got to, and which way it runs (tests).</summary>
        public float SweepFront => sweepFront;
        public int SweepDir => sweepDir;
        public float FloorY => home.y;
        public float MinX => minX;
        public float MaxX => maxX;
        /// <summary>How often a blow has been turned by the bark (tests).</summary>
        public int Turned { get; private set; }
        public void SpearsNow() => Begin(State.SpearTell);
        public void LashNow() => Begin(State.LashTell);
        public void SweepNow() => Begin(State.SweepTell);
        public void ShakeNow() => Begin(State.ShakeTell);
        public void GaleNow() => Begin(State.GaleTell);
        public void OpenNow() { state = State.Open; timer = openTime; openSpearT = openSpearEvery; movesSinceOpen = 0; }
        /// <summary>Where the pods still to fall will come down (the dust shows it; tests).</summary>
        public void PodSpots(List<float> into) { into.Clear(); foreach (var q in podQueue) into.Add(q.x); }

        Vector2 home;
        // the tree is a picture on the back wall: it does not strike, nobody lands on it, no trap sets it off
        public override bool Attacking => false;
        public override int ContactDamage => 0;
        public override bool IsStompable => false;
        public override bool TriggersTraps => false;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (Dead) return;      // (the test bot walks an empty hall)
            home = pos;
            var g = World.Grid;
            int fy = Mathf.FloorToInt(home.y + 0.5f), cx = Mathf.FloorToInt(home.x);
            int lx = cx, rx = cx;
            while (lx > 1 && !g.IsSolid(lx - 1, fy)) lx--;
            while (rx < g.Width - 2 && !g.IsSolid(rx + 1, fy)) rx++;
            minX = lx + 0.5f; maxX = rx + 0.5f;
            state = State.Idle; timer = 1.8f;
        }

        /// <summary>Only the open heartwood takes a blow; the bark turns everything else (a bomb too).</summary>
        public override bool TakeDamage(in DamageInfo d)
        {
            if (Dead) return false;
            if (state != State.Open)
            {
                Turned++;
                Fx.Debris(Center, Bark, 3);
                Sfx.Play("thud", pos, 0.6f, 1.6f);
                return false;
            }
            return base.TakeDamage(d);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            pos = home; vel = Vector2.zero;
            TickPods(dt);
            if (lash2T > 0f) { lash2T -= dt; if (lash2T <= 0f) Lash(lash2Side); }
            var p = Target;
            timer -= dt;
            bool low = HealthFraction < 0.5f;
            switch (state)
            {
                case State.Idle:
                    if (timer <= 0f && p != null && !holdMoves)
                    {
                        if (movesSinceOpen >= movesPerOpening) { OpenNow(); Sfx.Play("boss_roar_big", pos, 0.8f, 0.45f); break; }
                        switch (NextMove(0, 0, 1, 2, 3, 4))
                        {
                            case 0: case 1: Begin(State.SpearTell); break;
                            case 2: Begin(State.LashTell); break;
                            case 3: Begin(State.SweepTell); break;
                            case 4: Begin(State.ShakeTell); break;
                            default: Begin(State.GaleTell); break;
                        }
                        movesSinceOpen++;
                    }
                    break;
                case State.SpearTell:
                    if (timer <= 0f)
                    {
                        float px = p != null ? p.pos.x : pos.x;
                        int n = low ? spearsLow : spears;
                        for (int i = 0; i < n; i++)
                        {
                            int ring = (i + 1) / 2, side = i % 2 == 1 ? 1 : -1;
                            Spear(Mathf.Floor(px + side * ring * spearSpacing) + 0.5f, spearWarn);
                        }
                        Fx.Shake(0.45f);
                        Sfx.Play("thud", pos, 1f, 0.55f);
                        Done(spearWarn + 0.6f);
                    }
                    break;
                case State.LashTell:
                    if (timer <= 0f)
                    {
                        // the base comes up on the trunk's side of the player, so the root arches over them and away
                        int side = p != null ? (p.pos.x >= home.x ? 1 : -1) : 1;
                        Lash(side);
                        if (low) { lash2T = secondLash; lash2Side = -side; }
                        state = State.Lashing; timer = 1.6f;
                    }
                    break;
                case State.Lashing:
                    if (timer <= 0f) Done(0f);
                    break;
                case State.SweepTell:
                    if (timer <= 0f)
                    {
                        // from the wall farther from the player, so the ripple has run a way before it reaches them
                        float px = p != null ? p.pos.x : home.x;
                        sweepDir = px - minX > maxX - px ? 1 : -1;
                        sweepFront = sweepDir > 0 ? minX : maxX;
                        state = State.Sweeping;
                        Sfx.Play("root_burst", pos, 0.9f, 0.7f);
                    }
                    break;
                case State.Sweeping:
                    {
                        // one short root a column as the front passes it
                        float next = sweepFront + sweepDir * sweepSpeed * dt;
                        for (float x = Mathf.Floor(Mathf.Min(sweepFront, next)) + 0.5f; x <= Mathf.Max(sweepFront, next); x += 1f)
                            if ((x - sweepFront) * sweepDir >= 0f && (next - x) * sweepDir > 0f) SpearShort(x);
                        sweepFront = next;
                        if (sweepFront < minX - 0.5f || sweepFront > maxX + 0.5f) Done(sweepWarn + sweepUp);
                    }
                    break;
                case State.ShakeTell:
                    if (timer <= 0f)
                    {
                        Fx.Shake(0.6f);
                        for (int k = 0; k < 6; k++) Fx.Debris(new Vector2(home.x + Random.Range(-10f, 10f), home.y + Random.Range(7f, 9f)), Leaf, 4);
                        Sfx.Play("thud", pos, 1f, 0.45f);
                        float px = p != null ? p.pos.x : home.x;
                        int n = low ? podsLow : pods;
                        for (int i = 0; i < n; i++) QueuePod(px + Random.Range(-4.5f, 4.5f), i * 0.18f);
                        state = State.Shaking; timer = 0.5f;
                    }
                    break;
                case State.Shaking:
                    if (timer <= 0f && podQueue.Count == 0) Done(0.3f);
                    break;
                case State.GaleTell:
                    if (timer <= 0f)
                    {
                        state = State.Gale; timer = galeTime;
                        Sfx.Play("boss_roar_big", pos, 1f, 0.5f);
                        // the gale drives towards the walls; spears wait there
                        Spear(minX + galeSpearIn, spearWarn);
                        Spear(maxX - galeSpearIn, spearWarn);
                    }
                    break;
                case State.Gale:
                    if (p != null && !p.IsDead)
                    {
                        float away = p.pos.x >= home.x ? 1f : -1f;
                        p.Push(away * galePush * dt);
                    }
                    if (World.Frame % 2 == 0) Fx.Debris(new Vector2(home.x + Random.Range(-1.5f, 1.5f), home.y + Random.Range(2.5f, 4.5f)), Leaf, 1);
                    if (timer <= 0f) Done(0f);
                    break;
                case State.Open:
                    openSpearT -= dt;
                    if (openSpearT <= 0f && p != null) { openSpearT = openSpearEvery; Spear(Mathf.Floor(p.pos.x) + 0.5f, spearWarn); }
                    if (World.Frame % 6 == 0) Fx.Debris(new Vector2(home.x + Random.Range(-0.5f, 0.5f), home.y + 1.9f), new Color(1f, 0.75f, 0.3f), 1);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(idleTime); }
                    break;
            }
        }

        void Begin(State tell)
        {
            state = tell; timer = tellTime; Tell();
        }

        /// <summary>A move has been made: back to watching after 'wait' seconds more.</summary>
        void Done(float wait)
        {
            state = State.Idle; timer = wait + Rest(idleTime);
        }

        float FloorAt(float x)
        {
            var g = World.Grid;
            int cx = Mathf.FloorToInt(x), y = Mathf.FloorToInt(home.y + 0.5f);
            while (y > 0 && !g.IsSolid(cx, y - 1)) y--;
            return y;
        }

        void Spear(float x, float warn, float tall = -1f, float stands = -1f)
        {
            var g = World.Grid;
            if (x < 1.5f || x > g.Width - 1.5f) return;
            float y = FloorAt(x);
            if (!g.IsEmpty(Mathf.FloorToInt(x), Mathf.FloorToInt(y))) return;
            var r = World.SpawnById(spearId, new Vector2(x, y)) as RootSpike;
            if (r != null) r.Arm(this, warn, tall, stands);
        }

        void SpearShort(float x) => Spear(x, sweepWarn, sweepHeight, sweepUp);

        void Lash(int side)
        {
            var p = Target;
            float px = p != null ? p.pos.x : home.x + side * 4f;
            // the base on the trunk's side of the player, the root arching away from the trunk over them
            float bx = Mathf.Clamp(px - side * lashBack, minX + 0.5f, maxX - 0.5f);
            var l = World.SpawnById(lashId, new Vector2(Mathf.Floor(bx) + 0.5f, FloorAt(bx))) as RootLash;
            if (l != null) l.Arm(this, side);
            Sfx.Play("root_burst", pos, 1f, 0.6f);
        }

        void QueuePod(float x, float delay)
        {
            x = Mathf.Clamp(Mathf.Floor(x) + 0.5f, minX, maxX);
            podQueue.Add((x, delay + podWarn));
        }

        void TickPods(float dt)
        {
            var g = World.Grid;
            for (int i = podQueue.Count - 1; i >= 0; i--)
            {
                var (x, at) = podQueue[i];
                at -= dt;
                // the ceiling over it: dust trickles down first (the warning), then the pod drops
                int cx = Mathf.FloorToInt(x), y = Mathf.FloorToInt(home.y + 1f);
                while (y < g.Height - 1 && !g.IsSolid(cx, y + 1)) y++;
                if (World.Frame % 4 == 0) Fx.Dust(new Vector2(x, y + 0.8f), 1);
                if (at > 0f) { podQueue[i] = (x, at); continue; }
                podQueue.RemoveAt(i);
                var s = World.SpawnById(podId, new Vector2(x, y + 0.4f)) as BossShot;
                if (s != null) { s.owner = this; s.vel = Vector2.zero; }
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 3) return;
            int f;
            switch (state)
            {
                case State.Open: f = 2; break;
                case State.SpearTell: case State.LashTell: case State.SweepTell: case State.ShakeTell: case State.GaleTell: case State.Gale: f = 1; break;
                default: f = 0; break;
            }
            sr.sprite = frames[f];
            // the crown sways; it shudders when shaken
            float shake = state == State.ShakeTell || state == State.Shaking ? Mathf.Sin(Time.time * 40f) * 0.05f : 0f;
            sr.transform.localPosition = new Vector3(shake, 0f, 0f);
        }
    }
}
