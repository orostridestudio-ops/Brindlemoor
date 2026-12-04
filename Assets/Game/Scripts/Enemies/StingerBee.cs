using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive: the stinger bee. It keeps 4-6 cells off the player, hovering. It curls its tail forward with the tip
    /// glowing (the tell) and fires its sting straight along the line it aimed when the glow began - it does not
    /// follow. 1 harm. Two stings, then it is spent: it drops to the floor and sits there getting its breath (it does
    /// nothing; strike it), then flies up and starts again. Touching it does nothing. One blow kills it.
    /// </summary>
    public class StingerBee : Enemy
    {
        public float speed = 3.4f, accel = 10f;
        public float wakeRange = 9.5f;
        public float keepAway = 5f;
        public float aimTime = 0.5f, betweenShots = 1f;
        public int shotsBeforeRest = 2;
        public float stingSpeed = 10f, stingRange = 9f;
        public float tiredTime = 2f, riseTime = 0.6f;
        public string stingId = "sting";
        [Tooltip("Pictures: flying 0/1, aiming, tired.")] public Sprite[] frames;

        public enum State { Idle, Fly, Aim, Drop, Tired, Rise }
        public State Now { get; private set; }
        public int Shots { get; private set; }
        int volley;
        float t, cool, bobT;
        Vector2 aimDir;

        public override bool Attacking => false;           // its harm is in its sting

        public override void Configure(SpawnPoint sp) { HangFromCeiling(sp); facing = sp.dir != 0 ? sp.dir : 1; }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            bool alive = p != null && !p.IsDead;
            t -= dt; cool -= dt; bobT += dt * 6f;
            if (alive && Now != State.Aim && Now != State.Drop && Now != State.Tired) facing = p.pos.x > pos.x ? 1 : -1;
            switch (Now)
            {
                case State.Idle:
                    if (alive && SeesPlayer(wakeRange)) { Now = State.Fly; cool = 0.6f; Sfx.Play("bee_buzz", pos, 0.4f, 1.3f); }
                    Fly(dt, new Vector2(0f, Mathf.Sin(bobT) * 0.4f));
                    return;
                case State.Fly:
                    {
                        if (!alive) { Fly(dt, Vector2.zero); return; }
                        // a spot beside the player, on its own side, a little above
                        float side = pos.x >= p.pos.x ? 1f : -1f;
                        Vector2 spot = p.Center + new Vector2(side * keepAway, 2f);
                        Vector2 to = spot - Center;
                        Fly(dt, (to.sqrMagnitude > 0.09f ? to.normalized * speed : Vector2.zero) + new Vector2(0f, Mathf.Sin(bobT) * 0.8f));
                        float dist = (p.Center - Center).magnitude;
                        if (cool <= 0f && dist > 2.5f && dist < stingRange - 1f && World.LineClear(Center, p.Center))
                        {
                            Now = State.Aim; t = aimTime;
                            Vector2 d = p.Center - Center;
                            aimDir = d.normalized;
                            Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                        }
                        return;
                    }
                case State.Aim:
                    Fly(dt, Vector2.zero);
                    if (t <= 0f)
                    {
                        Shoot();
                        if (++volley >= shotsBeforeRest) { Now = State.Drop; volley = 0; }
                        else { Now = State.Fly; cool = betweenShots; }
                    }
                    return;
                case State.Drop:
                    {
                        var b = StepPhysics(dt, 22f);
                        if (grounded) { Now = State.Tired; t = tiredTime; vel = Vector2.zero; }
                        CheckSpikes(b);
                        return;
                    }
                case State.Tired:
                    vel = Vector2.zero;
                    StepPhysics(dt, gravity);
                    if (t <= 0f) { Now = State.Rise; t = riseTime; Sfx.Play("bee_buzz", pos, 0.4f, 1.3f); }
                    return;
                default:        // rising again
                    Fly(dt, new Vector2(0f, 3f));
                    if (t <= 0f) { Now = State.Fly; cool = 0.4f; }
                    return;
            }
        }

        void Fly(float dt, Vector2 desired)
        {
            vel = Vector2.MoveTowards(vel, desired, accel * dt);
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos; vel = b.vel; grounded = false;
        }

        void Shoot()
        {
            Shots++;
            var from = new Vector2(pos.x + facing * 0.3f, pos.y + 0.2f);
            var s = World.SpawnById(stingId, from) as BossShot;
            if (s != null)
            {
                s.vel = aimDir * stingSpeed;
                s.lifetime = stingRange / stingSpeed;
                s.owner = this;
            }
            Sfx.Play("bee_dart", pos, 0.6f, 1.4f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = Now == State.Aim ? 2 : Now == State.Drop || Now == State.Tired ? 3 : (int)(Time.time * 18f) % 2;
            sr.sprite = frames[f];
        }
    }
}
