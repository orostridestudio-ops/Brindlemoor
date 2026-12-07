using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The moon koi lives in the lake's face, at a way down through the lowest floor. When the player comes near
    /// (in either world) the face ripples there (0.6 s), then the koi leaps out on the player's side, arcs and goes
    /// back down through the lake - and on out of the other world's, arcing there too, before it sinks out of sight.
    /// Its leap bites: 1 harm. It can be struck only while it is in the air. Two blows.
    /// </summary>
    public class MoonKoi : Enemy
    {
        [Tooltip("Pictures: rising, biting, falling (above).")] public Sprite[] frames;
        [Tooltip("The same, in the world below.")] public Sprite[] framesBelow;
        public Sprite ripple;
        public float senseX = 4.5f;
        public float rippleTime = 0.6f;
        public float leapSpeed = 13f;
        public float rest = 2.2f;
        public float fall = 32f;

        enum State { Under, Ripple, Leap }
        State state;
        float t;
        int crossings;
        Vector2 spot;               // where it waits: at the lake in the world above
        SpriteRenderer rippleSr;

        public bool Leaping => state == State.Leap;
        public bool Rippling => state == State.Ripple;
        public override bool Attacking => state == State.Leap;
        public override bool CanBeHitByItems => !Dead && state == State.Leap;
        public override bool IsStompable => false;
        protected override bool CanCrossMirror => state == State.Leap;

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

        public override bool TakeDamage(in DamageInfo d) => state == State.Leap && base.TakeDamage(d);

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
                    // landed on rock (a leap that strayed): it flops back to its lake
                    if (b.grounded) GoUnder();
                    break;
                }
            }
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
            if (sr == null || state != State.Leap) return;
            var set = m != null && m.InB(pos.y) && framesBelow != null && framesBelow.Length >= 3 ? framesBelow : frames;
            if (set == null || set.Length < 3) return;
            var p = Player;
            bool near = p != null && (p.Center - Center).sqrMagnitude < 2.5f;
            sr.sprite = set[near ? 1 : vel.y >= 0f ? 0 : 2];
            // nose along its flight
            float ang = Mathf.Atan2(vel.y, Mathf.Abs(vel.x) + 0.01f) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, facing > 0 ? ang : -ang);
        }
    }
}
