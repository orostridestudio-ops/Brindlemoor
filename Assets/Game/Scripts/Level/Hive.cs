using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive: what the bees have made of a level. Honey coats walls of wax - where a room template asks for it ('y':
    /// a honey gate, a wall too high to jump that only climbing gets over) and, here and there, along any tall wall
    /// beside a shaft. The honey goes into the grid at once (TileGrid.SetHoney), so the route check climbs it exactly
    /// as the player does; each coated cell is drawn by a HoneyCoat. Honey puddles lie on plain floor (they slow you)
    /// and dripcombs hang from the ceilings (they drop a glob on whoever walks under them); the route check leaves
    /// those out (a puddle is walked through, a drip is dodged).
    /// </summary>
    public static class Hive
    {
        /// <summary>AreaConfig.requiredGear of an area whose gates are honey walls (template tag gate_honey): no gear - the honey is there.</summary>
        public const string HoneyGate = "honey";

        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale, List<Vector2Int> templateHoney)
        {
            // (no draws from rng in other areas: their levels stay what they were)
            if (templateHoney.Count == 0 && area.honeyWallChance <= 0f && area.honeyPuddleChance <= 0f && area.dripcombChance <= 0f && area.hiveBeetleChance <= 0f) return;
            var g = d.grid;
            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            bool NearADoor(int x, int y, int r) =>
                (Mathf.Abs(x - d.entrance.x) <= r && Mathf.Abs(y - d.entrance.y) <= 2) || (Mathf.Abs(x - d.exit.x) <= r && Mathf.Abs(y - d.exit.y) <= 2);

            // ---- honey walls: the template's, then runs of wall beside a shaft (three cells or more, air beside every one)
            var coated = new List<Vector2Int>();
            foreach (var c in templateHoney) if (g.IsSolid(c.x, c.y)) { g.SetHoney(c.x, c.y, true); coated.Add(c); }
            if (area.honeyWallChance > 0f)
            {
                var runs = new List<Vector2Int>();
                for (int x = 1; x < g.Width - 1; x++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int run = 0;
                        for (int y = 1; y < g.Height - 1; y++)
                        {
                            bool wall = g.Get(x, y) == TileType.Dirt && g.IsEmpty(x + side, y) && !inShop(x + side, y);
                            if (wall) { run++; continue; }
                            if (run >= 3) TryRun(x, y - run, run);
                            run = 0;
                        }
                    }
                void TryRun(int x, int y0, int len)
                {
                    foreach (var r in runs) if (Mathf.Abs(r.x - x) < 4 && Mathf.Abs(r.y - y0) < 6) return;
                    if (!rng.Chance(area.honeyWallChance * Mathf.Min(scale, 1.6f))) return;
                    runs.Add(new Vector2Int(x, y0));
                    for (int y = y0; y < y0 + Mathf.Min(len, 8); y++) { g.SetHoney(x, y, true); coated.Add(new Vector2Int(x, y)); }
                }
            }
            foreach (var c in coated)
            {
                int mask = (g.IsSolid(c.x - 1, c.y) ? 0 : 1) | (g.IsSolid(c.x + 1, c.y) ? 0 : 2);
                d.spawns.Add(new SpawnPoint("honeycoat", c, 0, mask));
            }

            // ---- dripcombs under ceilings with a drop under them, apart, away from the doors
            var drips = new List<Vector2Int>();
            if (area.dripcombChance > 0f)
                for (int y = 3; y < g.Height - 2; y++)
                    for (int x = 2; x < g.Width - 2; x++)
                    {
                        if (!g.IsEmpty(x, y) || !g.IsSolid(x, y + 1) || g.IsPlatformTop(x, y + 1) || inShop(x, y) || g.VineAt(x, y) >= 0) continue;
                        int drop = 0;
                        while (y - drop > 0 && g.IsEmpty(x, y - drop) && !g.IsSpike(x, y - drop)) drop++;
                        var here = new Vector2Int(x, y);
                        if (drop < 3 || drop > 9 || taken.Contains(here) || NearADoor(x, y - drop + 1, 3)) continue;
                        if (!Apart(drips, here, 6) || !rng.Chance(area.dripcombChance * Mathf.Min(scale, 1.6f))) continue;
                        drips.Add(here); taken.Add(here);
                        d.spawns.Add(new SpawnPoint("dripcomb", here));
                    }

            // ---- more hive beetles dug into plain floor, apart, away from the doors (added to the enemy table's: the
            // other enemies keep their numbers)
            if (area.hiveBeetleChance > 0f)
            {
                var beetles = new List<Vector2Int>();
                foreach (var sp in d.spawns) if (sp.id == "hivebeetle") beetles.Add(sp.cell);
                for (int y = 2; y < g.Height - 3; y++)
                    for (int x = 2; x < g.Width - 2; x++)
                    {
                        var here = new Vector2Int(x, y);
                        if (!g.IsEmpty(x, y) || !g.IsEmpty(x, y + 1) || !g.IsSolid(x, y - 1) || g.IsSpike(x, y) || g.IsPlatformTop(x, y - 1)) continue;
                        if (taken.Contains(here) || inShop(x, y) || NearADoor(x, y, 3)) continue;
                        if (!Apart(beetles, here, 8) || !rng.Chance(area.hiveBeetleChance * Mathf.Min(scale, 1.6f))) continue;
                        beetles.Add(here); taken.Add(here);
                        d.spawns.Add(new SpawnPoint("hivebeetle", here));
                    }
            }

            // ---- honey puddles on plain floor
            if (area.honeyPuddleChance <= 0f) return;
            var puddles = new List<Vector2Int>();
            for (int y = 2; y < g.Height - 3; y++)
                for (int x = 2; x < g.Width - 2; x++)
                {
                    var here = new Vector2Int(x, y);
                    if (!g.IsEmpty(x, y) || !g.IsEmpty(x, y + 1) || !g.IsSolid(x, y - 1) || g.IsSpike(x, y)) continue;
                    if (taken.Contains(here) || inShop(x, y) || NearADoor(x, y, 2)) continue;
                    if (!Apart(puddles, here, 5) || !rng.Chance(area.honeyPuddleChance * Mathf.Min(scale, 1.6f))) continue;
                    puddles.Add(here); taken.Add(here);
                    d.spawns.Add(new SpawnPoint("honeypuddle", here));
                }
        }

        static bool Apart(List<Vector2Int> list, Vector2Int c, int dist)
        {
            foreach (var o in list) if (Mathf.Abs(o.x - c.x) + Mathf.Abs(o.y - c.y) < dist) return false;
            return true;
        }

        /// <summary>The Beekeeper's Veil: honey does not slow the wearer, and a glob of it does no harm.</summary>
        public static bool HoneyProof => RunSession.Current != null && RunSession.Current.stats.honeyGuard > 0f;
    }
}
