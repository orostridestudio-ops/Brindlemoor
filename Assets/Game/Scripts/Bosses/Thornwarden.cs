using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Briarwood's second boss (fought when the canopy comes third or fourth in a run - the Silverback rules
    /// it earlier): the Thornwarden, an old tree-keeper walking on a tangle of roots, a briar crown on its head. It
    /// plods after the player and stops a few steps off; touching it does nothing. Its moves, in random order (never
    /// the same twice running), all grow out of the canopy:
    /// - Roots (twice as often): it raises its arms (the tell) and drives them into the floor; the floor cracks under
    ///   the player and at spots to either side of them, and a moment later thorny roots burst up there, taller than
    ///   a jump (2) - step off the cracks. Its arms stay in the ground a while after: the opening.
    /// - Snapjaw seeds: it lobs seeds ahead of the player that open into snapjaws (the canopy's trap) for a few
    ///   seconds - jump them or let them bite at nothing (never more than four about).
    /// - Shake the canopy: it stamps, and seed pods drop out of the ceiling around the player (1; the dust shows
    ///   where), leaving brambles that wither soon.
    /// - Stamp: a shockwave along the floor both ways (jump it); it stays crouched a moment.
    /// Below half health: five roots instead of three, three seeds, more pods.
    /// </summary>
    public class Thornwarden : Boss
    {
        public float walkSpeed = 2f;
        [Tooltip("It stops this far from the player.")] public float keepAway = 3.2f;
        public float idleTime = 1.3f;
        [Header("Roots")]
        public string rootId = "rootspike";
        public float rootTell = 0.6f;
        [Tooltip("Seconds the floor cracks before a root bursts up: the warning.")] public float rootWarn = 0.8f;
        public float rootSpacing = 3.3f;
        public int roots = 3, rootsLow = 5;
        [Tooltip("Seconds its arms stay in the ground after: the opening.")] public float rootedTime = 1.5f;
        [Header("Snapjaw seeds")]
        public string seedId = "snapseed";
        public int seeds = 2, seedsLow = 3, sownMax = 4;
        public float seedFlight = 0.8f;
        [Header("Shake the canopy")]
        public string podId = "seedpod";
        public int pods = 3, podsLow = 5;
        [Tooltip("Seconds the dust trickles from the ceiling before a pod drops.")] public float podWarn = 0.55f;
        [Header("Stamp")]
        public float stampTell = 0.55f;
        public float shockSpeed = 8f;
        public float crouchTime = 0.9f;
        [Tooltip("Pictures: 0 / 1 walking, 2 arms raised (a tell), 3 stamping, 4 arms in the ground.")] public Sprite[] frames;

        enum State { Idle, RootTell, Rooted, SeedTell, ShakeTell, StampTell, Crouch }
        State state;
        float timer, walkT;
        readonly System.Collections.Generic.List<(float x, float at)> podQueue = new System.Collections.Generic.List<(float, float)>();
        static readonly Color Bark = new Color(0.5f, 0.38f, 0.25f);

        /// <summary>Tests: no move of its own choosing; RootsNow / SeedsNow / ShakeNow / StampNow start one.</summary>
        [System.NonSerialized] public bool holdMoves;
        public bool Rooted => state == State.Rooted;
        public bool Busy => state != State.Idle || podQueue.Count > 0;
        public void RootsNow() { state = State.RootTell; timer = rootTell; Tell(); }
        public void SeedsNow() { state = State.SeedTell; timer = 0.5f; Tell(); }
        public void ShakeNow() { state = State.ShakeTell; timer = 0.5f; Tell(); }
        public void StampNow() { state = State.StampTell; timer = stampTell; Tell(); }
        /// <summary>Where the pods still to fall will come down (the dust shows it; tests).</summary>
        public void PodSpots(System.Collections.Generic.List<float> into) { into.Clear(); foreach (var q in podQueue) into.Add(q.x); }
        public bool Crouched => state == State.Crouch;
        public override bool Attacking => false;          // its body never hurts: the roots, seeds, pods and the wave do
        public override int ContactDamage => 0;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.6f;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            TickPods(dt);
            if (HoldCounterPose(dt)) return;      // busy answering a stomp
            var p = Target;
            timer -= dt;
            float target = 0f;
            bool low = HealthFraction < 0.5f;
            switch (state)
            {
                case State.Idle:
                    if (p != null)
                    {
                        float dx = p.pos.x - pos.x;
                        if (Mathf.Abs(dx) > 0.4f) facing = dx > 0f ? 1 : -1;
                        if (Mathf.Abs(dx) > keepAway) { target = facing * walkSpeed; walkT += dt; }
                    }
                    if (timer <= 0f && p != null && grounded && !holdMoves)
                    {
                        switch (NextMove(0, 0, 1, 2, 3))
                        {
                            case 0: case 1: state = State.RootTell; timer = rootTell; Tell(); Sfx.Play("boss_roar_big", pos, 0.9f, 0.6f); break;
                            case 2:
                                if (CountAlive<Snapjaw>() >= sownMax) goto case 4;
                                state = State.SeedTell; timer = 0.5f; Tell(); break;
                            case 3: state = State.ShakeTell; timer = 0.5f; Tell(); break;
                            case 4: default: state = State.StampTell; timer = stampTell; Tell(); Sfx.Play("boss_roar_big", pos, 1f, 0.8f); break;
                        }
                    }
                    break;
                case State.RootTell:
                    if (timer <= 0f)
                    {
                        // arms into the floor: the floor cracks under the player and in turn to either side of them
                        float px = p != null ? p.pos.x : pos.x;
                        int n = low ? rootsLow : roots;
                        for (int i = 0; i < n; i++)
                        {
                            int ring = (i + 1) / 2, side = i % 2 == 1 ? 1 : -1;
                            Root(Mathf.Floor(px + side * ring * rootSpacing) + 0.5f);
                        }
                        Fx.Shake(0.3f); Fx.Dust(pos, 8);
                        Sfx.Play("thud", pos, 1f, 0.6f);
                        state = State.Rooted; timer = rootedTime + rootWarn;
                    }
                    break;
                case State.Rooted:
                    if (timer <= 0f) { state = State.Idle; timer = Rest(idleTime); }
                    break;
                case State.SeedTell:
                    if (timer <= 0f)
                    {
                        int n = low ? seedsLow : seeds;
                        for (int i = 0; i < n; i++) ThrowSeed(p, i);
                        Sfx.Play("throw", pos, 0.9f, 0.7f);
                        state = State.Idle; timer = Rest(idleTime);
                    }
                    break;
                case State.ShakeTell:
                    if (timer <= 0f)
                    {
                        Fx.Shake(0.45f);
                        Sfx.Play("thud", pos, 1f, 0.5f);
                        float px = p != null ? p.pos.x : pos.x;
                        int n = low ? podsLow : pods;
                        for (int i = 0; i < n; i++) QueuePod(px + Random.Range(-4.5f, 4.5f), i * 0.18f);
                        state = State.Crouch; timer = crouchTime;
                    }
                    break;
                case State.StampTell:
                    if (timer <= 0f)
                    {
                        Fx.Shake(0.5f);
                        Sfx.Play("thud", pos, 1f, 0.7f);
                        Shockwave(shockSpeed, Bark);
                        state = State.Crouch; timer = crouchTime;
                    }
                    break;
                case State.Crouch:
                    if (timer <= 0f) { state = State.Idle; timer = Rest(idleTime); }
                    break;
            }
            vel.x = Mathf.MoveTowards(vel.x, target, 20f * dt);
            StepPhysics(dt, gravity);
        }

        float FloorAt(float x)
        {
            var g = World.Grid;
            int cx = Mathf.FloorToInt(x), y = Mathf.FloorToInt(pos.y + 0.5f);
            while (y > 0 && !g.IsSolid(cx, y - 1)) y--;
            return y;
        }

        void Root(float x)
        {
            var g = World.Grid;
            if (x < 1.5f || x > g.Width - 1.5f) return;
            float y = FloorAt(x);
            if (!g.IsEmpty(Mathf.FloorToInt(x), Mathf.FloorToInt(y))) return;
            var r = World.SpawnById(rootId, new Vector2(x, y)) as RootSpike;
            if (r != null) r.Arm(this, rootWarn);
        }

        void ThrowSeed(PlayerController p, int i)
        {
            float px = p != null ? p.pos.x : pos.x;
            int ahead = p != null && p.facing != 0 ? p.facing : (px >= pos.x ? 1 : -1);
            float x = px + ahead * 2f + (i == 0 ? 0f : (i % 2 == 1 ? -1 : 1) * 3.5f);
            var g = World.Grid;
            x = Mathf.Clamp(Mathf.Floor(x) + 0.5f, 2.5f, g.Width - 2.5f);
            var from = new Vector2(pos.x + facing * 0.8f, pos.y + size.y);
            var s = World.SpawnById(seedId, from) as BossShot;
            if (s == null) return;
            s.owner = this;
            s.vel = Lob(from, new Vector2(x, FloorAt(x) + 0.1f), s.fall > 0f ? s.fall : 30f, seedFlight);
        }

        void QueuePod(float x, float delay)
        {
            var g = World.Grid;
            x = Mathf.Clamp(Mathf.Floor(x) + 0.5f, 1.5f, g.Width - 1.5f);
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
                int cx = Mathf.FloorToInt(x), y = Mathf.FloorToInt(pos.y + 1f);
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
            if (sr == null || frames == null || frames.Length < 5) return;
            int f;
            switch (state)
            {
                case State.RootTell: case State.SeedTell: case State.ShakeTell: f = 2; break;
                case State.StampTell: f = 2; break;
                case State.Crouch: f = 3; break;
                case State.Rooted: f = 4; break;
                default: f = Mathf.Abs(vel.x) > 0.2f ? ((int)(walkT * 3f) % 2) : 0; break;
            }
            sr.sprite = frames[f];
        }
    }
}
