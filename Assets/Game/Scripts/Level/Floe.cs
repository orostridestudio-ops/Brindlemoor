using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Frostdeep Hollows: what the cold has made of a level. Thin ice lies where a room template asks for it ('i': the
    /// ice gate, a pit of spikes under a sheet of ice that holds only while you keep running); each sheet is kept by a
    /// ThinIce. Gust vents blow out of the walls along plain floor, snowdrifts lie on the floor (a fox hidden in some),
    /// and blocks of ice stand about to be struck sliding. The blocks go into the grid at once (TileType.IceBlock), so
    /// the route check climbs over them; it leaves the vents, drifts and foxes out (they are dodged).
    /// </summary>
    public static class Floe
    {
        /// <summary>AreaConfig.requiredGear of an area whose gates are thin ice over spikes (template tag gate_ice): no gear - run.</summary>
        public const string IceGate = "ice";

        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale)
        {
            var g = d.grid;
            bool anyIce = g.HasThinIce;
            // (no draws from rng in other areas: their levels stay what they were)
            if (!anyIce && area.gustVentChance <= 0f && area.snowdriftChance <= 0f && area.iceBlockChance <= 0f) return;
            bool NearADoor(int x, int y, int r) =>
                (Mathf.Abs(x - d.entrance.x) <= r && Mathf.Abs(y - d.entrance.y) <= 2) || (Mathf.Abs(x - d.exit.x) <= r && Mathf.Abs(y - d.exit.y) <= 2);
            bool OnIce(int x, int y) => g.Get(x, y - 1) == TileType.ThinIce;

            // ---- thin ice: a keeper for each sheet; nothing is put to stand on it (it would break it before you came)
            if (anyIce)
            {
                d.spawns.RemoveAll(sp => OnIce(sp.cell.x, sp.cell.y));
                for (int y = 0; y < g.Height; y++)
                    for (int x = 0; x < g.Width; x++)
                        if (g.Get(x, y) == TileType.ThinIce) d.spawns.Add(new SpawnPoint("thinice", new Vector2Int(x, y)));
            }

            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            bool PlainFloor(int x, int y) =>
                g.IsEmpty(x, y) && g.IsEmpty(x, y + 1) && g.IsSolid(x, y - 1) && !OnIce(x, y) && g.Get(x, y - 1) != TileType.IceBlock &&
                !g.IsSpike(x, y) && !inShop(x, y) && !taken.Contains(new Vector2Int(x, y));

            // ---- gust vents: a cell of wall with plain floor running out in front of it, four cells or more
            if (area.gustVentChance > 0f)
            {
                var vents = new List<Vector2Int>();
                for (int y = 2; y < g.Height - 2; y++)
                    for (int x = 1; x < g.Width - 1; x++)
                        for (int dir = -1; dir <= 1; dir += 2)
                        {
                            if (g.Get(x, y) != TileType.Dirt || !g.IsSolid(x, y + 1) && !g.IsSolid(x, y - 1)) continue;
                            int run = 0;
                            while (run < 8 && g.IsEmpty(x + dir * (run + 1), y) && g.IsSolid(x + dir * (run + 1), y - 1)) run++;
                            if (run < 4 || inShop(x + dir, y) || NearADoor(x + dir * 2, y, 3)) continue;
                            var here = new Vector2Int(x, y);
                            if (!Apart(vents, here, 8) || !rng.Chance(area.gustVentChance * Mathf.Min(scale, 1.6f))) continue;
                            vents.Add(here); taken.Add(here);
                            d.spawns.Add(new SpawnPoint("gustvent", here, dir, rng.Range(0, 7)));
                        }
            }

            // ---- ice blocks: on plain floor with room around them (never closing a way: the route check proves it)
            if (area.iceBlockChance > 0f)
            {
                var blocks = new List<Vector2Int>();
                for (int y = 2; y < g.Height - 3; y++)
                    for (int x = 2; x < g.Width - 2; x++)
                    {
                        if (!PlainFloor(x, y) || !g.IsEmpty(x, y + 2) || !g.IsEmpty(x - 1, y) || !g.IsEmpty(x + 1, y) || !g.IsEmpty(x - 1, y + 1) || !g.IsEmpty(x + 1, y + 1)) continue;
                        var here = new Vector2Int(x, y);
                        if (NearADoor(x, y, 3) || !Apart(blocks, here, 7) || !rng.Chance(area.iceBlockChance * Mathf.Min(scale, 1.6f))) continue;
                        blocks.Add(here); taken.Add(here);
                        g.SetRaw(x, y, TileType.IceBlock);
                        d.spawns.Add(new SpawnPoint("iceblock", here));
                    }
            }

            // ---- snowdrifts on plain floor, a fox lying hidden in some
            if (area.snowdriftChance > 0f)
            {
                var drifts = new List<Vector2Int>();
                for (int y = 2; y < g.Height - 3; y++)
                    for (int x = 2; x < g.Width - 2; x++)
                    {
                        // (it is wider than its cell: the floor goes on under it to each side, it never hangs over an edge)
                        if (!PlainFloor(x, y) || !g.IsSolid(x - 1, y - 1) || !g.IsSolid(x + 1, y - 1) || !g.IsEmpty(x - 1, y) || !g.IsEmpty(x + 1, y) ||
                            g.IsSpike(x - 1, y) || g.IsSpike(x + 1, y) || g.Get(x - 1, y - 1) == TileType.ThinIce || g.Get(x + 1, y - 1) == TileType.ThinIce) continue;
                        var here = new Vector2Int(x, y);
                        if (NearADoor(x, y, 2) || !Apart(drifts, here, 6) || !rng.Chance(area.snowdriftChance * Mathf.Min(scale, 1.6f))) continue;
                        drifts.Add(here); taken.Add(here);
                        d.spawns.Add(new SpawnPoint("snowdrift", here));
                        g.SetSnow(x, y, true);          // (the route check feels its footing as the player does)
                        if (!NearADoor(x, y, 5) && rng.Chance(area.foxInDriftChance)) d.spawns.Add(new SpawnPoint("snowfox", here, rng.Chance(0.5f) ? 1 : -1, 1));
                    }
            }
        }

        static bool Apart(List<Vector2Int> list, Vector2Int c, int dist)
        {
            foreach (var o in list) if (Mathf.Abs(o.x - c.x) + Mathf.Abs(o.y - c.y) < dist) return false;
            return true;
        }

        /// <summary>The grid as it is without its thin ice (proving an ice gate cannot be crossed some other way).</summary>
        public static TileGrid WithoutThinIce(TileGrid g)
        {
            if (!g.HasThinIce) return g;
            var c = g.Clone();
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                    if (c.Get(x, y) == TileType.ThinIce) c.SetRaw(x, y, TileType.Empty);
            return c;
        }
    }
}
