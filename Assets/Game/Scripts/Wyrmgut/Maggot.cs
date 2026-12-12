using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// A maggot hatched from a fly egg: it crawls after the player along its floor; close by it rears its head with a
    /// "!" (the tell) and bites (1). One blow, or a stomp.
    /// </summary>
    public class Maggot : Enemy
    {
        public float speed = 1.1f;
        public float biteRange = 0.95f, biteWindup = 0.4f, biteTime = 0.16f, biteLunge = 3.5f, biteRecover = 0.9f;
        [Tooltip("Crawling stretched, crawling bunched, biting.")] public Sprite[] frames;

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var p = Player;
            if (stunTimer <= 0f && grounded)
            {
                bool sameFloor = p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 0.9f;
                bool near = sameFloor && Mathf.Abs(p.pos.x - pos.x) < biteRange;
                if (melee == MeleePhase.None && sameFloor && Mathf.Abs(p.pos.x - pos.x) > 0.1f) facing = p.pos.x > pos.x ? 1 : -1;
                if (Melee(dt, near, biteWindup, biteTime, biteRecover))
                    vel.x = melee == MeleePhase.Strike ? (BlockedAhead(facing) ? 0f : facing * biteLunge) : 0f;
                else vel.x = sameFloor && !BlockedAhead(facing) ? facing * speed : PatrolStep() * speed * 0.6f;
            }
            else if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        protected override void OnMeleeStrike() { Sfx.Play("snap", pos, 0.5f, 1.5f); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 3) return;
            sr.sprite = melee == MeleePhase.Windup || melee == MeleePhase.Strike ? frames[2] : frames[Mathf.Abs(vel.x) > 0.05f ? (World.Frame / 8) % 2 : 0];
        }
    }
}
