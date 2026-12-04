using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep: a pocket of mine gas swelling out of the rock, in a cell of its own (TileType.GasPocket: solid). Fire
    /// sets it off - a burning mine torch close by (held, lying or thrown), a flame vent, a bomb's blast, another
    /// pocket going up: it hisses 'fuse' seconds, its seam burning white, then blows up like a bomb ('radius'): it
    /// breaks rock and rubble about it (the way through a rubble wall with no bomb), hurts all round and sets off the
    /// pockets its blast reaches. A blade or a thrown stone does nothing to it.
    /// The route check counts a pocket as rock that can be cleared, as it does rubble (LevelValidator.GearGrid).
    /// </summary>
    public class GasPocket : Entity, ITileBound
    {
        [Tooltip("Seconds it hisses once lit (fire set to it).")] public float fuse = 0.5f;
        [Tooltip("Seconds it hisses when another blast sets it off.")] public float chainFuse = 0.15f;
        [Tooltip("Blast radius (cells): a bomb's is about the same.")] public float radius = 2.2f;
        [Tooltip("Pictures: three of its slow swell, then lit.")] public Sprite[] frames;

        Vector2Int cell;
        float lit = -1f;
        bool gone;

        public bool Lit => lit >= 0f;
        public Vector2Int Cell => cell;
        public override bool CanBeHitByItems => true;
        public override bool IsHazard => false;

        public override void Configure(SpawnPoint sp)
        {
            cell = sp.cell;
            pos = new Vector2(cell.x + 0.5f, cell.y);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            World.RegisterTileEntity(cell.x, cell.y, this);
        }

        /// <summary>Fire reaches it: it hisses a moment, then blows up.</summary>
        public void Ignite(float after = -1f)
        {
            if (gone) return;
            float f = after >= 0f ? after : fuse;
            if (lit >= 0f && lit <= f) return;
            if (lit < 0f) Sfx.Play("hiss", Center, 0.8f, 1.3f);
            lit = f;
        }

        public override void Tick(float dt)
        {
            if (gone) return;
            if (World.Grid.Get(cell.x, cell.y) != TileType.GasPocket && lit < 0f) { Despawn(); return; }
            if (lit < 0f)
            {
                if (World.Frame % 61 == (cell.x * 7 + cell.y) % 61) Fx.Motes(Center + new Vector2(0f, 0.35f), new Color(0.8f, 0.9f, 0.45f, 0.6f), 2, 0.3f, 0.2f);       // a wisp of its gas
                return;
            }
            lit -= dt;
            if (World.Frame % 3 == 0) Fx.Sparks(Center + new Vector2(0f, -0.25f), new Color(1f, 0.85f, 0.4f), 2, 2.5f);
            if (lit > 0f) return;
            Blow();
        }

        void Blow()
        {
            if (gone) return;
            gone = true;
            if (World.Grid.Get(cell.x, cell.y) == TileType.GasPocket) World.Grid.Set(cell.x, cell.y, TileType.Empty);
            World.Explode(Center, radius, this, 1);
            Despawn();
        }

        /// <summary>Fire (a flame vent's, a torch's) sets it off; nothing else that strikes it does.</summary>
        public override bool TakeDamage(in DamageInfo d)
        {
            if (d.type == DamageType.Fire || d.type == DamageType.Explosion) Ignite(d.type == DamageType.Explosion ? chainFuse : -1f);
            return false;
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage)
        {
            if (source != this) Ignite(chainFuse);
        }

        /// <summary>Its rock was blown away: the gas goes up with it.</summary>
        public void OnTileDestroyed()
        {
            if (gone) return;
            Ignite(chainFuse);
        }

        /// <summary>The bot's plan: the pocket is gone without a blast (it planned with the way already open).</summary>
        public void Vent()
        {
            gone = true;
            if (World.Grid.Get(cell.x, cell.y) == TileType.GasPocket) World.Grid.Set(cell.x, cell.y, TileType.Empty);
            Despawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            if (lit >= 0f) sr.sprite = frames[3];
            else
            {
                int k = (int)(Time.time * 1.6f + cell.x * 0.37f) % 4;
                sr.sprite = frames[k == 3 ? 1 : k];
            }
        }

        // ------------------------------------------------------------------ fire

        static readonly List<Entity> near = new List<Entity>();

        /// <summary>Sets off every pocket within 'reach' of a flame at 'at' (a burning torch).</summary>
        public static void FireNear(World w, Vector2 at, float reach)
        {
            if (w == null) return;
            w.Query(new Rect(at.x - reach - 0.5f, at.y - reach - 0.5f, reach * 2f + 1f, reach * 2f + 1f), near);
            foreach (var e in near)
                if (e is GasPocket g && !g.Dead && (g.Center - at).sqrMagnitude <= (reach + 0.5f) * (reach + 0.5f)) g.Ignite();
        }
    }
}
