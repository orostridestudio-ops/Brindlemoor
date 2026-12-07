using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The moon rabbit, a pestle in its arms: it hops after the player. Close by, it stops, lifts the pestle high
    /// (0.5 s) and brings it down: a ring of light runs along its floor two cells either way - 1 harm to whoever is
    /// standing on that floor (a jump clears it). It can be stomped. Two blows. Under the lake it is a shadow.
    /// </summary>
    public class MoonRabbit : Enemy
    {
        [Tooltip("Pictures: sitting, hopping, the pestle up, the slam.")] public Sprite[] frames;
        [Tooltip("The same, in the world below.")] public Sprite[] framesBelow;
        public float senseRange = 7f;
        public float hopSpeed = 3.2f;
        public float hopUp = 7.5f;
        public float hopRest = 0.45f;
        public float slamRange = 2.6f;
        public float raiseTime = 0.5f;
        public float waveTime = 0.2f;
        public float waveReach = 2.5f;
        public float recover = 1.1f;
        float hopT;
        bool waved;

        public bool Raising => melee == MeleePhase.Windup;
        public bool Slamming => melee == MeleePhase.Strike;
        public override bool Attacking => false;           // (the wave hurts, not the body)

        public override void OnSpawn() { base.OnSpawn(); if (facing == 0) facing = 1; hopT = Random.value; }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var p = Player;
            bool alive = p != null && !p.IsDead;
            if (stunTimer <= 0f && grounded)
            {
                bool close = alive && Mathf.Abs(p.pos.x - pos.x) < slamRange && Mathf.Abs(p.pos.y - pos.y) < 1f && World.LineClear(Center, p.Center);
                if (melee == MeleePhase.None && close) facing = p.pos.x >= pos.x ? 1 : -1;
                if (Melee(dt, close, raiseTime, waveTime, recover))
                {
                    vel.x = 0f;
                    if (melee == MeleePhase.Strike && alive && !waved)
                    {
                        // the wave: whoever stands on this floor within reach (feet on the ground, at the rabbit's height)
                        if (p.grounded && Mathf.Abs(p.pos.y - pos.y) < 0.35f && Mathf.Abs(p.pos.x - pos.x) < waveReach + 0.3f && !p.DashSafe)
                        {
                            waved = true;
                            p.TakeDamage(new DamageInfo(contactDamage, DamageType.Generic, this, new Vector2(Mathf.Sign(p.pos.x - pos.x + 0.01f) * 4f, 4f), "a moon rabbit's pestle"));
                        }
                    }
                }
                else
                {
                    waved = false;
                    vel.x = 0f;
                    hopT -= dt;
                    if (hopT <= 0f && alive && SeesPlayer(senseRange) && Mathf.Abs(p.pos.x - pos.x) > 1.2f)
                    {
                        facing = p.pos.x >= pos.x ? 1 : -1;
                        if (!WallAhead(facing) && !SpikesAhead(facing))
                        {
                            vel = new Vector2(facing * hopSpeed, hopUp); grounded = false;
                            hopT = hopRest;
                        }
                    }
                }
            }
            else if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        protected override void OnMeleeWindup() { base.OnMeleeWindup(); Sfx.Play("whip", pos, 0.3f, 0.7f); }

        protected override void OnMeleeStrike()
        {
            Sfx.Play("thud", pos, 0.8f, 1.4f);
            var c = new Color(0.85f, 0.95f, 1f);
            for (int i = 1; i <= 3; i++)
            {
                float d = i * waveReach / 3f;
                Fx.Sparks(new Vector2(pos.x + d, pos.y + 0.1f), c, 3, 1.4f);
                Fx.Sparks(new Vector2(pos.x - d, pos.y + 0.1f), c, 3, 1.4f);
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            var m = World != null && World.Grid != null ? World.Grid.mirror : null;
            var set = m != null && m.InB(pos.y) && framesBelow != null && framesBelow.Length >= 4 ? framesBelow : frames;
            if (sr == null || set == null || set.Length < 4) return;
            sr.sprite = set[melee == MeleePhase.Windup ? 2 : melee == MeleePhase.Strike || melee == MeleePhase.Recover && grounded ? 3 : !grounded ? 1 : 0];
        }
    }
}
