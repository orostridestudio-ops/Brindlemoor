using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera: the lava of a level and what goes with it.
    ///  - Lava the room templates lay ('u'): touching cells make one pool, its surface just under the top of its
    ///    highest row. A lava gate (tag gate_lava) is a river too wide to jump with a rail ('_') over it: the pumice raft
    ///    rides that rail (Works lays it, AreaConfig.cartId "raft"), and the route check rides it as it rides a cart.
    ///  - Lava pits let into long plain floors (AreaConfig.lavaPitChance): narrow, a jump wide.
    ///  - Lava vents on plain floors (AreaConfig.lavaVentChance): a crack that wakes, glows and throws a column of lava.
    ///  - Fire salamanders in the pools three cells wide or more (AreaConfig.salamanderChance).
    /// Lava is a pool of the grid (TileGrid.Pool.lava): the motor feels it (PlayerMotor: hitLava), so the route check
    /// never walks into it. It stands on rock: what the templates lay over open cells gets bedrock under it.
    /// </summary>
    public static class Caldera
    {
        /// <summary>AreaConfig.requiredGear of an area whose gates are lava rivers crossed on a raft (template tag gate_lava).</summary>
        public const string LavaGate = "lava";

        /// <summary>The id of the entity that draws the lava (one per level that has lava).</summary>
        public const string ViewId = "lavaview";

        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale, List<Vector2Int> lavaMarks)
        {
            var g = d.grid;
            // (no draws from rng in other areas: their levels stay what they were)
            if (lavaMarks.Count == 0 && area.lavaPitChance <= 0f && area.lavaVentChance <= 0f) return;
            int W = g.Width, H = g.Height;
            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            bool NearADoor(int x, int y, int r) =>
                (Mathf.Abs(x - d.entrance.x) <= r && Mathf.Abs(y - d.entrance.y) <= 2) || (Mathf.Abs(x - d.exit.x) <= r && Mathf.Abs(y - d.exit.y) <= 2);

            // ---- the lava the templates laid: on rock (bedrock put under it where the room below is open)
            Pools(g, lavaMarks);

            // ---- lava pits in long plain floors: two to four cells wide, one deep, firm floor either side
            if (area.lavaPitChance > 0f)
            {
                bool Plain(int x, int y) =>
                    g.IsEmpty(x, y) && g.IsEmpty(x, y + 1) && g.IsEmpty(x, y + 2) && g.Get(x, y - 1) == TileType.Dirt && g.IsSolid(x, y - 2) &&
                    g.PoolAt(x, y) < 0 && !NearADoor(x, y, 3) && !inShop(x, y) && !taken.Contains(new Vector2Int(x, y));
                for (int y = 3; y < H - 3; y++)
                    for (int x = 2; x < W - 2; x++)
                    {
                        if (!Plain(x, y)) continue;
                        int end = x;
                        while (end + 1 < W - 2 && Plain(end + 1, y)) end++;
                        int len = end - x + 1;
                        if (len >= 8 && rng.Chance(area.lavaPitChance * Mathf.Min(scale, 1.6f)))
                        {
                            int w = rng.Range(2, Mathf.Min(5, len - 5));
                            int at = x + 2 + rng.Range(0, len - w - 3);
                            var cells = new List<Vector2Int>();
                            for (int k = 0; k < w; k++)
                            {
                                g.SetRaw(at + k, y - 1, TileType.Empty);
                                cells.Add(new Vector2Int(at + k, y - 1));
                                if (!g.IsSolid(at + k, y - 2)) g.SetRaw(at + k, y - 2, TileType.Bedrock);
                            }
                            g.AddPool(cells, y - 1 + 0.8f, y - 1 + 0.8f, 0f, 0f, true);
                            for (int k = -1; k <= w; k++) taken.Add(new Vector2Int(at + k, y));
                        }
                        x = end;
                    }
            }

            if (g.HasLava)
            {
                d.spawns.Add(new SpawnPoint(ViewId, d.entrance));
                // nothing that walks or rests is set in lava (it would burn at once), nor treasure
                d.spawns.RemoveAll(sp => sp.id != ViewId && sp.id != "raft" && g.IsLava(sp.cell.x, sp.cell.y));
            }

            // ---- lava vents: a crack in a plain floor, with room over it for the column
            if (area.lavaVentChance > 0f)
            {
                var vents = new List<Vector2Int>();
                for (int y = 2; y < H - 4; y++)
                    for (int x = 2; x < W - 2; x++)
                    {
                        if (!g.IsEmpty(x, y) || !g.IsEmpty(x, y + 1) || !g.IsEmpty(x, y + 2) || g.Get(x, y - 1) != TileType.Dirt || !g.IsSolid(x - 1, y - 1) || !g.IsSolid(x + 1, y - 1)) continue;
                        if (g.IsSpike(x, y) || g.PoolAt(x, y) >= 0 || inShop(x, y) || NearADoor(x, y, 4)) continue;
                        var here = new Vector2Int(x, y);
                        if (taken.Contains(here) || !Apart(vents, here, 7) || !rng.Chance(area.lavaVentChance * Mathf.Min(scale, 1.6f))) continue;
                        vents.Add(here); taken.Add(here);
                        d.spawns.Add(new SpawnPoint("lavavent", here, 0, rng.Range(0, 7)));
                    }
            }

            // ---- fire salamanders: in a pool three cells wide or more, away from the doors
            if (area.salamanderChance > 0f)
                for (int i = 0; i < g.PoolCount; i++)
                {
                    var p = g.GetPool(i);
                    if (!p.lava || p.xMax - p.xMin + 1 < 3) continue;
                    int top = Mathf.FloorToInt(p.level - 0.01f);
                    int x = p.xMin + 1 + rng.Range(0, p.xMax - p.xMin - 1);
                    if (!g.IsLava(x, top) || NearADoor(x, top, 4) || !rng.Chance(area.salamanderChance * Mathf.Min(scale, 1.6f))) continue;
                    d.spawns.Add(new SpawnPoint("salamander", new Vector2Int(x, top), rng.Chance(0.5f) ? -1 : 1));
                }
        }

        /// <summary>Lava where the marks are: touching cells make one pool, its surface just under the top of its highest
        /// row; bedrock goes under it where it would stand over open air.</summary>
        static void Pools(TileGrid g, List<Vector2Int> lavaMarks)
        {
            if (lavaMarks.Count == 0) return;
            // (what the earlier passes put in these cells - spikes on the floor under them - goes: they are lava)
            foreach (var c in lavaMarks) if (g.Get(c.x, c.y) != TileType.Empty) g.SetRaw(c.x, c.y, TileType.Empty);
            var set = new HashSet<Vector2Int>(lavaMarks);
            foreach (var c in lavaMarks)
                if (!set.Contains(new Vector2Int(c.x, c.y - 1)) && c.y - 1 > 0 && !g.IsSolid(c.x, c.y - 1)) g.SetRaw(c.x, c.y - 1, TileType.Bedrock);
            var seen = new HashSet<Vector2Int>();
            foreach (var start in lavaMarks)
            {
                if (!seen.Add(start)) continue;
                var group = new List<Vector2Int>();
                var q = new Queue<Vector2Int>();
                q.Enqueue(start);
                int top = start.y;
                while (q.Count > 0)
                {
                    var c = q.Dequeue();
                    group.Add(c);
                    top = Mathf.Max(top, c.y);
                    foreach (var n in new[] { c + Vector2Int.left, c + Vector2Int.right, c + Vector2Int.up, c + Vector2Int.down })
                        if (set.Contains(n) && seen.Add(n)) q.Enqueue(n);
                }
                g.AddPool(group, top + 0.8f, top + 0.8f, 0f, 0f, true);
            }
        }

        /// <summary>A handcrafted hall's lava ('!' in its map: the Cinder Tortoise's side pools): the pools and what draws them.</summary>
        public static void LayLava(LevelData d, List<Vector2Int> marks)
        {
            Pools(d.grid, marks);
            if (d.grid.HasLava) d.spawns.Add(new SpawnPoint(ViewId, d.entrance));
        }

        static bool Apart(List<Vector2Int> list, Vector2Int c, int dist)
        {
            foreach (var o in list) if (Mathf.Abs(o.x - c.x) + Mathf.Abs(o.y - c.y) < dist) return false;
            return true;
        }
    }
}
