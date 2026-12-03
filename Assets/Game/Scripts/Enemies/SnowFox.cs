using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Frostdeep: a snow fox. It lies hidden in a snowdrift, only its ears showing (SpawnPoint.param 1), or stands about.
    /// When the player comes near on its level it crouches a moment (the warning) and springs at them: only the spring
    /// bites. Missed, it skids on along the ice and runs into the wall - dazed a while, the time to strike it. Small
    /// and quick, two blows.
    /// </summary>
    public class SnowFox : Enemy
    {
        [Tooltip("How near (in cells, on its level) the player must come before it springs.")] public float sight = 3.2f;
        [Tooltip("Seconds it crouches before it springs (the warning).")] public float tellTime = 0.4f;
        public float springSpeed = 9f;
        public float springLift = 4f;
        [Tooltip("How fast it loses its speed skidding (times the footing of the level: on ice it skids far).")] public float skidDrag = 14f;
        [Tooltip("Seconds it lies dazed after running into a wall.")] public float dazeTime = 1.3f;
        [Tooltip("Seconds before it springs again.")] public float restTime = 1.1f;
        [Tooltip("Pictures: hidden (ears), standing, crouched, springing, dazed.")] public Sprite[] frames;

        enum State { Hidden, Idle, Tell, Spring, Skid }
        State state = State.Idle;
        float timer, rest;

        public bool Hidden => state == State.Hidden;
        public bool Telling => state == State.Tell;
        public bool Springing => state == State.Spring || state == State.Skid;
        public bool Dazed => stunTimer > 0f && state == State.Idle;
        /// <summary>The spring bites, and the first of its skid while it is still going fast.</summary>
        public override bool Attacking => state == State.Spring || (state == State.Skid && Mathf.Abs(vel.x) > springSpeed * 0.5f);
        public override bool IsStompable => state != State.Hidden && base.IsStompable;

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            if (sp.param == 1) state = State.Hidden;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            rest -= dt;
            var p = Player;
            float grip = World.Level != null ? Mathf.Clamp(World.Level.grip, 0.15f, 1f) : 1f;
            if (stunTimer > 0f)
            {
                if (state != State.Hidden) state = State.Idle;
                if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, skidDrag * dt);
            }
            else switch (state)
            {
                case State.Hidden:
                case State.Idle:
                    // hidden only while a drift covers it (blown away, it stands up)
                    if (state == State.Hidden && !Snowdrift.At(pos)) state = State.Idle;
                    if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, skidDrag * grip * dt);
                    if (p != null && !p.IsDead && state == State.Idle && Mathf.Abs(p.pos.x - pos.x) > 0.4f) facing = p.pos.x > pos.x ? 1 : -1;
                    if (grounded && rest <= 0f && p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 1.2f &&
                        Mathf.Abs(p.pos.x - pos.x) < sight && World.LineClear(Center, p.Center))
                    {
                        if (state == State.Hidden) Fx.Debris(new Vector2(pos.x, pos.y + 0.4f), new Color(0.94f, 0.97f, 1f), 6);
                        facing = p.pos.x > pos.x ? 1 : -1;
                        state = State.Tell; timer = tellTime;
                        Sfx.Play("fox_yip", pos, 0.8f, 1.2f);
                    }
                    break;
                case State.Tell:
                    if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, skidDrag * dt);
                    timer -= dt;
                    if (timer <= 0f && grounded)
                    {
                        state = State.Spring;
                        vel = new Vector2(facing * springSpeed, springLift); grounded = false;
                        Sfx.Play("fox_yip", pos, 1f, 1.5f);
                    }
                    break;
                case State.Spring:
                    vel.x = facing * Mathf.Max(Mathf.Abs(vel.x), springSpeed * 0.8f);
                    if (grounded && vel.y <= 0f) state = State.Skid;
                    break;
                case State.Skid:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, skidDrag * grip * dt);
                    if (World.Frame % 5 == 0) Fx.Dust(pos, 1);
                    if (Mathf.Abs(vel.x) < 0.3f) { state = State.Idle; rest = restTime; }
                    break;
            }
            var b = StepPhysics(dt, gravity);
            if ((b.hitLeft || b.hitRight) && (state == State.Spring || state == State.Skid))
            {
                state = State.Idle;
                stunTimer = dazeTime; rest = restTime;
                vel.x = -facing * 1.5f;
                Fx.Debris(new Vector2(pos.x + facing * 0.35f, pos.y + 0.3f), new Color(0.85f, 0.95f, 1f), 4);
                Sfx.Play("thud", pos, 0.8f, 1.3f);
            }
            CheckSpikes(b);
        }

        protected override void OnHurt(in DamageInfo d)
        {
            base.OnHurt(d);
            if (state == State.Hidden || state == State.Tell) { state = State.Idle; rest = 0.6f; }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 5) return;
            int f = state == State.Hidden ? 0 : stunTimer > 0f ? 4 : state == State.Tell ? 2 : state == State.Spring || state == State.Skid ? 3 : 1;
            sr.sprite = frames[f];
            // hidden: its ears stand up out of the top of the drift
            sr.transform.localPosition = new Vector3(0f, state == State.Hidden ? 0.3f : 0f, 0f);
        }
    }
}
