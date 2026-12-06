using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Reborn Ashwing's twin: a shade of blue fire, its own diving picture half seen. It hangs where it split off,
    /// turned to the player, and does nothing (it cannot hurt anyone) until Ashwing sends it; then it stoops head first
    /// along its flight - the picture turned so the beak leads - and bursts on the floor.
    /// </summary>
    public class AshShade : BossShot
    {
        [Tooltip("The way the beak points in the picture, degrees from straight right (the diving picture points down and forward).")]
        public float artAngle = -38f;

        /// <summary>Hanging, waiting its turn: it cannot hurt anyone.</summary>
        public bool Waiting => vel.sqrMagnitude < 0.01f;

        public override void OnSpawn()
        {
            base.OnSpawn();
            harmless = 999f;
        }

        /// <summary>Sends it down at a point, head first.</summary>
        public void Stoop(Vector2 at, float speed)
        {
            var d = at - pos;
            vel = (d.sqrMagnitude > 0.01f ? d.normalized : Vector2.down) * speed;
            harmless = 0f;
            life = Mathf.Max(life, 2f);
        }

        public override void Tick(float dt)
        {
            if (Waiting) life = Mathf.Max(life, 1f);       // (it lasts as long as it waits)
            base.Tick(dt);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            if (Waiting)
            {
                var p = World != null ? World.Player : null;
                sr.flipX = p != null && p.pos.x < pos.x;
                sr.transform.localRotation = Quaternion.identity;
                return;
            }
            // head first: flying left the picture is mirrored, and the turn is measured on the mirrored flight
            bool left = vel.x < 0f;
            sr.flipX = left;
            float a = Mathf.Atan2(vel.y, left ? -vel.x : vel.x) * Mathf.Rad2Deg - artAngle;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, left ? -a : a);
        }
    }
}
