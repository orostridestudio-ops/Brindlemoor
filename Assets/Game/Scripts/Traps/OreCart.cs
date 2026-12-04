using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep: an ore cart on a short rail along a floor - a tool, not a ride. Strike it with the blade, throw
    /// something at it or let a blast push it, and it runs along its rail at 'pushSpeed', slowing by 'drag' each second.
    /// Running fast it rams what is in its way: a creature takes 'ramDamage', the player 'playerDamage' (and is thrown
    /// aside). Where its rail ends against rock it slams into it: rock and rubble that are not bedrock break, two cells
    /// high (that is how to open a wall of rubble with no bomb, or a vault at a rail's end); at an open end a buffer
    /// stops it. Nothing breaks it. No one rides it and nothing stands on it (it is not part of the grid).
    /// Spawn point: the cell it stands on (its middle); text = "x0,x1" the cells its rail runs over.
    /// </summary>
    public class OreCart : Entity
    {
        [Tooltip("Cells a second a blow sends it.")] public float pushSpeed = 7f;
        [Tooltip("Cells a second it loses each second.")] public float drag = 1.5f;
        [Tooltip("Speed above which it rams and breaks.")] public float ramSpeed = 3f;
        public int ramDamage = 3;
        public int playerDamage = 1;
        public Sprite railSprite, bufferSprite;

        int row, x0, x1;
        float v;
        bool wallLeft, wallRight;
        readonly List<Entity> rammed = new List<Entity>();
        readonly List<Transform> fixedParts = new List<Transform>();
        readonly List<Vector2> fixedAt = new List<Vector2>();
        static readonly List<Entity> near = new List<Entity>();

        public float Speed => v;
        public int RailStart => x0;
        public int RailEnd => x1;
        public override bool CanBeHitByItems => true;
        public override bool IsHazard => false;
        float Half => size.x * 0.5f;

        public override void Configure(SpawnPoint sp)
        {
            row = sp.cell.y;
            x0 = x1 = sp.cell.x;
            if (!string.IsNullOrEmpty(sp.text))
            {
                var p = sp.text.Split(',');
                if (p.Length == 2 && int.TryParse(p[0], out int a) && int.TryParse(p[1], out int b)) { x0 = a; x1 = b; }
            }
            pos = new Vector2(sp.cell.x + 0.5f, row);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            pos.x = Mathf.Clamp(pos.x, x0 + Half, x1 + 1 - Half);
            var g = World.Grid;
            wallLeft = g.IsSolid(x0 - 1, row);
            wallRight = g.IsSolid(x1 + 1, row);
            if (sr == null) return;
            for (int cx = x0; cx <= x1; cx++) Fixed(railSprite, new Vector2(cx + 0.5f, row), -1);
            if (!wallLeft) Fixed(bufferSprite, new Vector2(x0 - 0.5f, row), -2);
            if (!wallRight) Fixed(bufferSprite, new Vector2(x1 + 1.5f, row), -2);
        }

        void Fixed(Sprite s, Vector2 at, int order)
        {
            if (s == null) return;
            var go = new GameObject("rail");
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder + order;
            fixedParts.Add(go.transform); fixedAt.Add(at);
        }

        /// <summary>Sets it running that way (-1 / +1) at its push speed.</summary>
        public void Push(int dir, float speed = -1f)
        {
            if (dir == 0) return;
            v = dir * (speed > 0f ? speed : pushSpeed);
            rammed.Clear();
            Sfx.Play("metal_clank", pos, 0.6f, 0.8f);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) => Push(dir);

        public override bool TakeDamage(in DamageInfo d)
        {
            if (d.source is Item it) { Push(it.vel.x >= 0f ? 1 : -1); return true; }
            if (d.knockback.x != 0f) Push(d.knockback.x > 0f ? 1 : -1);
            return false;
        }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) =>
            Push(pos.x >= center.x ? 1 : -1);

        public override void Tick(float dt)
        {
            if (v == 0f) return;
            int dir = v > 0f ? 1 : -1;
            float nx = pos.x + v * dt;
            float lo = x0 + Half, hi = x1 + 1 - Half;
            bool fast = Mathf.Abs(v) >= ramSpeed;
            if (nx <= lo || nx >= hi)
            {
                nx = Mathf.Clamp(nx, lo, hi);
                if (dir < 0 ? wallLeft : wallRight)
                {
                    if (fast) Slam(dir < 0 ? x0 - 1 : x1 + 1);
                    else Sfx.Play("thud", pos, 0.5f);
                }
                else Sfx.Play("metal_clank", pos, 0.6f, 1.2f);
                pos.x = nx;
                v = 0f;
                return;
            }
            pos.x = nx;
            v = Mathf.MoveTowards(v, 0f, drag * dt);
            if (World.Frame % 10 == 0) Sfx.Play("gear_grind", pos, 0.25f, 0.8f);
            if (fast) Ram(dir);
        }

        void Ram(int dir)
        {
            World.Query(new Rect(pos.x - Half - 0.1f, pos.y, size.x + 0.2f, size.y), near, e => e != this && !e.Dead && (e.IsEnemy || e is PlayerController));
            foreach (var e in near)
            {
                if (rammed.Contains(e)) continue;
                if (dir > 0 ? e.pos.x < pos.x - 0.2f : e.pos.x > pos.x + 0.2f) continue;        // (only what is ahead of it)
                rammed.Add(e);
                var knock = new Vector2(dir * 5f, 4f);
                e.TakeDamage(new DamageInfo(e is PlayerController ? playerDamage : ramDamage, DamageType.Generic, this, knock, "an ore cart"));
                Fx.Sparks(e.Center, new Color(1f, 0.8f, 0.5f), 4, 3f);
            }
        }

        /// <summary>It runs into the rock at its rail's end: what is not bedrock breaks, two cells high.</summary>
        void Slam(int cx)
        {
            Fx.Shake(0.25f);
            Sfx.Play("crack", pos, 0.9f, 0.9f);
            for (int y = row; y <= row + 1; y++)
            {
                var t = World.Grid.Get(cx, y);
                if (t != TileType.Bedrock && t != TileType.Empty && World.Grid.IsDestructible(cx, y)) World.DestroyTile(cx, y);
            }
            var g = World.Grid;
            wallLeft = g.IsSolid(x0 - 1, row);
            wallRight = g.IsSolid(x1 + 1, row);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            for (int i = 0; i < fixedParts.Count; i++) if (fixedParts[i] != null) fixedParts[i].position = fixedAt[i];
        }
    }
}
