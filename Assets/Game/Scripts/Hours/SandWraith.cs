using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours: the sand wraith, in place of a snake. A hunched shape of running sand that walks its floor and,
    /// with the player close, shows a "!" and lunges claws first (1). Struck down it falls to a heap of sand - its eyes
    /// still lit in it - and after 'reformTime' it stands up again, whole: stomp the heap (or wear the Hourglass Charm) and
    /// it is gone for good.
    /// </summary>
    public class SandWraith : Snake
    {
        public float reformTime = 3f;
        [Tooltip("Walking (two), lunging, a heap.")] public Sprite[] frames;

        bool heap;
        float heapT;
        int fullHealth;

        /// <summary>Lying in a heap (tests).</summary>
        public bool Heap => heap;
        public override bool Attacking => !heap && base.Attacking;
        public override bool IsStompable => true;
        protected override string RearSound => "sand_sink";
        public override void OnSpawn() { base.OnSpawn(); heap = false; fullHealth = Mathf.Max(1, maxHealth); }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (Dead) return false;
            if (heap)
            {
                // only a foot (or a blast) ends a heap of sand
                if (d.type != DamageType.Stomp && d.type != DamageType.Explosion) return false;
                health = 0; Die(d); return true;
            }
            if (d.amount >= health)
            {
                var run = RunSession.Current;
                if (run != null && run.stats.sandBane > 0f) return base.TakeDamage(d);
                heap = true; heapT = reformTime; health = fullHealth; melee = MeleePhase.None; vel.x = 0f;
                Fx.Dust(pos, 10); Sfx.Play("sand_sink", pos, 0.8f, 0.9f);
                return true;
            }
            return base.TakeDamage(d);
        }

        public override void Tick(float dt)
        {
            if (heap)
            {
                heapT -= dt;
                vel.x = 0f;
                StepPhysics(dt, gravity);
                if (heapT <= 0f) { heap = false; Fx.Dust(pos, 8); Sfx.Play("sand_sink", pos, 0.7f, 1.3f); }
                return;
            }
            base.Tick(dt);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            sr.sprite = heap ? frames[3] : melee == MeleePhase.Strike || melee == MeleePhase.Windup ? frames[2] : frames[(int)(Time.time * 4f) % 2];
        }
    }
}
