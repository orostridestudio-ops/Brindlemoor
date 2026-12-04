using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Gearworks: a Tinker, a little clockwork mender with a big wrench. It potters about its floor; up close it swings
    /// the wrench (a short wind-up, then the blow - only the blow hurts). It cannot bear a machine out of order: when a
    /// switch it can see has left one so (a belt turned round, an arc coil switched off - PowerSwitch.WantsTinker) it
    /// hurries to the switch and strikes it, setting the machine back. It leaves doors alone (they shut by themselves).
    /// What the Spark Wrench set, it does not touch. One blow, a stomp or a thrown rock breaks it.
    /// </summary>
    public class Tinker : Enemy
    {
        public float speed = 1.6f;
        [Tooltip("Its hurry to a switch.")] public float fixSpeed = 2.4f;
        [Tooltip("How far (cells, about its own level) it sees a switch to set right.")] public float switchSight = 8f;
        [Header("Wrench")]
        public float swingRange = 1.2f;
        public float swingWindup = 0.4f;
        public float swingTime = 0.15f;
        public float swingRecover = 0.9f;
        [Tooltip("Seconds it winds up before it strikes a switch.")] public float fixWindup = 0.35f;
        [Tooltip("Pictures: walk, walk, wrench raised, wrench down.")] public Sprite[] frames;

        PowerSwitch goal;
        float look, fixTimer = -1f, rest;
        static readonly List<Entity> near = new List<Entity>();

        /// <summary>The switch it is on its way to set right, or null.</summary>
        public PowerSwitch Goal => goal;
        public bool Fixing => fixTimer >= 0f;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            rest -= dt;
            if (stunTimer <= 0f && grounded)
            {
                var p = Player;
                bool close = p != null && !p.IsDead && Mathf.Abs(p.pos.x - pos.x) < swingRange && Mathf.Abs(p.pos.y - pos.y) < 0.9f && World.LineClear(Center, p.Center);
                if (melee == MeleePhase.None && close && Mathf.Abs(p.pos.x - pos.x) > 0.1f) { facing = p.pos.x > pos.x ? 1 : -1; fixTimer = -1f; }
                if (Melee(dt, close && fixTimer < 0f, swingWindup, swingTime, swingRecover))
                    vel.x = melee == MeleePhase.Strike && !BlockedAhead(facing) ? facing * 2f : 0f;
                else Mend(dt);
            }
            else if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        /// <summary>Off to a switch whose machine is out of order, or about its floor.</summary>
        void Mend(float dt)
        {
            look -= dt;
            if (goal != null && (goal.Dead || !goal.WantsTinker)) { goal = null; fixTimer = -1f; }
            if (goal == null && look <= 0f && rest <= 0f) { look = 0.3f; goal = FindSwitch(); }
            if (goal == null) { vel.x = PatrolStep() * speed; return; }
            float dx = goal.pos.x - pos.x;
            if (Mathf.Abs(dx) > 0.55f)
            {
                fixTimer = -1f;
                int dir = dx > 0f ? 1 : -1;
                facing = dir;
                vel.x = BlockedAhead(dir) ? 0f : dir * fixSpeed;
                if (BlockedAhead(dir)) goal = null;       // (it cannot get there along its floor)
                return;
            }
            vel.x = 0f;
            if (fixTimer < 0f) { fixTimer = fixWindup; Sfx.Play("metal_clank", pos, 0.4f, 1.8f); }
            fixTimer -= dt;
            if (fixTimer > 0f) return;
            fixTimer = -1f;
            goal.Flip(false);
            goal = null; rest = 1f;
        }

        PowerSwitch FindSwitch()
        {
            World.Query(new Rect(pos.x - switchSight, pos.y - 1.2f, switchSight * 2f, 2.6f), near);
            PowerSwitch best = null; float bd = float.MaxValue;
            foreach (var e in near)
            {
                if (!(e is PowerSwitch s) || s.Dead || !s.WantsTinker) continue;
                if (Mathf.Abs(s.pos.y - pos.y) > 0.6f || !World.LineClear(Center, s.Center)) continue;
                float d = Mathf.Abs(s.pos.x - pos.x);
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        protected override void OnMeleeWindup() { base.OnMeleeWindup(); Sfx.Play("metal_clank", pos, 0.4f, 1.5f); }
        protected override void OnMeleeStrike() { Sfx.Play("clang", pos, 0.6f, 1.3f); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f;
            if (melee == MeleePhase.Windup || (fixTimer > 0f)) f = 2;
            else if (melee == MeleePhase.Strike || melee == MeleePhase.Recover) f = 3;
            else f = grounded && Mathf.Abs(vel.x) > 0.05f ? (int)(Time.time * (goal != null ? 10f : 6f)) % 2 : 0;
            sr.sprite = frames[f];
        }
    }
}
