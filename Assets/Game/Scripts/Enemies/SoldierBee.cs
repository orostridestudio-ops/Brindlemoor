using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive: a soldier bee, twice the size of a worker, guarding its patch of the hive. It hangs in the air where
    /// it was posted and does not chase. When the player passes under it (in line, nothing between) it draws up and
    /// shivers - the tell - then plunges straight down, sting first (1); its sting goes into the floor and holds it a
    /// moment (strike it then), and it climbs back to its post. Two strokes; a stomp does it too.
    /// </summary>
    public class SoldierBee : Enemy
    {
        public float hoverSpeed = 2.5f;
        [Tooltip("How far to either side of its post it sees someone under it (tiles).")] public float reach = 1.3f;
        [Tooltip("How far down it sees (cells).")] public float depth = 7f;
        public float tell = 0.45f;
        public float plungeSpeed = 13f;
        [Tooltip("Seconds its sting holds it in the floor: the opening.")] public float stuckTime = 0.9f;
        public float climbSpeed = 3.5f;
        public SpriteAnim animFly, animPlunge;

        enum State { Guard, Tell, Plunge, Stuck, Climb }
        State state;
        float timer, bobT;
        Vector2 post;

        public bool Telling => state == State.Tell;
        public bool Plunging => state == State.Plunge;
        public bool Stuck => state == State.Stuck;
        public override bool Attacking => state == State.Plunge;

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            pos.y += 0.3f;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            post = pos;
            bobT = Random.value * 6f;
            state = State.Guard;
            anim?.Play(animFly);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            timer -= dt;
            bobT += dt * 8f;
            var p = Player;
            Vector2 want = Vector2.zero;
            switch (state)
            {
                case State.Guard:
                    want = (post + new Vector2(0f, Mathf.Sin(bobT * 0.4f) * 0.2f) - pos) * 3f;
                    if (want.magnitude > hoverSpeed) want = want.normalized * hoverSpeed;
                    if (stunTimer <= 0f && p != null && !p.IsDead && Mathf.Abs(p.pos.x - pos.x) < reach && p.pos.y < pos.y - 0.3f && pos.y - p.pos.y < depth
                        && World.LineClear(Center, p.Center))
                    {
                        state = State.Tell; timer = tell;
                        OnMeleeWindup();
                        Sfx.Play("bee_buzz", pos, 0.7f, 0.8f);
                    }
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    break;
                case State.Tell:
                    want = new Vector2(Mathf.Sin(bobT * 6f) * 1.5f, 0.6f);
                    if (p != null && Mathf.Abs(p.pos.x - pos.x) < 2.5f) want.x += (p.pos.x - pos.x) * 3f;      // over them
                    if (timer <= 0f) { state = State.Plunge; vel = new Vector2(0f, -plungeSpeed); anim?.Play(animPlunge); Sfx.Play("bee_dart", pos, 0.8f, 0.7f); }
                    break;
                case State.Plunge:
                    want = new Vector2(0f, -plungeSpeed);
                    break;
                case State.Stuck:
                    vel = Vector2.zero;
                    if (timer <= 0f) { state = State.Climb; anim?.Play(animFly); }
                    break;
                case State.Climb:
                    want = (post - pos).normalized * climbSpeed;
                    if ((post - pos).sqrMagnitude < 0.04f) state = State.Guard;
                    break;
            }
            if (state == State.Plunge) vel = want;
            else if (state != State.Stuck) vel = Vector2.MoveTowards(vel, stunTimer > 0f ? Vector2.zero : want, 20f * dt);
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos; vel = b.vel;
            if (state == State.Plunge && (b.landed || b.grounded || b.hitLeft || b.hitRight || timer < -1.5f))
            {
                state = State.Stuck; timer = stuckTime; vel = Vector2.zero;
                Fx.Dust(pos, 5);
                Sfx.Play("thud", pos, 0.6f, 1.4f);
            }
            if (state == State.Climb && (b.hitCeiling || b.hitLeft || b.hitRight)) { post = pos; state = State.Guard; }
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (state == State.Guard && d.source is PlayerController) { state = State.Tell; timer = tell; }      // struck from below: it answers
            return base.TakeDamage(d);
        }
    }
}
