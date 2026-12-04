using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep: a mine rat, fat and quick, in packs of two or three (Mine.Fill lays the rest beside the first). It
    /// scurries about its floor; when the player is on its level and near, it runs at them at 'chaseSpeed' and rears to
    /// bite (a short tell, then the bite - only the bite hurts). Any blow kills it.
    /// </summary>
    public class MineRat : Enemy
    {
        public float speed = 2.2f;
        public float chaseSpeed = 4f;
        [Tooltip("How far it notices the player (cells, about its own level).")] public float sight = 6f;
        public float biteRange = 0.8f;
        public float biteWindup = 0.25f;
        public float biteTime = 0.12f;
        public float biteRecover = 0.7f;
        [Tooltip("Pictures: run, run, biting.")] public Sprite[] frames;

        float pause;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            if (stunTimer <= 0f && grounded)
            {
                bool alive = p != null && !p.IsDead;
                bool level = alive && Mathf.Abs(p.pos.y - pos.y) < 0.8f;
                bool close = level && Mathf.Abs(p.pos.x - pos.x) < biteRange;
                if (melee == MeleePhase.None && close && Mathf.Abs(p.pos.x - pos.x) > 0.05f) facing = p.pos.x > pos.x ? 1 : -1;
                if (Melee(dt, close, biteWindup, biteTime, biteRecover))
                    vel.x = melee == MeleePhase.Strike && !BlockedAhead(facing) ? facing * 2.5f : 0f;
                else if (level && Mathf.Abs(p.pos.x - pos.x) < sight && World.LineClear(Center, p.Center))
                {
                    int dir = p.pos.x > pos.x ? 1 : -1;
                    facing = dir;
                    vel.x = BlockedAhead(dir) ? 0f : dir * chaseSpeed;
                }
                else
                {
                    // scurry and stop, scurry and stop
                    pause -= dt;
                    if (pause < -1.2f) pause = 0.6f;
                    vel.x = pause > 0f ? 0f : PatrolStep() * speed;
                }
            }
            else if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
            if (World.Frame % 40 == 0 && Mathf.Abs(vel.x) > 1f) Sfx.Play("spider_skitter", pos, 0.25f, 1.5f);
        }

        protected override void OnMeleeWindup() { base.OnMeleeWindup(); Sfx.Play("chirp", pos, 0.4f, 0.7f); }
        protected override void OnMeleeStrike() { Sfx.Play("snap", pos, 0.5f, 1.6f); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 3) return;
            int f;
            if (melee == MeleePhase.Windup || melee == MeleePhase.Strike) f = 2;
            else f = grounded && Mathf.Abs(vel.x) > 0.05f ? (int)(Time.time * 14f) % 2 : 0;
            sr.sprite = frames[f];
        }
    }
}
