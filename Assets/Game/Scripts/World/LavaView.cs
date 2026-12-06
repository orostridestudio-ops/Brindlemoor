using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera: draws the lava of a level and burns what falls in it. One of these per level that has lava
    /// (Caldera). Every cell of a lava pool is drawn with the lava tiles (the top row with its rolling crest), in front
    /// of whatever sinks in it, and the surface gives off a red light. Each frame it looks over the pools for what has
    /// gone in: a thing thrown in is gone (Item.FellInLava: a rock, pot or crate leaves a crust to stand on, a bomb
    /// goes off), a creature that cannot bear it burns (Enemy.LavaProof). The player is the motor's (PlayerMotor: hitLava).
    /// </summary>
    public class LavaView : Entity
    {
        [Tooltip("The top cell of the lava, with its crest: frames.")] public Sprite[] topFrames;
        [Tooltip("A cell under the top: frames.")] public Sprite[] bodyFrames;
        public float frameTime = 0.22f;
        public Color glowColor = new Color(1f, 0.42f, 0.12f);

        class Cell { public int x, y; public bool top; public SpriteRenderer r; }
        readonly List<Cell> cells = new List<Cell>();
        readonly List<Light2D> lights = new List<Light2D>();
        static readonly List<Entity> near = new List<Entity>();
        bool dirty = true;
        TileGrid grid;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (sr != null) sr.enabled = false;
            grid = World.Grid;
            if (grid != null) grid.TileChanged += OnTileChanged;
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (grid != null) grid.TileChanged -= OnTileChanged;
        }

        void OnDestroy() { if (grid != null) grid.TileChanged -= OnTileChanged; }

        void OnTileChanged(int x, int y) { if (grid.PoolAt(x, y) >= 0) dirty = true; }

        public override void Tick(float dt)
        {
            var g = World.Grid;
            if (g == null) return;
            for (int i = 0; i < g.PoolCount; i++)
            {
                var p = g.GetPool(i);
                if (!p.lava) continue;
                World.Query(new Rect(p.xMin, p.yMin, p.xMax - p.xMin + 1, p.level - p.yMin + 0.5f), near);
                foreach (var e in near)
                {
                    if (e.Dead || e == this) continue;
                    if (e is Item it)
                    {
                        if (it.holder == null && g.InLava(it.Center.x, it.pos.y + 0.1f)) it.FellInLava(Mathf.FloorToInt(p.level - 0.01f));
                    }
                    else if (e is Enemy en && !en.LavaProof && g.InLava(en.pos.x, en.pos.y + 0.15f))
                    {
                        Fx.Sparks(en.Center, glowColor, 10, 5f);
                        Sfx.Play("lava_hiss", en.pos, 0.8f);
                        en.TakeDamage(new DamageInfo(99, DamageType.Fire, null, Vector2.zero, "lava"));
                    }
                }
            }
            // now and then a bubble of lava pops near the player
            var pl = World.Player;
            if (pl != null && World.Frame % 23 == 0)
                for (int i = 0; i < g.PoolCount; i++)
                {
                    var p = g.GetPool(i);
                    if (!p.lava || Mathf.Abs((p.xMin + p.xMax) * 0.5f - pl.pos.x) > 14f || Mathf.Abs(p.level - pl.pos.y) > 9f) continue;
                    float x = p.xMin + 0.5f + World.fxRandom.Next(p.xMax - p.xMin + 1);
                    if (g.InLava(x, p.level - 0.3f)) Fx.Sparks(new Vector2(x, p.level), glowColor, 2, 2.5f);
                    break;
                }
        }

        /// <summary>The lava's pictures are four cells wide (topFrames / bodyFrames: column by column, each its frames).</summary>
        public const int Columns = 4;

        void Rebuild()
        {
            dirty = false;
            foreach (var c in cells) if (c.r != null) Destroy(c.r.gameObject);
            foreach (var l in lights) if (l != null) Destroy(l.gameObject);
            cells.Clear(); lights.Clear();
            var g = World.Grid;
            if (g == null) return;
            for (int i = 0; i < g.PoolCount; i++)
            {
                var p = g.GetPool(i);
                if (!p.lava) continue;
                int litFrom = int.MinValue;
                for (int x = p.xMin; x <= p.xMax; x++)
                    for (int y = p.yMin; y <= p.yMax; y++)
                    {
                        if (!g.IsLava(x, y)) continue;
                        bool top = !g.IsLava(x, y + 1);
                        var go = new GameObject("Lava");
                        go.transform.SetParent(transform, false);
                        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                        // a hair bigger than its cell: the next cell's picture overlaps it, so no seam shows between them
                        go.transform.localScale = new Vector3(1.07f, 1.07f, 1f);
                        var r = go.AddComponent<SpriteRenderer>();
                        if (sr != null) r.sharedMaterial = sr.sharedMaterial;
                        r.sortingOrder = top ? 31 : 30;
                        cells.Add(new Cell { x = x, y = y, top = top, r = r });
                        // a light along the surface, one to every three cells
                        if (top && x - litFrom >= 3)
                        {
                            litFrom = x;
                            var l = LevelLighting.MakeLight(transform, "LavaGlow", Light2D.LightType.Point, glowColor, 0.9f, 0.5f, 3.6f);
                            l.transform.position = new Vector3(x + 1.5f, y + 1f, 0f);
                            lights.Add(l);
                        }
                    }
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (dirty) Rebuild();
            int f = Mathf.FloorToInt(Time.time / Mathf.Max(0.05f, frameTime));
            foreach (var c in cells)
            {
                var frames = c.top ? topFrames : bodyFrames;
                if (frames == null || frames.Length == 0) continue;
                // the pictures come in four columns of 'frameCount' frames: the pattern runs on over four cells before
                // it repeats; all cells in step, so it joins across them
                int n = Mathf.Max(1, frames.Length / Columns);
                int col = frames.Length >= Columns * n ? ((c.x % Columns) + Columns) % Columns : 0;
                c.r.sprite = frames[col * n + f % n];
            }
            for (int i = 0; i < lights.Count; i++)
                if (lights[i] != null) lights[i].intensity = 0.8f + 0.25f * Mathf.Sin(Time.time * 2.1f + i * 1.7f);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}
