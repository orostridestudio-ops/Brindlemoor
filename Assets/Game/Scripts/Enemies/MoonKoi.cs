using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The moon koi lives in the lake's face, at a way down through the lowest floor. When the player comes near
    /// (in either world) the face ripples there (0.6 s), then the koi leaps out on the player's side, arcs and goes
    /// back down through the lake - and on out of the other world's, arcing there too, before it sinks out of sight.
    /// Its leap bites: 1 harm. A leap that comes down on rock leaves it flopping there (harmless, 1.6 s) before it
    /// hops back to its way down and dives in: the time to strike it. It can be struck only out of the lake. Two blows.
    /// </summary>
    public class MoonKoi : Enemy
    {
        [Tooltip("Pictures: rising, biting, falling (above).")] public Sprite[] frames;
        [Tooltip("The same, in the world below.")] public Sprite[] framesBelow;
        [Tooltip("Stranded on rock: lying on its side, curled with drops flying (above).")] public Sprite[] flopFrames;
        [Tooltip("The same, in the world below.")] public Sprite[] flopFramesBelow;
        public Sprite ripple;
        public float senseX = 4.5f;
        public float rippleTime = 0.6f;
        public float leapSpeed = 13f;
        public float rest = 2.2f;
        public float fall = 32f;
        [Tooltip("Seconds it flops on the rock a leap brought it down on, before it hops back to the lake.")] public float flopTime = 1.6f;

        enum State { Under, Ripple, Leap, Flop, Back }
        State state;
        float t;
        int crossings;
        int hops;                   // hops back to the lake made since it came down on rock
        Vector2 spot;               // where it waits: at the lake in the world above
        SpriteRenderer rippleSr;

        public bool Leaping => state == State.Leap;
        public bool Rippling => state == State.Ripple;
        /// <summary>On the rock out of the water (flopping, or hopping back to the lake): harmless, and open to blows.</summary>
        public bool Stranded => state == State.Flop || state == State.Back;
        bool OutOfLake => state == State.Leap || Stranded;
        public override bool Attacking => state == State.Leap;
        public override bool CanBeHitByItems => !Dead && OutOfLake;
        public override bool IsStompable => state == State.Flop;
        protected override bool CanCrossMirror => state == State.Leap;     // (hopping back, it dives into its own lake)

        public override void Configure(SpawnPoint sp)
        {
            pos = new Vector2(sp.cell.x + (sp.param >= 2 ? 1f : 0.5f), sp.cell.y);      // (the middle of the way down: param, its width)
            facing = 1;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            spot = pos;
            state = State.Under; t = 1f + Random.value * 2f;
            if (sr != null) sr.enabled = false;
            var go = new GameObject("KoiRipple");
            go.transform.SetParent(transform, false);
            rippleSr = go.AddComponent<SpriteRenderer>();
            rippleSr.sprite = ripple;
            rippleSr.sortingOrder = 30002;          // (over the lake's face: MirrorView)
            rippleSr.enabled = false;
        }

        public override bool TakeDamage(in DamageInfo d) => OutOfLake && base.TakeDamage(d);

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var m = World.Grid.mirror;
            var p = Player;
            t -= dt;
            switch (state)
            {
                case State.Under:
                    pos = spot; vel = Vector2.zero;
                    if (t > 0f || m == null || p == null || p.IsDead) break;
                    if (Mathf.Abs(p.pos.x - spot.x) < senseX && (Mathf.Abs(p.pos.y - m.aLake) < 4f || Mathf.Abs(p.pos.y - m.bLake) < 4f))
                    {
                        state = State.Ripple; t = rippleTime;
                        Sfx.Play("splash", new Vector2(spot.x, m.aLake), 0.4f, 1.6f);
                    }
                    break;
                case State.Ripple:
                    pos = spot;
                    if (t > 0f) break;
                    // out on the player's side of the lake, towards them
                    bool below = p != null && m != null && m.InB(p.pos.y);
                    pos = new Vector2(spot.x, (below ? m.bLake : m.aLake) + 0.05f);
                    prevPos = pos;
                    float dx = p != null ? Mathf.Clamp(p.pos.x - spot.x, -1f, 1f) : 0f;
                    vel = new Vector2(dx * 1.2f, leapSpeed);
                    facing = dx >= 0f ? 1 : -1;
                    crossings = 0; grounded = false;
                    state = State.Leap;
                    if (sr != null) sr.enabled = true;
                    Sfx.Play("splash", pos, 0.7f, 1.3f);
                    break;
                case State.Leap:
                {
                    vel.y = Mathf.Max(vel.y - fall * dt, -20f);
                    var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
                    BodyPhysics.Move(World.Grid, ref b, dt, true);
                    pos = b.pos; vel = new Vector2(b.hitLeft || b.hitRight ? -vel.x * 0.5f : b.vel.x, b.vel.y);
                    // came down on rock (a leap that strayed): it lies there flopping, then hops back to its lake
                    if (b.grounded) { state = State.Flop; t = flopTime; hops = 0; vel = Vector2.zero; grounded = true; Sfx.Play("splash", pos, 0.4f, 1.8f); }
                    break;
                }
                case State.Flop:
                {
                    vel.x = 0f;
                    // now and then it flips itself over with a little bounce, as a fish out of water does
                    if (grounded && t > 0.3f && Random.value < dt * 1.6f) { vel.y = 4f; grounded = false; facing = -facing; }
                    Fall(dt);
                    if (t > 0f || !grounded) break;
                    // something in the way all along (a wall between it and its lake): it gives up and is gone under
                    if (++hops > 4) { GoUnder(); break; }
                    // a hop towards its way down
                    vel = new Vector2(Mathf.Clamp((spot.x - pos.x) * 2.2f, -3.5f, 3.5f), 7.5f);
                    facing = vel.x >= 0f ? 1 : -1;
                    grounded = false;
                    state = State.Back;
                    break;
                }
                case State.Back:
                {
                    // over its way down, it drops straight in
                    if (Mathf.Abs(spot.x - pos.x) < 0.5f && vel.y < 0f) { pos.x = spot.x; vel.x = 0f; }
                    Fall(dt);
                    // into the water of its own world (it does not go through to the other)
                    float lake = m != null && m.InB(pos.y) ? m.bLake : m != null ? m.aLake : spot.y;
                    if (pos.y < lake + 0.05f) { Sfx.Play("splash", pos, 0.6f, 1.3f); GoUnder(); break; }
                    if (grounded) { state = State.Flop; t = 0.35f; }       // (short of the gap: another hop)
                    break;
                }
            }
        }

        /// <summary>Tests: plays one leap out of the lake (as Tick does, with the lake crossing) and says where its body
        /// first stood in rock ("x,y at t"), or null when it never did.</summary>
        public static string LeapThroughRock(TileGrid g, MirrorInfo m, Vector2 spot, bool below, float dx, MoonKoi k)
        {
            float dt = GameConst.Dt;
            var b = new Body { pos = new Vector2(spot.x, (below ? m.bLake : m.aLake) + 0.05f), vel = new Vector2(dx * 1.2f, k.leapSpeed), hw = k.size.x * 0.5f, h = k.size.y };
            int crossings = 0;
            for (int f = 0; f < 600; f++)
            {
                for (int y = Mathf.FloorToInt(b.pos.y + 0.02f); y <= Mathf.FloorToInt(b.pos.y + b.h - 0.02f); y++)
                    for (int x = Mathf.FloorToInt(b.pos.x - b.hw + 0.02f); x <= Mathf.FloorToInt(b.pos.x + b.hw - 0.02f); x++)
                        if (g.IsSolid(x, y)) return $"{b.pos.x:0.00},{b.pos.y:0.00} f{f}";
                b.vel.y = Mathf.Max(b.vel.y - k.fall * dt, -20f);
                float prevMid = b.pos.y + b.h * 0.5f;
                BodyPhysics.Move(g, ref b, dt, true);
                b.vel = new Vector2(b.hitLeft || b.hitRight ? -b.vel.x * 0.5f : b.vel.x, b.vel.y);
                if (b.grounded) return null;
                if (m.Cross(ref b.pos, ref b.vel, b.h, prevMid)) { b.grounded = false; if (++crossings >= 2) return null; }
            }
            return null;
        }

        /// <summary>Falls and slides on the rock, as a stranded fish.</summary>
        void Fall(float dt)
        {
            vel.y = Mathf.Max(vel.y - fall * dt, -20f);
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y, grounded = grounded };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos; vel = new Vector2(b.hitLeft || b.hitRight ? 0f : b.vel.x, b.vel.y); grounded = b.grounded;
        }

        protected override void OnMirrored()
        {
            if (++crossings >= 2) GoUnder();
            else Sfx.Play("splash", pos, 0.5f, 1.4f);
        }

        void GoUnder()
        {
            state = State.Under; t = rest;
            pos = spot; vel = Vector2.zero; prevPos = pos;
            if (sr != null) sr.enabled = false;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            var m = World != null && World.Grid != null ? World.Grid.mirror : null;
            if (rippleSr != null)
            {
                rippleSr.enabled = state == State.Ripple && m != null;
                if (rippleSr.enabled)
                {
                    rippleSr.transform.position = new Vector3(spot.x, m.aLake - 0.1f, 0f);
                    float s = 0.7f + 0.5f * (1f - t / rippleTime);
                    rippleSr.transform.localScale = new Vector3(s, 1f, 1f);
                }
            }
            if (sr == null || !OutOfLake) return;
            var set = m != null && m.InB(pos.y) && framesBelow != null && framesBelow.Length >= 3 ? framesBelow : frames;
            if (set == null || set.Length < 3) return;
            if (state == State.Flop)
            {
                // lying on its side, curling up and slapping down again
                var flop = m != null && m.InB(pos.y) && flopFramesBelow != null && flopFramesBelow.Length >= 2 ? flopFramesBelow : flopFrames;
                transform.rotation = Quaternion.identity;
                if (flop != null && flop.Length >= 2) { sr.sprite = flop[(int)(Time.time * 7f) % 2]; return; }
                sr.sprite = set[0];
                return;
            }
            var p = Player;
            bool near = p != null && (p.Center - Center).sqrMagnitude < 2.5f;
            sr.sprite = set[near ? 1 : vel.y >= 0f ? 0 : 2];
            // nose along its flight
            float ang = Mathf.Atan2(vel.y, Mathf.Abs(vel.x) + 0.01f) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, facing > 0 ? ang : -ang);
        }
    }
}
