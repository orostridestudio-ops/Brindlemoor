using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive: a puddle of honey on the floor. Whoever walks through it is slowed to half speed while in it and a
    /// moment after (the Beekeeper's Veil keeps the honey off). Placed by the level generator (AreaConfig.honeyPuddleChance)
    /// on plain floor; the ones a glob of honey leaves ('Life' above 0) dry up after a while.
    /// </summary>
    public class HoneyPuddle : Entity
    {
        [Tooltip("How much slower whoever is in it goes (0.5 = half speed).")] public float slow = 0.5f;
        [Tooltip("Above 0: one left by a glob of honey - it dries up after so long.")] public float life;
        float left = -1f;

        public override void OnSpawn()
        {
            base.OnSpawn();
            left = life > 0f ? life : -1f;
            pos.y = Mathf.Round(pos.y);          // on the floor it landed on
            if (sr != null) sr.color = Color.white;
        }

        public override void Tick(float dt)
        {
            var g = World.Grid;
            if (!g.IsSolid(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y) - 1)) { Despawn(); return; }       // its floor is gone
            if (left > 0f)
            {
                left -= dt;
                if (sr != null && left < 1f) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left));
                if (left <= 0f) { Despawn(); return; }
            }
            var p = World.Player;
            if (p != null && !p.IsDead && p.grounded && Overlaps(p) && !Hive.HoneyProof) p.Slow(slow, 0.25f);
        }

        /// <summary>The player stands in it (tests).</summary>
        public bool Holds(PlayerController p) => p != null && Overlaps(p);
    }
}
