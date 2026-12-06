using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Gearworks: a flat iron cart on a rail across a pit (and, the same thing, the Caldera's pumice raft on a lava river: AreaConfig.cartId) (TileGrid.RailDef). Its deck is part of the grid
    /// (TileType.CartDeck, TileGrid.CartWidth cells, plus the next cell while it is between two): stand on it, walk on it.
    /// Step on and after 'boardDelay' it rolls to the far end of its rail at 'speed', carrying whoever stands on it; there it stops. Left empty, after 'waitTime' it rolls back to the end
    /// nearer the player, so it is always waiting where the player comes to it. The route check rides it just so
    /// (LevelValidator: K.Ride, the same numbers). Nothing breaks it.
    /// Spawn point: any cell of its rail (the generator gives the end it starts at); param = rail index in the grid.
    /// </summary>
    public class RailCart : Entity, ITileBound
    {
        [Tooltip("Cells a second.")] public float speed = 2.5f;
        [Tooltip("Seconds after someone steps on before it rolls.")] public float boardDelay = 0.3f;
        [Tooltip("Seconds it waits at an end, empty, before it rolls back towards the player.")] public float waitTime = 1.5f;
        public Sprite railSprite;
        [Tooltip("Sounds: rolling (now and then), stopping at an end, setting off.")] public string rollSfx = "gear_grind", stopSfx = "metal_clank", startSfx = "switch";
        [Tooltip("How far it bobs up and down as it goes (the Caldera's pumice raft riding the lava); 0 = not at all (the iron cart).")] public float bob = 0f;

        /// <summary>The route check's numbers (LevelValidator: K.Ride).</summary>
        public const float Speed = 2.5f, BoardDelay = 0.3f;

        int rail = -1;
        TileGrid.RailDef def;
        float x;                 // left edge of the deck
        int moving;              // -1 / +1 rolling that way, 0 still
        float board, wait;
        bool riderSince;         // someone has stood on it since it last stopped
        readonly List<int> deckCells = new List<int>();
        static readonly List<Entity> near = new List<Entity>();

        public bool Moving => moving != 0;
        public float Left => x;
        public int Rail => rail;
        /// <summary>At which end it stands still (-1 left, +1 right, 0 between).</summary>
        public int AtEnd => moving != 0 ? 0 : Mathf.Approximately(x, def.x0) ? -1 : Mathf.Approximately(x, LeftMost) ? 1 : 0;
        float LeftMost => def.x1 + 1 - TileGrid.CartWidth;

        public override void Configure(SpawnPoint sp)
        {
            rail = sp.param;
            x = sp.cell.x;
            pos = new Vector2(x + TileGrid.CartWidth * 0.5f, sp.cell.y);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            var g = World.Grid;
            if (rail < 0 || rail >= g.RailCount) { Despawn(); return; }
            def = g.GetRail(rail);
            x = Mathf.Clamp(Mathf.Round(x), def.x0, LeftMost);
            pos = new Vector2(x + TileGrid.CartWidth * 0.5f, def.row);
            // the rail itself, cell by cell
            if (railSprite != null && sr != null)
                for (int cx = def.x0; cx <= def.x1; cx++)
                {
                    var go = new GameObject("rail");
                    go.transform.position = new Vector3(cx + 0.5f, def.row, 0f);
                    var r = go.AddComponent<SpriteRenderer>();
                    r.sprite = railSprite; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1;
                    go.transform.SetParent(transform, true);         // (goes with the cart; held still in LateUpdate)
                    rails.Add(go.transform);
                }
            LayDeck();
        }

        /// <summary>Writes the deck into the grid: the cells it covers now (the cells it has left are open again).</summary>
        void LayDeck()
        {
            var g = World.Grid;
            int a = Mathf.FloorToInt(x + 0.001f), b = Mathf.CeilToInt(x + TileGrid.CartWidth - 0.001f) - 1;
            for (int i = deckCells.Count - 1; i >= 0; i--)
            {
                int cx = deckCells[i];
                if (cx >= a && cx <= b) continue;
                if (g.Get(cx, def.row) == TileType.CartDeck) g.Set(cx, def.row, TileType.Empty);
                deckCells.RemoveAt(i);
            }
            for (int cx = a; cx <= b; cx++)
            {
                if (deckCells.Contains(cx)) continue;
                LiftOut(cx);
                g.Set(cx, def.row, TileType.CartDeck);
                World.RegisterTileEntity(cx, def.row, this);
                deckCells.Add(cx);
            }
        }

        /// <summary>Whatever is in a cell the deck is about to fill is put on top of it.</summary>
        void LiftOut(int cx)
        {
            World.Query(new Rect(cx + 0.02f, def.row + 0.02f, 0.96f, 0.96f), near);
            foreach (var e in near)
            {
                if (e == this || e.Dead || e.pos.y >= def.row + 1f) continue;
                var at = new Vector2(e.pos.x, def.row + 1f);
                if (e is PlayerController p) p.Teleport(at); else e.pos = at;
            }
        }

        /// <summary>Whoever stands on the deck now.</summary>
        void Riders(List<Entity> into)
        {
            into.Clear();
            World.Query(new Rect(x - 0.4f, def.row + 0.9f, TileGrid.CartWidth + 0.8f, 0.4f), near);
            foreach (var e in near)
                if (e != this && !e.Dead && e.grounded && Mathf.Abs(e.pos.y - (def.row + 1f)) < 0.08f &&
                    e.pos.x >= x - 0.05f && e.pos.x <= x + TileGrid.CartWidth + 0.05f && (e is PlayerController || e.IsEnemy || e.IsItem))
                    into.Add(e);
        }

        readonly List<Entity> riders = new List<Entity>();
        readonly List<Transform> rails = new List<Transform>();

        protected override void LateUpdate()
        {
            base.LateUpdate();
            // the rail lies still while the cart rolls along it
            for (int i = 0; i < rails.Count; i++) if (rails[i] != null) rails[i].position = new Vector3(def.x0 + i + 0.5f, def.row, 0f);
            if (bob > 0f) transform.position += new Vector3(0f, Mathf.Sin(Time.time * 2.3f + def.x0) * bob, 0f);
        }

        public override void Tick(float dt)
        {
            var p = World.Player;
            Riders(riders);
            bool playerOn = p != null && riders.Contains(p);
            if (moving == 0)
            {
                int end = AtEnd;
                if (playerOn)
                {
                    wait = 0f;
                    if (!riderSince) { riderSince = true; board = boardDelay; }
                    else if (board > 0f)
                    {
                        board -= dt;
                        if (board <= 0f && end != 0) Roll(-end);
                    }
                    return;
                }
                riderSince = false;
                // empty: back to the end nearer the player
                if (p == null || p.IsDead || end == 0) return;
                int want = p.pos.x < def.x0 + def.Length * 0.5f ? -1 : 1;
                if (want == end) { wait = 0f; return; }
                wait += dt;
                if (wait >= waitTime) Roll(want);
                return;
            }
            float v = speed * dt;
            float target = moving > 0 ? LeftMost : def.x0;
            float nx = Mathf.MoveTowards(x, target, v);
            float dx = nx - x;
            x = nx;
            pos = new Vector2(x + TileGrid.CartWidth * 0.5f, def.row);
            LayDeck();
            foreach (var e in riders)
            {
                if (e is PlayerController pc) pc.Ride(dx);
                else e.pos.x += dx;
            }
            if (World.Frame % 12 == 0) Sfx.Play(rollSfx, pos, 0.25f, 1.6f);
            if (Mathf.Approximately(x, target))
            {
                x = target; moving = 0; wait = 0f; riderSince = playerOn; board = 0f;
                LayDeck();
                Sfx.Play(stopSfx, pos, 0.6f, 1.2f);
            }
        }

        void Roll(int dir)
        {
            moving = dir;
            Sfx.Play(startSfx, pos, 0.5f, 0.8f);
        }

        /// <summary>Nothing breaks it.</summary>
        public void OnTileDestroyed() { }
        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}
