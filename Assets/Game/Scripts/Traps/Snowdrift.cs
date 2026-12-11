using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Frostdeep: a drift of soft snow on the floor. A fall into it does not hurt (however far), but whoever lands in
    /// it or walks through it sinks in and goes slowly a moment; in it the footing does not slide. A snow fox may lie
    /// hidden in it (SnowFox). The Sand Striders walk over it without sinking in. A bomb blows it away. Placed by the level generator (AreaConfig.snowdriftChance).
    /// </summary>
    public class Snowdrift : Entity
    {
        [Tooltip("How much slower whoever is in it goes (0.6 = 60% speed).")] public float slow = 0.6f;
        [Tooltip("Seconds the slow lasts after landing in it.")] public float sinkTime = 0.6f;

        static readonly List<Snowdrift> all = new List<Snowdrift>();
        bool wasIn;

        public override void OnSpawn()
        {
            base.OnSpawn();
            pos.y = Mathf.Round(pos.y);
            all.Add(this);
            World.Grid.SetSnow(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y), true);     // (its footing: TileGrid.IsSnow)
        }

        protected override void OnDespawn()
        {
            all.Remove(this);
            World.Grid.SetSnow(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y), false);
        }
        void OnDestroy() { all.Remove(this); }

        /// <summary>Whoever's feet are at 'feet' stands (or lands) in a drift.</summary>
        public static bool At(Vector2 feet)
        {
            foreach (var d in all)
                if (d != null && !d.Dead && Mathf.Abs(feet.x - d.pos.x) < d.size.x * 0.5f && feet.y > d.pos.y - 0.1f && feet.y < d.pos.y + d.size.y) return true;
            return false;
        }

        public override void Tick(float dt)
        {
            var g = World.Grid;
            if (!g.IsSolid(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y) - 1)) { Puff(); Despawn(); return; }       // its floor is gone
            var p = World.Player;
            bool inIt = p != null && !p.IsDead && p.grounded && Overlaps(p);
            // (the Sand Striders' wide soles go over it as over firm ground: no sinking in, no slowing - a fall is still caught)
            bool striders = RunSession.Current != null && RunSession.Current.stats.sandGrip > 0f;
            if (inIt && !striders)
            {
                p.SlowWhileIn(slow, wasIn ? 0.15f : sinkTime);
                if (!wasIn || (Mathf.Abs(p.vel.x) > 0.5f && World.Frame % 10 == 0)) Puff(wasIn ? 1 : 4);
            }
            wasIn = inIt;
        }

        void Puff(int n = 6) => Fx.Debris(new Vector2(pos.x, pos.y + 0.3f), new Color(0.94f, 0.97f, 1f), n);

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { Puff(10); Despawn(); }
    }
}
