using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut: the belly of a great sleeping worm. Room templates lay its breathing walls ('b': a column of them is one
    /// wall of muscle between bedrock roof and floor - BreathWall), the gates of the area (template tag gate_breath):
    /// the wall opens and shuts on its breath, and the way on is through it while it is open. Villi carpets lie on plain
    /// floors (AreaConfig.villiChance). The walls are in the grid (TileType.PowerDoor while shut), so the route check
    /// sees them as the player does: it plans with them open (they open by themselves) and proves the way shut without
    /// them (the breath gate), as for Gearworks' iron doors. It leaves the villi out (they are dodged).
    /// </summary>
    public static class Gut
    {
        /// <summary>AreaConfig.requiredGear of an area whose gates are breathing walls (template tag gate_breath): no
        /// gear - wait for the breath out and go.</summary>
        public const string BreathGate = "breath";
        public const string WallId = "breathwall";
        /// <summary>The player wears the Wormskin Cloak: worms leave them alone (StatModifiers.wormWard).</summary>
        public static bool WormWarded => RunSession.Current != null && RunSession.Current.stats.wormWard > 0f;
        /// <summary>The player wears the Host Charm: blood cells ignore them (StatModifiers.cellWard).</summary>
        public static bool CellWarded => RunSession.Current != null && RunSession.Current.stats.cellWard > 0f;
        public const string VilliId = "villi";
        // its creatures: the tapeworm (in a snake's place), the egg fly (a spider's) with its egg and maggot, the white
        // blood cell (a bat's)
        public const string TapewormId = "tapeworm", FlyId = "eggfly", EggId = "flyegg", MaggotId = "maggot", CellId = "bloodcell";
        // ... and the macrophage (on the floors, with the tapeworm) and the spurting vein (on the walls, by Fill)
        public const string MacrophageId = "macrophage", VeinId = "spurtvein";

        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale, List<Vector2Int> wallCells)
        {
            // (no draws from rng in other areas: their levels stay what they were)
            if (wallCells.Count == 0 && area.villiChance <= 0f && area.veinChance <= 0f) return;
            var g = d.grid;

            // ---- breathing walls: each column of wall cells is one wall, its spawn at the bottom cell; walls side by
            // side breathe a little apart (param: height; dir: which beat of the breath it starts on)
            var set = new HashSet<Vector2Int>(wallCells);
            var walls = new List<Vector2Int>();
            foreach (var c in wallCells)
            {
                if (set.Contains(new Vector2Int(c.x, c.y - 1))) continue;          // not the bottom of its column
                int h = 1;
                while (set.Contains(new Vector2Int(c.x, c.y + h))) h++;
                walls.Add(c);
                d.spawns.Add(new SpawnPoint(WallId, c, (walls.Count - 1) % 2, h));
            }

            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            bool NearADoor(int x, int y, int r) =>
                (Mathf.Abs(x - d.entrance.x) <= r && Mathf.Abs(y - d.entrance.y) <= 2) || (Mathf.Abs(x - d.exit.x) <= r && Mathf.Abs(y - d.exit.y) <= 2);
            bool NearAWall(int x, int y)
            {
                foreach (var w in walls) if (Mathf.Abs(w.x - x) <= 3 && y >= w.y - 1 && y <= w.y + 3) return true;
                return false;
            }
            bool PlainFloor(int x, int y) =>
                g.IsEmpty(x, y) && g.IsEmpty(x, y + 1) && g.IsSolid(x, y - 1) && g.Get(x, y - 1) != TileType.PowerDoor &&
                g.Get(x, y - 1) != TileType.CartDeck && !g.IsSpike(x, y) && !inShop(x, y) && !taken.Contains(new Vector2Int(x, y));

            // ---- villi carpets: three to five cells of a plain floor, one plain cell kept free at each end, apart
            var carpets = new List<Vector2Int>();
            if (area.villiChance > 0f)
            for (int y = 2; y < g.Height - 3; y++)
                for (int x = 2; x < g.Width - 2; x++)
                {
                    if (!PlainFloor(x, y)) continue;
                    int end = x;
                    while (end + 1 < g.Width - 2 && PlainFloor(end + 1, y)) end++;
                    int len = end - x + 1;
                    int w = 3 + rng.Range(0, 3);
                    if (len >= w + 2 && rng.Chance(area.villiChance * Mathf.Min(scale, 1.6f)))
                    {
                        int left = x + 1 + rng.Range(0, len - w - 1);
                        var here = new Vector2Int(left, y);
                        if (!NearADoor(left + w / 2, y, w / 2 + 3) && !NearAWall(left, y) && !NearAWall(left + w - 1, y) && Apart(carpets, here, 8))
                        {
                            carpets.Add(here);
                            for (int k = 0; k < w; k++) taken.Add(new Vector2Int(left + k, y));
                            d.spawns.Add(new SpawnPoint(VilliId, here, 0, w));
                        }
                    }
                    x = end;
                }

            if (area.veinChance > 0f) PlaceVeins(d, area, rng, inShop, scale, taken, walls);
        }

        /// <summary>Spurting veins: on a wall two cells high or more beside a plain floor, facing out along four cells or more of
        /// open floor (its jet runs along it), away from the doors, the shop and the breathing walls, apart.</summary>
        static void PlaceVeins(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale, HashSet<Vector2Int> taken, List<Vector2Int> walls)
        {
            var g = d.grid;
            var veins = new List<Vector2Int>();
            bool Rock(int x, int y) => g.IsSolid(x, y) && g.Get(x, y) != TileType.PowerDoor && g.Get(x, y) != TileType.CartDeck;
            bool NearADoor(int x, int y) =>
                (Mathf.Abs(x - d.entrance.x) <= 4 && Mathf.Abs(y - d.entrance.y) <= 2) || (Mathf.Abs(x - d.exit.x) <= 4 && Mathf.Abs(y - d.exit.y) <= 2);
            for (int y = 2; y < g.Height - 3; y++)
                for (int x = 2; x < g.Width - 2; x++)
                {
                    if (!g.IsEmpty(x, y) || !g.IsEmpty(x, y + 1) || !g.IsSolid(x, y - 1) || g.IsSpike(x, y) || inShop(x, y)) continue;
                    foreach (int dir in new[] { 1, -1 })
                    {
                        int wx = x - dir;                                            // the wall behind it
                        if (!Rock(wx, y) || !Rock(wx, y + 1)) continue;
                        int run = 0;
                        while (run < 6 && g.IsEmpty(x + dir * run, y) && g.IsSolid(x + dir * run, y - 1) && !g.IsSpike(x + dir * run, y)) run++;
                        if (run < 4) continue;
                        var here = new Vector2Int(x, y);
                        if (taken.Contains(here) || NearADoor(x, y) || !Apart(veins, here, 12)) continue;
                        bool byWall = false;
                        foreach (var w in walls) if (Mathf.Abs(w.x - x) <= 3 && Mathf.Abs(w.y - y) <= 3) byWall = true;
                        if (byWall || !rng.Chance(area.veinChance * Mathf.Min(scale, 1.6f))) continue;
                        veins.Add(here); taken.Add(here);
                        d.spawns.Add(new SpawnPoint(VeinId, here, dir, 0));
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
