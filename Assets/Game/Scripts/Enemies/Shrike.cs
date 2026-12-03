using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: a briar shrike, a grey bird with a black mask and a hooked beak, the size of a hand. It never
    /// roosts long: it flits near where it was found, and once it notices the player it keeps to one side of them, a
    /// little above. Then it draws its head back (the tell: it hovers, flapping in place) and darts in a straight line
    /// at where they were - only the dart hurts (1) - and flies off to come round again. One stroke; a stomp does it too.
    /// </summary>
    public class Shrike : Enemy
    {
        public float speed = 4f;
        public float accel = 14f;
        public float notice = 6.5f;
        [Tooltip("How far from the player it keeps while it lines up its dart.")] public float keep = 2.6f;
        public float windup = 0.42f, dartTime = 0.32f, dartSpeed = 10f, recover = 0.9f;
        public SpriteAnim animFly;
        public SpriteAnim animDart;
        [Tooltip("Sounds: when it notices the player, and its dart (the worker bee of the Waxhive uses its own).")] public string callSfx = "shrike_call", dartSfx = "shrike_dart";

        Vector2 home, dartDir;
        bool noticed;
        float bobT;
        int side = 1;
        public bool Darting => melee == MeleePhase.Strike;
        public bool Noticed => noticed;

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            pos.y += 0.4f;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            home = pos;
            anim?.Play(animFly);
            bobT = Random.value * 6f;
            side = Random.value < 0.5f ? -1 : 1;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            bobT += dt * 9f;
            if (!noticed && p != null && !p.IsDead && (p.Center - Center).sqrMagnitude < notice * notice && World.LineClear(Center, p.Center))
            {
                noticed = true;
                Sfx.Play(callSfx, pos, 0.6f);
            }
            Vector2 desired;
            if (stunTimer > 0f) desired = Vector2.zero;
            else if (noticed && p != null && !p.IsDead)
            {
                Vector2 spot = p.Center + new Vector2(side * keep, 1.2f);
                Vector2 to = p.Center - Center;
                bool lined = (spot - Center).sqrMagnitude < 1.2f && World.LineClear(Center, p.Center);
                if (melee != MeleePhase.Strike) facing = to.x >= 0f ? 1 : -1;
                if (Melee(dt, lined, windup, dartTime, recover))
                {
                    anim?.Play(animDart);
                    if (melee == MeleePhase.Strike) desired = dartDir * dartSpeed;
                    else desired = new Vector2(Mathf.Sin(bobT * 3f) * 0.6f, 0f);           // shivers in place: the tell
                    if (melee == MeleePhase.Strike) vel = desired;
                }
                else if (melee == MeleePhase.Recover) { anim?.Play(animFly); desired = (Center - p.Center).normalized * speed * 0.8f + Vector2.up * 1.5f; }
                else { anim?.Play(animFly); desired = (spot - Center).normalized * speed + new Vector2(0f, Mathf.Sin(bobT) * 1.2f); }
            }
            else desired = (home - pos) * 2f + new Vector2(Mathf.Sin(bobT * 0.5f) * 1.2f, Mathf.Sin(bobT) * 0.8f);
            vel = Vector2.MoveTowards(vel, desired, (melee == MeleePhase.Strike ? 60f : accel) * dt);
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos; vel = b.vel;
            if ((b.hitLeft || b.hitRight || b.landed) && melee == MeleePhase.Strike) { melee = MeleePhase.Recover; side = -side; }
        }

        protected override void OnMeleeStrike()
        {
            var p = Player;
            Vector2 to = p != null ? p.Center - Center : Vector2.down;
            dartDir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.down;
            facing = dartDir.x >= 0f ? 1 : -1;
            Sfx.Play(dartSfx, pos, 0.7f);
        }

        protected override void OnMeleeWindup()
        {
            base.OnMeleeWindup();
            side = Random.value < 0.35f ? -side : side;       // (now and then it comes round from the other side next time)
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            noticed = true;
            return base.TakeDamage(d);
        }
    }
}
