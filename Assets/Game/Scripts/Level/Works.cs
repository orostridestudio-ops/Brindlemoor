using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Gearworks: the machines of a level, which the player works rather than only dodges. Room templates lay them:
    /// 'd' a cell of an iron door (a column of them is one door: TileType.PowerDoor, PowerDoor), '_' a cell of a rail over
    /// a pit (a run of them is one rail with its cart: TileGrid.AddRail, RailCart), 'k' a switch on the floor
    /// (PowerSwitch), wired here to the nearest machine in its room - a door, else a run of belt, else a coil (a belt wired to a switch is
    /// a fast one and runs out towards its switch: the way into a side vault, until the switch turns it round).
    /// Arc coils stand on plain floors (AreaConfig.arcCoilChance), some with a switch beside them.
    /// The doors and carts are in the grid, so the route check sees them as the player does: it plans with the doors
    /// open (their switch is always on the near side) and proves the way shut without them (the power gate); it rides
    /// the carts (LevelValidator: K.Ride). It leaves the coils, belts and Tinkers out (they are dodged).
    /// </summary>
    public static class Works
    {
        /// <summary>AreaConfig.requiredGear of an area whose gates are iron doors a switch opens (template tag gate_power):
        /// no gear - strike the switch and run.</summary>
        public const string PowerGate = "power";

        /// <summary>Gates whose cells are shut doors (TileType.PowerDoor) that open by themselves or at a switch: the
        /// iron doors (Gearworks), the breathing walls (Wyrmgut). The route check plans with them open.</summary>
        public static bool DoorGate(string gear) => gear == PowerGate || gear == Gut.BreathGate;

        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale,
                                List<Vector2Int> doorCells, List<Vector2Int> railCells, List<Vector2Int> switchMarks)
        {
            var g = d.grid;
            // (no draws from rng in other areas: their levels stay what they were)
            if (doorCells.Count == 0 && railCells.Count == 0 && switchMarks.Count == 0 && area.arcCoilChance <= 0f) return;

            // ---- doors: each column of door cells is one door, its spawn at the bottom cell
            var doors = new List<Vector2Int>();
            var doorSet = new HashSet<Vector2Int>(doorCells);
            foreach (var c in doorCells)
            {
                if (doorSet.Contains(new Vector2Int(c.x, c.y - 1))) continue;          // not the bottom of its column
                int h = 1;
                while (doorSet.Contains(new Vector2Int(c.x, c.y + h))) h++;
                doors.Add(c);
                d.spawns.Add(new SpawnPoint("powerdoor", c, 0, h));
            }

            // ---- rails: each run of rail cells in a row is one rail, its cart waiting at the end nearer the way in
            var railSet = new HashSet<Vector2Int>(railCells);
            foreach (var c in railCells)
            {
                if (railSet.Contains(new Vector2Int(c.x - 1, c.y))) continue;          // not the left end of its run
                int x1 = c.x;
                while (railSet.Contains(new Vector2Int(x1 + 1, c.y))) x1++;
                int i = g.AddRail(c.y, c.x, x1);
                if (i < 0) continue;
                bool left = Mathf.Abs(d.entrance.x - c.x) <= Mathf.Abs(d.entrance.x - x1);
                int cx = left ? c.x : x1 + 1 - TileGrid.CartWidth;
                for (int k = 0; k < TileGrid.CartWidth; k++) g.SetRaw(cx + k, c.y, TileType.CartDeck);
                d.spawns.Add(new SpawnPoint(string.IsNullOrEmpty(area.cartId) ? "railcart" : area.cartId, new Vector2Int(cx, c.y), 0, i));
            }

            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            bool NearADoor(int x, int y, int r) =>
                (Mathf.Abs(x - d.entrance.x) <= r && Mathf.Abs(y - d.entrance.y) <= 2) || (Mathf.Abs(x - d.exit.x) <= r && Mathf.Abs(y - d.exit.y) <= 2);
            bool PlainFloor(int x, int y) =>
                g.IsEmpty(x, y) && g.IsEmpty(x, y + 1) && g.IsSolid(x, y - 1) && g.Get(x, y - 1) != TileType.CartDeck &&
                !g.IsSpike(x, y) && !inShop(x, y) && !taken.Contains(new Vector2Int(x, y));

            // ---- arc coils: two posts on a plain floor, 4-6 cells apart, plain floor past each post too
            var coils = new List<Vector2Int>();
            if (area.arcCoilChance > 0f)
            {
                for (int y = 2; y < g.Height - 3; y++)
                    for (int x = 2; x < g.Width - 2; x++)
                    {
                        if (!PlainFloor(x, y)) continue;
                        int end = x;
                        while (end + 1 < g.Width - 2 && PlainFloor(end + 1, y)) end++;
                        int len = end - x + 1;
                        int span = 4 + rng.Range(0, 3);
                        if (len >= span + 3 && rng.Chance(area.arcCoilChance * Mathf.Min(scale, 1.6f)))
                        {
                            int left = x + 1 + rng.Range(0, len - span - 2);
                            var here = new Vector2Int(left, y);
                            if (!NearADoor(left + span / 2, y, span / 2 + 3) && Apart(coils, here, 12))
                            {
                                coils.Add(here);
                                for (int k = 0; k <= span; k++) taken.Add(new Vector2Int(left + k, y));
                                d.spawns.Add(new SpawnPoint("arccoil", here, 0, span));
                                // some have a switch: on the floor two cells out past one post
                                if (rng.Chance(area.coilSwitchChance))
                                {
                                    foreach (int side in rng.Chance(0.5f) ? new[] { -1, 1 } : new[] { 1, -1 })
                                    {
                                        int sx = side < 0 ? left - 2 : left + span + 2;
                                        if (!PlainFloor(sx, y)) continue;
                                        taken.Add(new Vector2Int(sx, y));
                                        d.spawns.Add(new SpawnPoint("powerswitch", new Vector2Int(sx, y), 0, 0, $"{left},{y}"));
                                        break;
                                    }
                                }
                            }
                        }
                        x = end;
                    }
            }

            // ---- the switches the templates laid: wired to the nearest door, coil or belt (in reach of the same room)
            for (int si = 0; si < switchMarks.Count; si++)
            {
                var s = switchMarks[si];
                var room = RoomOf(d, s);
                Vector2Int best = default; float bd = float.MaxValue; int kind = -1;
                void Try(Vector2Int c, int k)
                {
                    if (room.HasValue ? !room.Value.Contains(c) : (Mathf.Abs(c.x - s.x) > 10 || Mathf.Abs(c.y - s.y) > 4)) return;     // (in its own room)
                    float dd = Mathf.Abs(c.x - s.x) + Mathf.Abs(c.y - s.y) * 2f;
                    if (kind < 0 || k < kind || (k == kind && dd < bd)) { bd = dd; best = c; kind = k; }      // (a door first, then a belt, then a coil)
                }
                foreach (var c in doors) Try(c, 0);
                for (int k = 0; k < d.spawns.Count; k++) if (IsBelt(d.spawns[k].id)) Try(d.spawns[k].cell, 1);
                foreach (var c in coils) Try(c, 2);
                if (kind < 0) continue;
                d.spawns.Add(new SpawnPoint("powerswitch", s, 0, 0, $"{best.x},{best.y}"));
                if (kind == 1) LayVaultBelt(d, best, s.x < best.x ? -1 : 1);
            }
        }

        static RectInt? RoomOf(LevelData d, Vector2Int c)
        {
            if (d.roomRects == null) return null;
            foreach (var r in d.roomRects) if (r.Contains(c)) return r;
            return null;
        }

        static bool IsBelt(string id) => id == "conveyor" || id == "conveyor_r";

        /// <summary>The run of belt through 'cell' becomes a fast one running out towards its switch ('towards').</summary>
        static void LayVaultBelt(LevelData d, Vector2Int cell, int towards)
        {
            var cells = new HashSet<int>();
            for (int k = 0; k < d.spawns.Count; k++)
                if (IsBelt(d.spawns[k].id) && d.spawns[k].cell.y == cell.y) cells.Add(d.spawns[k].cell.x);
            int x0 = cell.x, x1 = cell.x;
            while (cells.Contains(x0 - 1)) x0--;
            while (cells.Contains(x1 + 1)) x1++;
            for (int k = 0; k < d.spawns.Count; k++)
            {
                var sp = d.spawns[k];
                if (!IsBelt(sp.id) || sp.cell.y != cell.y || sp.cell.x < x0 || sp.cell.x > x1) continue;
                d.spawns[k] = new SpawnPoint("conveyor", sp.cell, towards, 1);
            }
        }

        static bool Apart(List<Vector2Int> list, Vector2Int c, int dist)
        {
            foreach (var o in list) if (Mathf.Abs(o.x - c.x) + Mathf.Abs(o.y - c.y) < dist) return false;
            return true;
        }

        // ------------------------------------------------------------------ the grid the route check plans on

        /// <summary>The grid with its doors open: iron doors (their switches are on the near side: strike and go) and
        /// breathing walls (they open by themselves).</summary>
        public static void OpenDoors(TileGrid g)
        {
            for (int y = 0; y < g.Height; y++)
                for (int x = 0; x < g.Width; x++)
                    if (g.Get(x, y) == TileType.PowerDoor) g.SetRaw(x, y, TileType.Empty);
        }

        /// <summary>The grid without its carts: open rail over the pit (the route check rides a cart, K.Ride, rather than
        /// standing on one where it happens to have been laid).</summary>
        public static void TakeCarts(TileGrid g)
        {
            for (int i = 0; i < g.RailCount; i++)
            {
                var r = g.GetRail(i);
                for (int x = r.x0; x <= r.x1; x++) if (g.Get(x, r.row) == TileType.CartDeck) g.SetRaw(x, r.row, TileType.Empty);
            }
        }

        [System.ThreadStatic] static TileGrid deckBase;
        [System.ThreadStatic] static Dictionary<int, TileGrid> deckGrids;

        /// <summary>The route check's grid (no carts) with the cart of rail 'rail' standing at one end (-1 left, +1 right).
        /// Kept for the grid it was made from.</summary>
        public static TileGrid WithCartAt(TileGrid noCarts, int rail, int end)
        {
            if (deckBase != noCarts || deckGrids == null) { deckBase = noCarts; deckGrids = new Dictionary<int, TileGrid>(); }
            int key = rail * 2 + (end > 0 ? 1 : 0);
            if (deckGrids.TryGetValue(key, out var gg)) return gg;
            gg = noCarts.Clone();
            var r = noCarts.GetRail(rail);
            int x0 = end < 0 ? r.x0 : r.x1 + 1 - TileGrid.CartWidth;
            for (int k = 0; k < TileGrid.CartWidth; k++) gg.SetRaw(x0 + k, r.row, TileType.CartDeck);
            deckGrids[key] = gg;
            return gg;
        }
    }
}
