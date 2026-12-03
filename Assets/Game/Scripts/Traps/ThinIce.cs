using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Frostdeep: a sheet of thin ice over a drop (a cell of TileType.ThinIce; this draws it and keeps its time).
    /// Whatever stands on it puts weight on it: it cracks, and once it has borne weight for 'breakTime' it breaks and
    /// what stood on it falls. Weight comes off it slowly while nothing stands on it. Run across without stopping and it
    /// holds. A broken sheet (or one a bomb took) freezes over again after 'reformTime', once nothing is in its cell.
    /// The Ice Pick (stats.icePick) makes it bear its wearer twice as long. The route check never rests on thin ice
    /// and never stands on one cell of it long (LevelValidator).
    /// </summary>
    public class ThinIce : Entity, ITileBound
    {
        [Tooltip("Seconds of weight it bears before it breaks.")] public float breakTime = 0.9f;
        [Tooltip("Seconds of weight it sheds per second while nothing stands on it.")] public float easeRate = 0.35f;
        [Tooltip("Seconds after breaking before it has frozen over again.")] public float reformTime = 8f;
        [Tooltip("Pictures: whole, cracked, about to go.")] public Sprite[] frames;

        Vector2Int cell;
        float load, gone = -1f;
        int shown = -1;
        static readonly List<Entity> near = new List<Entity>();

        /// <summary>How much of its weight it has borne (0..1).</summary>
        public float Load => load / breakTime;
        public bool Broken => gone >= 0f;
        public Vector2Int Cell => cell;

        public override void Configure(SpawnPoint sp)
        {
            cell = sp.cell;
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            World.RegisterTileEntity(cell.x, cell.y, this);
        }

        public override void Tick(float dt)
        {
            var g = World.Grid;
            if (gone >= 0f)
            {
                gone -= dt;
                if (gone > 0f) return;
                // frozen over again, unless something is in the way
                if (!g.IsEmpty(cell.x, cell.y) || Occupied()) { gone = 0.5f; return; }
                g.Set(cell.x, cell.y, TileType.ThinIce);
                World.RegisterTileEntity(cell.x, cell.y, this);
                gone = -1f; load = 0f;
                Fx.Sparks(new Vector2(cell.x + 0.5f, cell.y + 0.8f), new Color(0.75f, 0.95f, 1f), 4, 1.5f);
                Sfx.Play("ice_crack", pos, 0.25f, 1.6f);
                return;
            }
            if (g.Get(cell.x, cell.y) != TileType.ThinIce) { OnTileDestroyed(); return; }
            float weight = Weight();
            if (weight > 0f)
            {
                float before = load;
                load += dt * weight;
                if (before < breakTime * 0.4f && load >= breakTime * 0.4f) Crack(0.5f);
                if (before < breakTime * 0.75f && load >= breakTime * 0.75f) Crack(0.8f);
                if (load >= breakTime) { World.DestroyTile(cell.x, cell.y, false); return; }
            }
            else load = Mathf.Max(0f, load - easeRate * dt);
        }

        void Crack(float vol)
        {
            Sfx.Play("ice_crack", pos, vol, Random.Range(0.9f, 1.15f));
            Fx.Debris(new Vector2(cell.x + 0.5f, cell.y + 0.9f), new Color(0.7f, 0.92f, 1f), 2);
        }

        /// <summary>How fast weight goes on it now: 1 for each thing standing on it (half for whoever wears the Ice Pick).</summary>
        float Weight()
        {
            World.Query(new Rect(cell.x + 0.02f, cell.y + 0.95f, 0.96f, 0.15f), near);
            float w = 0f;
            foreach (var e in near)
            {
                if (e is ThinIce || !e.grounded || e.pos.y < cell.y + 0.98f || e.pos.y > cell.y + 1.05f) continue;
                if (e is PlayerController p) w += RunSession.Current != null && RunSession.Current.stats.icePick > 0f ? 0.5f : 1f;
                else if (e.IsEnemy || e.IsItem || e is IceBlock) w += 1f;
            }
            return Mathf.Min(w, 1.5f);
        }

        bool Occupied()
        {
            World.Query(new Rect(cell.x + 0.05f, cell.y + 0.05f, 0.9f, 0.9f), near);
            foreach (var e in near) if (!(e is ThinIce) && (e.IsEnemy || e.IsItem || e is PlayerController || e is IceBlock)) return true;
            return false;
        }

        /// <summary>It broke (its weight, or a bomb): gone for a while, then it freezes over again.</summary>
        public void OnTileDestroyed()
        {
            if (gone >= 0f) return;
            gone = reformTime; load = 0f;
            Fx.Debris(new Vector2(cell.x + 0.5f, cell.y + 0.8f), new Color(0.65f, 0.9f, 1f), 8);
            Sfx.Play("ice_break", pos, 0.9f);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 3) return;
            sr.enabled = gone < 0f;
            int f = load >= breakTime * 0.75f ? 2 : load >= breakTime * 0.4f ? 1 : 0;
            if (f == shown) return;
            shown = f;
            sr.sprite = frames[f];
        }
    }
}
