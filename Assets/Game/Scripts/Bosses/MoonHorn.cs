using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Mirth and Mourn's broken moon: one of its crescent horns, thrown out along the floor like a boomerang. It flies out
    /// at full speed for 'reach' tiles, swings round sharply and comes back as fast, spinning - so wherever the player
    /// stands it passes them fast, out or back (never crawling past at its turn). A wall never breaks it: it comes
    /// straight back off it at full speed. It always comes home: back at the spirit that threw it, it is caught (gone
    /// into its horns again). A blade does not
    /// break it (jump the low one, stay down under the high one).
    /// </summary>
    public class MoonHorn : BossShot
    {
        [Tooltip("Tiles it flies out before it swings round.")] public float reach = 9f;
        [Tooltip("How sharply it swings round there (tiles/s each second).")] public float turnBack = 40f;
        float startDir, spin, startX, speed;
        bool turning;

        /// <summary>Thrown: remembers which way and how fast it went out.</summary>
        public void Throw() { startDir = Mathf.Sign(vel.x); speed = Mathf.Abs(vel.x); startX = pos.x; spin = 0f; turning = false; Caught = false; }

        public override void Tick(float dt)
        {
            if (hang <= 0f && startDir != 0f)
            {
                if (!turning && (pos.x - startX) * startDir >= reach) turning = true;
                // (a wall ahead, out or back: it comes straight back off it at full speed, homewards)
                if (Mathf.Abs(vel.x) > 0.1f && WallAhead(Mathf.Sign(vel.x), dt))
                {
                    vel.x = -vel.x; startDir = -Mathf.Sign(vel.x); turning = true;
                    Sfx.Play("hit", pos, 0.5f, 1.4f);
                }
                if (turning && vel.x * startDir > -speed) vel.x = Mathf.Max(-speed, vel.x * startDir - turnBack * dt) * startDir;
                // (home: coming back, it reaches the spirit that threw it and is caught)
                if (turning && owner != null && !owner.Dead && vel.x * startDir < 0f && (owner.pos.x - pos.x) * Mathf.Sign(vel.x) <= 0.3f)
                {
                    Caught = true;
                    Fx.Sparks(Center, new Color(0.85f, 0.9f, 1f), 6, 2.5f);
                    Despawn();
                    return;
                }
            }
            base.Tick(dt);
        }
        /// <summary>Tests: it came home to the spirit (never broke on the way).</summary>
        [System.NonSerialized] public bool Caught;

        bool WallAhead(float dir, float dt)
        {
            var g = World.Grid;
            if (g == null) return false;
            int x = Mathf.FloorToInt(pos.x + dir * (size.x * 0.5f + speed * dt + 0.05f));
            int y = Mathf.FloorToInt(pos.y + size.y * 0.5f);
            return g.IsSolid(x, y);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            spin += Time.deltaTime * 900f;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, hang > 0f ? 0f : -startDir * spin);
            // (it spins about its middle, which stands half its height over where it runs: the low one skims the floor,
            // never half in it)
            sr.transform.localPosition = new Vector3(hang > 0f ? sr.transform.localPosition.x : 0f, size.y * 0.5f, 0f);
        }
    }
}
