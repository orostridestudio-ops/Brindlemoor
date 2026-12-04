using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: what grows in a level of the canopy. Vines are stretched level across gaps where a room
    /// template asks for one ('J': a vine gate's vine over a thorn pit) and, here and there, from the edge of one
    /// ledge to the next over a drop (tied to a stake on each, or to rock); brambles
    /// grow on plain floor and snapjaws open on it. The vines go into the grid at once (TileGrid.AddVine), so the
    /// route check swings on them; brambles and snapjaws are only in the way (a blade cuts a bramble, a snapjaw is
    /// jumped or let to bite shut), so the check leaves them out.
    /// </summary>
    public static class Canopy
    {
        /// <summary>AreaConfig.requiredGear of an area whose gates are vines (template tag gate_vine): no gear - the vine hangs there.</summary>
        public const string VineGate = "vine";

        /// <summary>A vine that grows by itself spans a gap this wide (cells of drop between its ledges).</summary>
        public const int MinGap = 3, MaxGap = 12;
        /// <summary>A vine runs this many rows over the ledges it is tied to (2 to 4: caught with a jump, hanging clear of the floor).</summary>
        public const int OverLedge = 3;

        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale, List<Vector2Int> templateMarks)
        {
            var g = d.grid;
            var ties = new Dictionary<RectInt, (Vector2Int, Vector2Int)>();
            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            bool NearADoor(int x, int y, int r) =>
                (Mathf.Abs(x - d.entrance.x) <= r && Mathf.Abs(y - d.entrance.y) <= 2) || (Mathf.Abs(x - d.exit.x) <= r && Mathf.Abs(y - d.exit.y) <= 2);

            // the ground under column x within the rows a vine on 'row' can be tied over (a ledge), or -1
            int Ledge(int x, int row)
            {
                if (!g.IsEmpty(x, row - 1)) return -2;              // (something in the way of the hanging body: no vine)
                for (int y = row - 2; y >= row - 4; y--)
                {
                    if (g.IsSpike(x, y)) return -1;                   // (thorns: the drop, whatever is under them)
                    if (g.IsSolid(x, y)) return y;
                }
                return -1;
            }

            // ---- vines: the template's first (marked on the vine's row, over the gap), then the ones that grow by themselves
            var vines = new List<RectInt>();
            foreach (var c in templateMarks)
                if (Span(c.x, c.y, out var v, out int gap) && gap > 0) Add(v);
            if (area.vineChance > 0f)
            {
                for (int y = 5; y < g.Height - 2; y++)
                    for (int x = 2; x < g.Width - 3; x++)
                    {
                        // from the edge of a ledge OverLedge rows down, out over a drop
                        if (Ledge(x, y) != y - OverLedge || Ledge(x + 1, y) != -1 || inShop(x, y) || NearADoor(x, y - OverLedge + 1, 2)) continue;
                        if (!Span(x + 1, y, out var v, out int gap) || gap < MinGap || gap > MaxGap) continue;
                        bool near = false;
                        foreach (var o in vines) if (o.xMin - 2 < v.xMax && v.xMin < o.xMax + 2 && Mathf.Abs(o.y - v.y) < 4) { near = true; break; }
                        if (near || !rng.Chance(area.vineChance)) continue;
                        Add(v);
                    }
            }

            // a vine along 'row' through (x, row): out both ways over the drop to the first ledge (tied to a stake on its
            // edge) or rock (tied to it) - no vine when either way runs into something else, a door or a shop, or
            // when it could not be caught (rock right over it, or neither end reached from what it is tied to)
            bool Span(int x, int row, out RectInt v, out int gap)
            {
                v = default; gap = 0;
                int x0 = -1, x1 = -1;
                Vector2Int tl = default, tr = default;
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    int end = -1; Vector2Int tie = default;
                    for (int cx = x, n = 0; n < MaxGap + 4; cx += dir, n++)
                    {
                        if (!g.InBounds(cx, row) || cx <= 0 || cx >= g.Width - 1 || inShop(cx, row)) return false;
                        if (g.IsSolid(cx, row)) { if (cx == x) return false; end = cx - dir; tie = new Vector2Int(cx, row); break; }
                        if (!g.IsEmpty(cx, row) || g.VineAt(cx, row) >= 0) return false;
                        int l = Ledge(cx, row);
                        if (l == -2) return false;
                        if (l >= 0 && cx != x) { end = cx; tie = new Vector2Int(cx, l); break; }
                        if (l == -1 && cx != x) gap++;
                    }
                    if (end < 0) return false;
                    if (dir < 0) { x0 = end; tl = tie; } else { x1 = end; tr = tie; }
                }
                if (Ledge(x, row) == -1) gap++;
                if (NearADoor(x0, row - 2, 1) || NearADoor(x1, row - 2, 1)) return false;
                // it can be caught: open air all along over it (nothing pressed on it from above), and one end the
                // player gets to - a stake on a ledge right under it (a jump up into it), or a rock with its top
                // open (stand on it, walk off onto the vine)
                for (int cx = x0; cx <= x1; cx++) if (!g.IsEmpty(cx, row + 1)) return false;
                bool Reached(Vector2Int tie) => tie.y < row || g.IsEmpty(tie.x, row + 1);
                if (!Reached(tl) && !Reached(tr)) return false;
                v = new RectInt(x0, row, x1 - x0 + 1, 1);
                ties[v] = (tl, tr);
                return true;
            }

            void Add(RectInt v)
            {
                var (tl, tr) = ties[v];
                if (g.AddVine(v.y, v.xMin, v.xMax - 1, tl, tr) < 0) return;
                d.spawns.Add(new SpawnPoint("vine", new Vector2Int(v.xMin, v.y), 0, v.width));
                vines.Add(v);
            }

            // ---- flying creatures in open air under the canopy (outdoors the generator places them itself)
            if (!area.outdoor && area.airEnemies != null && area.airEnemies.Length > 0 && area.airEnemiesPerLevel > 0f)
            {
                int want = Mathf.RoundToInt(area.airEnemiesPerLevel * scale);
                for (int k = 0, tries = 0; k < want && tries < 400; tries++)
                {
                    int x = rng.Range(2, g.Width - 2), y = rng.Range(2, g.Height - 3);
                    bool open = true;
                    for (int dy = -2; dy <= 1 && open; dy++) if (!g.IsEmpty(x, y + dy) || g.VineAt(x, y + dy) >= 0) open = false;
                    var here = new Vector2Int(x, y);
                    if (!open || inShop(x, y) || taken.Contains(here) || NearADoor(x, y, 8) || Mathf.Abs(y - d.entrance.y) <= 4 && Mathf.Abs(x - d.entrance.x) <= 8) continue;
                    d.spawns.Add(new SpawnPoint(WeightedId.Pick(area.airEnemies, rng), here));
                    taken.Add(here);
                    k++;
                }
            }

            // ---- brambles and snapjaws on plain floor, apart from each other and away from the doors
            if (area.brambleChance <= 0f && area.snapjawChance <= 0f) return;
            var brambles = new List<Vector2Int>();
            var jaws = new List<Vector2Int>();
            float more = Mathf.Min(scale, 1.6f);
            for (int y = 2; y < g.Height - 3; y++)
                for (int x = 2; x < g.Width - 2; x++)
                {
                    var here = new Vector2Int(x, y);
                    if (!g.IsEmpty(x, y) || !g.IsEmpty(x, y + 1) || !g.IsSolid(x, y - 1)) continue;
                    if (g.IsSpike(x - 1, y) || g.IsSpike(x + 1, y) || taken.Contains(here) || inShop(x, y) || NearADoor(x, y, 3)) continue;
                    if (g.VineAt(x, y) >= 0 || g.VineAt(x, y + 1) >= 0) continue;
                    // a snapjaw wants room over it to be jumped (three cells of air) and floor either side to land on
                    bool roomy = g.IsEmpty(x, y + 2) && g.IsSolid(x - 1, y - 1) && g.IsSolid(x + 1, y - 1) && g.IsEmpty(x - 1, y) && g.IsEmpty(x + 1, y);
                    if (roomy && rng.Chance(area.snapjawChance * more) && Apart(jaws, here, 7) && Apart(brambles, here, 3))
                    {
                        jaws.Add(here); taken.Add(here);
                        d.spawns.Add(new SpawnPoint("snapjaw", here));
                        continue;
                    }
                    if (rng.Chance(area.brambleChance * more) && Apart(brambles, here, 4) && Apart(jaws, here, 3))
                    {
                        brambles.Add(here); taken.Add(here);
                        d.spawns.Add(new SpawnPoint("bramble", here));
                    }
                }
        }

        static bool Apart(List<Vector2Int> list, Vector2Int c, int dist)
        {
            foreach (var o in list) if (Mathf.Abs(o.x - c.x) + Mathf.Abs(o.y - c.y) < dist) return false;
            return true;
        }
    }
}
