using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: the flying squirrel. It hangs under a roof or a bough; when the player is below it off to one
    /// side (3-7 cells across), with nothing in the way, it screeches (the tell) and glides once, straight down the
    /// line to where the player stood - it does not steer. The glide hurts (1). Hit or miss it lands and stays on the
    /// ground from then on, biting like a snake: it rears (the tell) and lunges, and only the lunge hurts. Touching it
    /// does nothing. One blow kills it, gliding or not.
    /// </summary>
    public class FlyingSquirrel : Enemy
    {
        public float minAcross = 3f, maxAcross = 7f, maxBelow = 8f;
        public float screechTime = 0.5f;
        public float glideSpeed = 8f;
        public float speed = 1.6f;
        [Header("Bite")]
        public float biteRange = 1.15f, biteWindup = 0.35f, biteTime = 0.16f, biteLunge = 5.5f, biteRecover = 0.9f;
        [Tooltip("Pictures: hanging, gliding; on the ground running 0/1, rearing, biting.")] public Sprite hangSprite, glideSprite;
        public Sprite[] groundFrames;

        public enum State { Hang, Screech, Glide, Ground }
        public State Now { get; private set; }
        float t;
        Vector2 glideDir;

        public override bool Attacking => Now == State.Glide || melee == MeleePhase.Strike;
        public override void Configure(SpawnPoint sp) { HangFromCeiling(sp); facing = sp.dir != 0 ? sp.dir : 1; }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt;
            switch (Now)
            {
                case State.Hang:
                    {
                        if (p == null || p.IsDead) return;
                        float across = Mathf.Abs(p.pos.x - pos.x), below = pos.y - p.pos.y;
                        facing = p.pos.x > pos.x ? 1 : -1;
                        if (across >= minAcross && across <= maxAcross && below > 0.5f && below <= maxBelow && World.LineClear(Center, p.Center))
                        {
                            Now = State.Screech; t = screechTime;
                            Vector2 to = p.Center - Center;
                            glideDir = to.normalized;
                            Fx.Text(new Vector2(pos.x, pos.y - 0.3f), "!", new Color(1f, 0.85f, 0.3f), 0.5f);
                            Sfx.Play("chirp", pos, 0.6f, 1.5f);
                        }
                        return;
                    }
                case State.Screech:
                    if (t <= 0f) { Now = State.Glide; t = 1.6f; vel = glideDir * glideSpeed; facing = glideDir.x >= 0 ? 1 : -1; Sfx.Play("cloth_flap", pos, 0.5f, 1.3f); }
                    return;
                case State.Glide:
                    {
                        vel = glideDir * glideSpeed;
                        var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
                        BodyPhysics.Move(World.Grid, ref b, dt, true);
                        pos = b.pos;
                        if (b.grounded || b.hitLeft || b.hitRight || b.hitCeiling || t <= 0f) Land();
                        return;
                    }
                default:
                    Walk(dt, p);
                    return;
            }
        }

        void Land()
        {
            Now = State.Ground;
            vel = new Vector2(vel.x * 0.2f, Mathf.Min(vel.y, 0f));
            Fx.Dust(pos, 3);
        }

        void Walk(float dt, PlayerController p)
        {
            if (stunTimer <= 0f && grounded)
            {
                bool near = p != null && !p.IsDead && Mathf.Abs(p.pos.x - pos.x) < biteRange && Mathf.Abs(p.pos.y - pos.y) < 0.9f && World.LineClear(Center, p.Center);
                if (melee == MeleePhase.None && near && Mathf.Abs(p.pos.x - pos.x) > 0.1f) facing = p.pos.x > pos.x ? 1 : -1;
                if (Melee(dt, near, biteWindup, biteTime, biteRecover))
                    vel.x = melee == MeleePhase.Strike && !BlockedAhead(facing) ? facing * biteLunge : 0f;
                else vel.x = PatrolStep() * speed;
            }
            else if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            var b2 = StepPhysics(dt, gravity);
            CheckSpikes(b2);
        }

        protected override void OnMeleeWindup() { base.OnMeleeWindup(); Sfx.Play("chirp", pos, 0.5f, 1.6f); }
        protected override void OnMeleeStrike() { Sfx.Play("snap", pos, 0.6f, 1.4f); }

        protected override void OnHurt(in DamageInfo d) { base.OnHurt(d); if (Now != State.Ground) { Now = State.Ground; } }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            Sprite s;
            switch (Now)
            {
                case State.Hang: case State.Screech: s = hangSprite; break;
                case State.Glide: s = glideSprite; break;
                default:
                    int f = melee == MeleePhase.Windup ? 2 : melee == MeleePhase.Strike ? 3
                        : grounded && Mathf.Abs(vel.x) > 0.05f ? (int)(Time.time * 10f) % 2 : 0;
                    s = groundFrames != null && groundFrames.Length > f ? groundFrames[f] : null;
                    break;
            }
            if (s != null) sr.sprite = s;
        }
    }
}
