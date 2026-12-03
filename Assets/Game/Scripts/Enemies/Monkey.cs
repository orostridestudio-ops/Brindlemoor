using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: a canopy monkey. It never comes to blows: it keeps its distance, and whenever it sees the
    /// player from a way off it raises a hard nut (the tell) and lobs it at where they stand (1). Come close and it
    /// skips away from you. One stroke or a stomp.
    /// </summary>
    public class Monkey : Enemy
    {
        public float speed = 1.6f;
        public float fleeSpeed = 4.2f;
        [Tooltip("How far it sees the player to throw at them (tiles).")] public float sight = 8f;
        [Tooltip("Closer than this it skips away instead of throwing.")] public float tooClose = 2.6f;
        public float windup = 0.5f, cooldown = 1.8f;
        [Tooltip("Seconds a lobbed nut takes to come down where the player stood.")] public float flight = 0.75f;
        public string nutId = "nut";
        public SpriteAnim animWalk;
        public SpriteAnim animThrow;

        float throwT = -1f, cool = 0.8f;
        /// <summary>How many nuts it has thrown (tests).</summary>
        public int Thrown { get; private set; }
        public bool WindingUp => throwT > 0f;

        public override void OnSpawn()
        {
            base.OnSpawn();
            anim?.Play(animWalk);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            cool -= dt;
            float target = 0f;
            bool sees = p != null && !p.IsDead && SeesPlayer(sight);
            float dx = p != null ? p.pos.x - pos.x : 0f;
            if (stunTimer > 0f) { throwT = -1f; }
            else if (throwT > 0f)
            {
                throwT -= dt;
                anim?.Play(animThrow);
                if (throwT <= 0f) Throw(p);
            }
            else if (sees && Mathf.Abs(dx) < tooClose && Mathf.Abs(p.pos.y - pos.y) < 1.5f)
            {
                // too close: skip away (not off a ledge)
                int away = dx > 0f ? -1 : 1;
                facing = -away;
                if (!BlockedAhead(away)) target = away * fleeSpeed;
                anim?.Play(animWalk);
            }
            else if (sees && cool <= 0f)
            {
                throwT = windup; facing = dx >= 0f ? 1 : -1;
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
            }
            else
            {
                anim?.Play(animWalk);
                target = PatrolStep() * speed;
                if (sees) facing = dx >= 0f ? 1 : -1;
            }
            vel.x = Mathf.MoveTowards(vel.x, target, 30f * dt);
            var b = StepPhysics(dt, gravity);
            if ((b.hitLeft || b.hitRight) && throwT <= 0f) facing = -facing;
            CheckSpikes(b);
        }

        void Throw(PlayerController p)
        {
            cool = cooldown;
            if (p == null || p.IsDead) return;
            var from = new Vector2(pos.x + facing * 0.3f, pos.y + size.y);
            var nut = World.SpawnById(nutId, from) as BossShot;
            if (nut == null) return;
            nut.owner = this;
            nut.vel = Boss_Lob(from, p.Center, nut.fall > 0f ? nut.fall : 30f, flight);
            Thrown++;
            Sfx.Play("throw", pos, 0.6f, 1.3f);
        }

        static Vector2 Boss_Lob(Vector2 from, Vector2 to, float g, float t)
        {
            Vector2 d = to - from;
            return new Vector2(d.x / t, d.y / t + 0.5f * g * t);
        }
    }
}
