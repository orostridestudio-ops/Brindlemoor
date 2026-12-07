using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The mirror swallow: sleeps on the ceiling, then flies loops about where it woke. It sees the player: it stops
    /// dead ("!", 0.5 s, aimed at where the player is then) - then it darts that way: 1 harm. A dart that runs into the lake goes through it and on in the other world. One blow.
    /// </summary>
    public class MirrorSwallow : Enemy
    {
        [Tooltip("Pictures: gliding, darting.")] public Sprite[] frames;
        public float speed = 3.4f;
        public float wakeRange = 6.5f;
        public float aimTime = 0.5f;
        public float dartSpeed = 12f;
        public float dartLength = 8f;
        public float rest = 1.4f;

        enum State { Asleep, Loop, Aim, Dart, Rest }
        State state;
        Vector2 home, dir;
        float t, loopT, dartLeft;

        public bool Aiming => state == State.Aim;
        public bool Darting => state == State.Dart;
        public override bool Attacking => state == State.Dart;

        public override void Configure(SpawnPoint sp) { HangFromCeiling(sp); facing = 1; }

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Asleep;
            loopT = Random.value * 6f;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var p = Player;
            bool alive = p != null && !p.IsDead;
            if (state == State.Asleep)
            {
                if (SeesPlayer(wakeRange)) { state = State.Loop; home = pos + Vector2.down * 1.5f; t = 0.8f; Sfx.Play("bat", pos, 0.5f, 1.6f); }
                return;
            }
            if (stunTimer > 0f && state != State.Dart) state = State.Rest;
            t -= dt;
            Vector2 desired = Vector2.zero;
            switch (state)
            {
                case State.Loop:
                    loopT += dt * 2.4f;
                    // a loop about its home, following the player a little
                    if (alive) home = Vector2.MoveTowards(home, p.Center + new Vector2(0f, 2.2f), dt * 1.2f);
                    desired = (home + new Vector2(Mathf.Cos(loopT) * 1.6f, Mathf.Sin(loopT) * 0.9f) - Center) * 3f;
                    if (desired.magnitude > speed) desired = desired.normalized * speed;
                    if (desired.x != 0f) facing = desired.x > 0 ? 1 : -1;
                    if (t <= 0f && alive && SeesPlayer(wakeRange))
                    {
                        state = State.Aim; t = aimTime;
                        Vector2 to = p.Center - Center;
                        dir = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.down;
                        facing = dir.x >= 0 ? 1 : -1;
                        vel = Vector2.zero;
                        Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                        Sfx.Play("beam_charge", pos, 0.4f, 2f);
                    }
                    break;
                case State.Aim:
                    vel = Vector2.zero;
                    if (t <= 0f) { state = State.Dart; dartLeft = dartLength; Sfx.Play("bat", pos, 0.8f, 1.9f); }
                    break;
                case State.Dart:
                    vel = dir * dartSpeed;
                    dartLeft -= dartSpeed * dt;
                    if (dartLeft <= 0f) { state = State.Rest; t = rest; }
                    break;
                case State.Rest:
                    desired = new Vector2(0f, 1.2f);
                    if (t <= 0f) { state = State.Loop; t = 0.6f; home = Center + Vector2.up * 0.5f; }
                    break;
            }
            if (state != State.Dart && state != State.Aim) vel = Vector2.MoveTowards(vel, desired, 10f * dt);
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos;
            if (state == State.Dart && (b.hitLeft || b.hitRight || b.hitCeiling || b.grounded)) { state = State.Rest; t = rest; vel = Vector2.zero; Fx.Sparks(Center, new Color(0.8f, 1f, 1f), 4, 1.2f); }
            else if (state != State.Dart) vel = b.vel;
        }

        protected override void OnMirrored()
        {
            // came through the lake mid-dart: it keeps its line, the other way up
            if (state == State.Dart) dir = new Vector2(dir.x, -dir.y);
            home = pos;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (frames != null && frames.Length >= 2 && sr != null) sr.sprite = frames[state == State.Dart || state == State.Aim ? 1 : 0];
        }

    }
}
