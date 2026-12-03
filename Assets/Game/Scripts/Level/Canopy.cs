using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: what grows in a level of the canopy. Vines hang where a room template asks for one ('J': a
    /// vine gate swings over a thorn pit) and, here and there, from any ceiling with a long drop under it; brambles
    /// grow on plain floor and snapjaws open on it. The vines go into the grid at once (TileGrid.AddVine), so the
    /// route check swings on them; brambles and snapjaws are only in the way (a blade cuts a bramble, a snapjaw is
    /// jumped or let to bite shut), so the check leaves them out.
    /// </summary>
    public static class Canopy
    {
        /// <summary>AreaConfig.requiredGear of an area whose gates are vines (template tag gate_vine): no gear - the vine hangs there.</summary>
        public const string VineGate = "vine";

        /// <summary>A vine hangs no shorter and no longer than this (cells).</summary>
        public const int MinVine = 3, MaxVine = 7;

        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale, List<Vector2Int> templateRoots)
        {
            var g = d.grid;
            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            bool NearADoor(int x, int y, int r) =>
                (Mathf.Abs(x - d.entrance.x) <= r && Mathf.Abs(y - d.entrance.y) <= 2) || (Mathf.Abs(x - d.exit.x) <= r && Mathf.Abs(y - d.exit.y) <= 2);

            // how many empty cells lie straight under (x, y), this one counted (down to rock, spikes or the map's edge)
            int Drop(int x, int y)
            {
                int n = 0;
                while (y - n > 0 && g.IsEmpty(x, y - n) && !g.IsSpike(x, y - n)) n++;
                return n;
            }

            // ---- vines: the template's first (a vine gate's vine ends three cells over the thorns: hanging from it
            // the feet stay well clear of them), then the ones that grow by themselves
            var vines = new List<Vector2Int>();
            foreach (var c in templateRoots)
            {
                if (!g.IsSolid(c.x, c.y + 1)) continue;
                int len = Mathf.Clamp(Drop(c.x, c.y) - 2, MinVine, MaxVine);
                AddVine(d, c, len);
                vines.Add(c);
            }
            if (area.vineChance > 0f)
            {
                for (int y = 3; y < g.Height - 2; y++)
                    for (int x = 2; x < g.Width - 2; x++)
                    {
                        // under a ceiling of rock (not a wooden ledge), a long way down to the floor
                        if (!g.IsEmpty(x, y) || !g.IsSolid(x, y + 1) || g.IsPlatformTop(x, y + 1) || inShop(x, y)) continue;
                        int drop = Drop(x, y);
                        if (drop < 6 || NearADoor(x, y - drop + 1, 2)) continue;
                        bool near = false;
                        foreach (var v in vines) if (Mathf.Abs(v.x - x) < 4 && Mathf.Abs(v.y - y) < 8) { near = true; break; }
                        if (near || !rng.Chance(area.vineChance)) continue;
                        var c = new Vector2Int(x, y);
                        AddVine(d, c, Mathf.Clamp(drop - 3, MinVine, MaxVine));
                        vines.Add(c);
                    }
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

        /// <summary>A vine from the bottom of cell c down len cells: into the grid (the motor catches it) and as a spawn (drawn).</summary>
        public static void AddVine(LevelData d, Vector2Int c, int len)
        {
            if (d.grid.AddVine(c.x, c.y, len) < 0) return;
            d.spawns.Add(new SpawnPoint("vine", c, 0, len));
        }
    }
}
