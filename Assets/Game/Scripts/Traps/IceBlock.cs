using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Frostdeep: a block of ice. At rest it is a cell of the grid (TileType.IceBlock: stand on it, climb on it); this
    /// draws it. A blow of the blade sends it sliding the way it was struck, straight on over the ice until it meets a
    /// wall, falling where the floor ends; whatever creature it runs into is hurt. Where it stops it is a block again
    /// (so one slid into a pit fills it). A bomb shatters it.
    /// </summary>
    public class IceBlock : Entity, ITileBound
    {
        public float slideSpeed = 8f;
        [Tooltip("How fast a blow from whoever wears the Ice Pick sends it.")] public float pickSpeed = 12f;
        public float gravity = 30f;
        public int damage = 2;

        bool sliding, settled;
        int dir = 1;
        readonly HashSet<Entity> struck = new HashSet<Entity>();
        static readonly List<Entity> near = new List<Entity>();

        public bool Sliding => sliding;
        public bool Settled => settled;
        public int Dir => dir;

        public override void Configure(SpawnPoint sp)
        {
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            // the generator put it in the grid already: it is a block there, whatever stands about
            var g = World.Grid;
            int cx = Mathf.FloorToInt(pos.x), cy = Mathf.FloorToInt(pos.y + 0.01f);
            if (g.Get(cx, cy) == TileType.IceBlock) { pos = new Vector2(cx + 0.5f, cy); World.RegisterTileEntity(cx, cy, this); settled = true; }
            else Settle();
        }

        /// <summary>Sends it sliding 'towards'.</summary>
        public void Kick(int towards, float speed)
        {
            if (settled) Unsettle();
            dir = towards >= 0 ? 1 : -1;
            sliding = true;
            vel = new Vector2(dir * speed, Mathf.Max(vel.y, 0f));
            struck.Clear();
            Sfx.Play("ice_slide", pos, 0.8f);
        }

        public override void OnWhipped(PlayerController p, int damage, int whipDir)
        {
            Kick(whipDir, RunSession.Current != null && RunSession.Current.stats.icePick > 0f ? pickSpeed : slideSpeed);
            Fx.Sparks(Center, new Color(0.8f, 0.95f, 1f), 4, 3f);
        }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int dmg) => Shatter();

        /// <summary>A bomb took its cell.</summary>
        public void OnTileDestroyed() { settled = false; Shatter(); }

        public override void Tick(float dt)
        {
            var g = World.Grid;
            if (settled)
            {
                int cx = Mathf.FloorToInt(pos.x), cy = Mathf.FloorToInt(pos.y + 0.01f);
                if (g.Get(cx, cy) != TileType.IceBlock) { settled = false; Shatter(); return; }
                // its floor gone (thin ice broke under it, a bomb): it falls
                if (!g.IsSolid(cx, cy - 1) && !g.IsPlatformTop(cx, cy - 1)) { Unsettle(); vel = Vector2.zero; }
                return;
            }
            if (sliding) vel.x = dir * Mathf.Max(Mathf.Abs(vel.x), 0.01f);
            // a hole in the floor as wide as it is: it drops into it (sliding on, it would skim over)
            if (sliding && grounded)
            {
                int hx = Mathf.FloorToInt(pos.x), hy = Mathf.FloorToInt(pos.y + 0.01f);
                float off = (pos.x - (hx + 0.5f)) * dir;
                if (off >= 0f && off < Mathf.Abs(vel.x) * dt + 0.01f && !g.IsSolid(hx, hy - 1) && !g.IsPlatformTop(hx, hy - 1))
                {
                    pos.x = hx + 0.5f; vel.x = 0f; sliding = false; grounded = false;
                }
            }
            var b = StepPhysics(dt, gravity);
            if (sliding)
            {
                if (grounded && World.Frame % 6 == 0) Fx.Dust(pos, 1);
                Strike();
                if (b.hitLeft || b.hitRight)
                {
                    Fx.Debris(new Vector2(pos.x + dir * 0.5f, pos.y + 0.5f), new Color(0.75f, 0.92f, 1f), 3);
                    Sfx.Play("thud", pos, 0.6f, 1.4f);
                    sliding = false; vel.x = 0f;
                }
            }
            else if (grounded) vel.x = 0f;
            if (!sliding && grounded) Settle();
        }

        /// <summary>Hurts the creatures it runs into while sliding.</summary>
        void Strike()
        {
            World.Query(Bounds, near);
            foreach (var e in near)
            {
                if (e == this || struck.Contains(e)) continue;
                if (e.IsEnemy && !(e is Boss))
                {
                    struck.Add(e);
                    e.TakeDamage(new DamageInfo(damage, DamageType.Contact, this, new Vector2(dir * 6f, 5f), "a block of ice"));
                }
            }
        }

        /// <summary>At rest: snaps to its cell and becomes a block of the grid there (or shatters, if that cell is taken).</summary>
        void Settle()
        {
            var g = World.Grid;
            int cx = Mathf.FloorToInt(pos.x), cy = Mathf.FloorToInt(pos.y + 0.01f);
            if (!g.IsEmpty(cx, cy) && !g.IsSpike(cx, cy)) { Shatter(); return; }
            World.Query(new Rect(cx + 0.05f, cy + 0.05f, 0.9f, 0.9f), near);
            foreach (var e in near) if (e != this && (e is PlayerController || e.IsEnemy)) { Shatter(); return; }
            pos = new Vector2(cx + 0.5f, cy); vel = Vector2.zero;
            g.Set(cx, cy, TileType.IceBlock);
            World.RegisterTileEntity(cx, cy, this);
            settled = true; sliding = false;
        }

        void Unsettle()
        {
            var g = World.Grid;
            int cx = Mathf.FloorToInt(pos.x), cy = Mathf.FloorToInt(pos.y + 0.01f);
            settled = false;
            if (g.Get(cx, cy) == TileType.IceBlock) g.Set(cx, cy, TileType.Empty);
            grounded = false;
        }

        public void Shatter()
        {
            if (Dead) return;
            if (settled) Unsettle();
            Fx.Debris(Center, new Color(0.75f, 0.93f, 1f), 9);
            Sfx.Play("ice_break", pos, 0.9f, 1.1f);
            Despawn();
        }
    }
}
