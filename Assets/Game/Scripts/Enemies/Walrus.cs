using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Frostdeep: the walrus hunter. A heavy walrus on two feet in a hooded parka, a blowpipe of bone in its tusks. It
    /// keeps its distance - too near, it shuffles back (slowly: it is no runner on the ice). Seeing the player it puffs
    /// out its cheeks with the pipe at its lips (the tell), then blows an ice dart straight at where the player was:
    /// 1 harm. Step or jump out of the line. Touching it does nothing; two blows, or a stomp and a blow, kill it.
    /// </summary>
    public class Walrus : Enemy
    {
        public float sight = 8.5f, nearest = 2.5f;
        public float walkSpeed = 1.1f;
        public float aimTime = 0.6f, coolTime = 1.8f;
        public float dartSpeed = 10f;
        public string dartId = "icedart";
        [Tooltip("Pictures: standing 0/1 (breathing), aiming (cheeks puffed, pipe up), blowing.")] public Sprite[] frames;

        public enum State { Watch, Aim, Blow }
        public State Now { get; private set; }
        public int Darts { get; private set; }
        float t, cool;
        Vector2 aimAt;

        public override bool Attacking => false;           // the dart does the harm

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            cool = 0.8f;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt; cool -= dt;
            float want = 0f;
            if (stunTimer > 0f) Now = State.Watch;
            else switch (Now)
            {
                case State.Aim:
                    if (t <= 0f) { Blow(); Now = State.Blow; t = 0.25f; }
                    break;
                case State.Blow:
                    if (t <= 0f) { Now = State.Watch; cool = coolTime; }
                    break;
                default:
                    if (p == null || p.IsDead) break;
                    float dx = p.pos.x - pos.x;
                    if (Mathf.Abs(dx) > 0.3f) facing = dx > 0f ? 1 : -1;
                    if (!SeesPlayer(sight)) break;
                    if (Mathf.Abs(dx) < nearest && grounded && !CannotBackOff(-facing)) want = -facing * walkSpeed;     // too near: back off
                    else if (cool <= 0f && grounded)
                    {
                        Now = State.Aim; t = aimTime;
                        aimAt = p.Center;
                        Sfx.Play("chirp", pos, 0.45f, 0.6f);
                        Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "!", new Color(0.7f, 0.9f, 1f), 0.45f);
                    }
                    break;
            }
            if (grounded) vel.x = Mathf.MoveTowards(vel.x, want, 12f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        bool CannotBackOff(int dir)
        {
            var g = World.Grid;
            int x = Mathf.FloorToInt(pos.x + dir * (size.x * 0.5f + 0.2f)), y = Mathf.FloorToInt(pos.y + 0.1f);
            return g.IsSolid(x, y) || !g.IsSolid(x, y - 1) || g.IsSpike(x, y);          // a wall, or a drop: it stays put
        }

        void Blow()
        {
            Darts++;
            var from = new Vector2(pos.x + facing * (size.x * 0.5f + 0.15f), pos.y + size.y * 0.62f);
            Vector2 d = aimAt - from;
            if (d.sqrMagnitude < 0.01f) d = new Vector2(facing, 0f);
            var s = World.SpawnById(dartId, from) as BossShot;
            if (s != null) { s.vel = d.normalized * dartSpeed; s.owner = this; }
            Sfx.Play("bee_dart", pos, 0.6f, 0.7f);
        }

        protected override void OnHurt(in DamageInfo d) { base.OnHurt(d); stunTimer = Mathf.Max(stunTimer, 0.5f); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = Now == State.Aim ? 2 : Now == State.Blow ? 3 : (int)(Time.time * 1.5f + pos.x) % 2;
            sr.sprite = frames[f];
        }
    }
}
