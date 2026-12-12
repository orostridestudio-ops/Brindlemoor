using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// A segment shed by the Scolex when she is struck: a flat slab of her that inches along the floor after the player,
    /// humping as it goes. Close by it humps up with a "!" over it (the tell), then lunges and bites (1), and lies flat a
    /// moment after - easy to strike. Touching it otherwise does nothing; two blows break it. It pays nothing (summoned).
    /// </summary>
    public class Proglottid : Enemy
    {
        public float speed = 0.7f;
        public float biteRange = 1f, biteWindup = 0.5f, biteTime = 0.16f, biteLunge = 3.5f;
        [Tooltip("Lying flat after its bite.")] public float biteRecover = 1f;
        [Tooltip("Flat, humped.")] public Sprite[] frames;
        float step;

        /// <summary>Tests: in the middle of its tell, or of its bite.</summary>
        public bool Telling => melee == MeleePhase.Windup;
        public bool Biting => melee == MeleePhase.Strike;

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var p = Player;
            if (stunTimer <= 0f && grounded)
            {
                bool sameFloor = p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 0.9f;
                bool near = sameFloor && Mathf.Abs(p.pos.x - pos.x) < biteRange;
                if (melee == MeleePhase.None && p != null && !p.IsDead && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
                if (Melee(dt, near, biteWindup, biteTime, biteRecover))
                    vel.x = melee == MeleePhase.Strike ? (BlockedAhead(facing) ? 0f : facing * biteLunge) : 0f;
                else if (melee == MeleePhase.Recover) vel.x = 0f;            // lying flat after its bite
                else
                {
                    // it inches: a push, then a rest
                    float pulse = Mathf.Max(0f, Mathf.Sin(step * 4f));
                    vel.x = BlockedAhead(facing) ? 0f : facing * speed * 2f * pulse;
                }
            }
            else if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            step += dt;
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        protected override void OnMeleeStrike() { Sfx.Play("snap", pos, 0.5f, 1.2f); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 2) return;
            bool humped = melee == MeleePhase.Windup || melee == MeleePhase.Strike
                || (melee == MeleePhase.None && Mathf.Sin(step * 4f) > 0.2f);
            sr.sprite = frames[humped ? 1 : 0];
            sr.transform.localPosition = melee == MeleePhase.Windup ? new Vector3(World.Frame % 4 < 2 ? 0.02f : -0.02f, 0f, 0f) : Vector3.zero;
        }
    }
}
