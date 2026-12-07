using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Mirrormere: every level is two worlds, the moonlit marsh above a lake and its reflection under it.
    /// The rooms are generated as one sideways level (the marsh); Fold then makes the grid hold it twice (MirrorInfo):
    ///   rows [0, bLake)       empty (what sinks under B's lake is there for one step before it comes up above)
    ///   rows [bLake, bTop)    band B, the reflection: a copy of the marsh (drawn upside down under the lake, MirrorView)
    ///   rows [bTop, aLake)    empty, never seen
    ///   rows [aLake, aTop)    band A, the marsh
    /// The marsh's bottom border is dropped: the lowest floor stands on the lake, and ways down are let into it
    /// (two cells wide; what sinks through one band's lake comes up out of the other's, PlayerMotor/Entity).
    /// The way differs between the two worlds only at the mirror gates (AreaConfig.gatesByLevel): a wall from floor to
    /// roof in one band, open in the other, with a way down on both sides of it - the first gate shuts the marsh, the
    /// next the reflection, and so on. The entrance is in the marsh, the exit in the reflection: every level is
    /// crossed under the lake at least once. The route check runs the player's own motor, so it crosses the lake as
    /// the player does.
    /// </summary>
    public static class Mirrormere
    {
        /// <summary>LevelData.gateGear of a mirrored level (no gear: the gates are passed on the other side of the lake).</summary>
        public const string Gate = "mirror";

        public const string KoiId = "koi", LampId = "moonlamp", BeamId = "moonbeam";

        /// <summary>Empty rows under B's lake, and between B's roof and A's lake.</summary>
        public const int Under = 2, Gap = 4;

        /// <summary>How deep a way down through the lowest floor may be (cells of rock taken out): what comes up out of
        /// the lake rises about as high as it fell, so a deeper shaft would hold it.</summary>
        public const int MaxPitDepth = 2;

        /// <summary>What lives in the reflection where its kin lives in the marsh (the rest is the same in both).</summary>
        static readonly Dictionary<string, string> BelowKin = new Dictionary<string, string>
        {
            { "heron", "shadowheron" },
        };

        /// <summary>The things of the marsh that have their reflection too: its creatures, loose things, treasure and
        /// the trap blocks (whose tiles are copied); never the doors, the shop, an altar, a cage or a story thing.</summary>
        static bool Reflected(string id, AreaConfig area)
        {
            if (id == "arrowtrap" || id == "gold_small" || id == "gold_big" || id == "gem") return true;
            bool In(WeightedId[] t) { if (t != null) foreach (var w in t) if (w.id == id) return true; return false; }
            return In(area.groundEnemies) || In(area.ceilingEnemies) || In(area.airEnemies) || In(area.items);
        }

        /// <summary>
        /// A boss hall of the Mirrormere (header "mirror: yes" in its file): the hall as drawn is the world above, its
        /// lowest row the lake's shore (the bottom border is dropped, as in Fold); the world below is its copy. The
        /// doors and everything placed stay above, but a moon lamp's beam ('l' in the file) burns below - and with
        /// exitBelow the way out is in the world below (the Reflection's hall: the fight ends down there).
        /// </summary>
        public static void FoldArena(LevelData d, bool exitBelow = false)
        {
            var src = d.grid;
            int W = src.Width, H = src.Height;
            var m = new MirrorInfo { bLake = Under };
            m.bTop = m.bLake + H - 1; m.aLake = m.bTop + Gap; m.aTop = m.aLake + H - 1;
            var g = new TileGrid(W, m.aTop) { mirror = m };
            int dyA = m.aLake - 1, dyB = m.bLake - 1;
            for (int r = 1; r < H; r++)
                for (int x = 0; x < W; x++) { var t = src.Get(x, r); g.SetRaw(x, r + dyA, t); g.SetRaw(x, r + dyB, t); }
            d.grid = g;
            var beams = new List<SpawnPoint>();
            for (int i = 0; i < d.spawns.Count; i++)
            {
                var sp = d.spawns[i];
                if (sp.id == LampId) beams.Add(new SpawnPoint(BeamId, new Vector2Int(sp.cell.x, sp.cell.y + dyB)));
                sp.cell = new Vector2Int(sp.cell.x, sp.cell.y + dyA); d.spawns[i] = sp;
            }
            d.spawns.AddRange(beams);
            d.entrance = new Vector2Int(d.entrance.x, d.entrance.y + dyA);
            var exitCell = new Vector2Int(d.exit.x, d.exit.y + (exitBelow ? dyB : dyA));
            if (exitBelow)
                for (int i = 0; i < d.spawns.Count; i++)
                    if (d.spawns[i].id == "door_exit") { var sp = d.spawns[i]; sp.cell = exitCell; d.spawns[i] = sp; }
            d.exit = exitCell;
        }

        public static void Fold(LevelData d, AreaConfig area, int levelNumber, Rng rng, int enemySafeRadius)
        {
            var src = d.grid;
            int W = src.Width, H = src.Height;
            int band = H - 1;                           // (the marsh without its bottom border)
            var m = new MirrorInfo { bLake = Under };
            m.bTop = m.bLake + band; m.aLake = m.bTop + Gap; m.aTop = m.aLake + band;
            var g = new TileGrid(W, m.aTop) { mirror = m };
            int dyA = m.aLake - 1, dyB = m.bLake - 1;   // old row r (1..H-1) is row r + dyA in the marsh, r + dyB in the reflection
            for (int r = 1; r < H; r++)
                for (int x = 0; x < W; x++)
                {
                    var t = src.Get(x, r);
                    g.SetRaw(x, r + dyA, t);
                    g.SetRaw(x, r + dyB, t);
                }
            // the lowest floor is the lake's shore: the side borders stay, the bottom border is gone
            d.grid = g;

            // everything the rooms placed is in the marsh
            Vector2Int A(Vector2Int c) => new Vector2Int(c.x, c.y + dyA);
            RectInt RA(RectInt r) => new RectInt(r.x, r.y + dyA, r.width, r.height);
            var below = new List<SpawnPoint>();
            for (int i = 0; i < d.spawns.Count; i++)
            {
                var sp = d.spawns[i];
                if (Reflected(sp.id, area))
                {
                    var b = sp; b.cell = new Vector2Int(sp.cell.x, sp.cell.y + dyB);
                    if (BelowKin.TryGetValue(sp.id, out var kin)) b.id = kin;
                    below.Add(b);
                }
                sp.cell = A(sp.cell); d.spawns[i] = sp;
            }
            for (int i = 0; i < d.droppedInWalls.Count; i++) { var sp = d.droppedInWalls[i]; sp.cell = A(sp.cell); d.droppedInWalls[i] = sp; }
            for (int i = 0; i < d.shopRects.Count; i++) d.shopRects[i] = RA(d.shopRects[i]);
            for (int i = 0; i < d.forcedRooms.Count; i++) d.forcedRooms[i] = RA(d.forcedRooms[i]);
            for (int i = 0; i < d.ropeSpots.Count; i++) d.ropeSpots[i] = A(d.ropeSpots[i]);
            if (d.roomRects != null)
                for (int i = 0; i < d.roomRects.GetLength(0); i++)
                    for (int j = 0; j < d.roomRects.GetLength(1); j++) d.roomRects[i, j] = RA(d.roomRects[i, j]);
            d.entrance = A(d.entrance);
            var exitB = new Vector2Int(d.exit.x, d.exit.y + dyB);
            d.exit = exitB;
            for (int i = 0; i < d.spawns.Count; i++)
                if (d.spawns[i].id == "door_exit") { var sp = d.spawns[i]; sp.cell = exitB; d.spawns[i] = sp; }

            // ways down into the lake, where the lowest floor is thin enough
            var pits = new List<int>();
            bool NearDoor(int x) => Mathf.Abs(x - d.entrance.x) <= 3 || Mathf.Abs(x - d.exit.x) <= 3;
            bool InShop(int x, int y) { foreach (var r in d.shopRects) if (r.Contains(new Vector2Int(x, y))) return true; return false; }
            // depth of rock over the lake at column x of the marsh (-1: no air over it near enough)
            int Depth(int x)
            {
                if (x < 2 || x > W - 3) return -1;
                int k = 0;
                while (k <= MaxPitDepth && g.IsSolid(x, m.aLake + k)) k++;
                if (k > MaxPitDepth) return -1;
                int air = m.aLake + k;
                if (!g.IsEmpty(x, air) || !g.IsEmpty(x, air + 1) || InShop(x, air)) return -1;
                for (int j = 0; j < k; j++) if (g.Get(x, m.aLake + j) == TileType.Bedrock) return -1;
                return k;
            }
            bool CanPit(int x) => Depth(x) >= 0 && Depth(x + 1) >= 0 && !NearDoor(x) && !NearDoor(x + 1);
            bool PitNear(int x0, int x1) { foreach (int p in pits) if (p + 1 >= x0 && p <= x1) return true; return false; }
            void Dig(int x)
            {
                pits.Add(x);
                for (int c = x; c <= x + 1; c++)
                    for (int k = 0; k <= MaxPitDepth; k++)
                    {
                        if (!g.IsSolid(c, m.aLake + k)) break;
                        g.SetRaw(c, m.aLake + k, TileType.Empty);
                        g.SetRaw(c, m.bLake + k, TileType.Empty);
                    }
            }
            // (a gap the rooms left in the lowest floor is a way down already)
            for (int x = 1; x < W - 1; x++)
                if (!g.IsSolid(x, m.aLake) && (pits.Count == 0 || pits[pits.Count - 1] < x - 1)) pits.Add(x);

            // the mirror gates: at the seams between rooms, kept apart and away from the doors
            int want = area.gatesByLevel != null && area.gatesByLevel.Length > 0 ? area.gatesByLevel[Mathf.Clamp(levelNumber - 1, 0, area.gatesByLevel.Length - 1)] : 0;
            int rx = d.roomRects != null ? d.roomRects.GetLength(0) : 0;
            var seams = new List<int>();
            for (int i = 1; i < rx; i++)
            {
                int sx = d.roomRects[i, 0].xMin;
                int lo = Mathf.Min(d.entrance.x, d.exit.x), hi = Mathf.Max(d.entrance.x, d.exit.x);     // (the way runs either way across)
                if (sx - 1 > lo + 4 && sx + 1 < hi - 4) seams.Add(sx);
            }
            var gates = new List<int>();
            for (int tries = 0; gates.Count < want && seams.Count > 0 && tries < 40; tries++)
            {
                int sx = seams[rng.Range(0, seams.Count)];
                bool apart = true;
                foreach (int o in gates) if (Mathf.Abs(o - sx) < 12) apart = false;
                if (!apart) { seams.Remove(sx); continue; }
                // a way down on both sides (2..11 cells from the wall), dug if the rooms left none
                bool ok = true;
                foreach (var (x0, x1) in new[] { (sx - 12, sx - 3), (sx + 2, sx + 11) })
                {
                    if (PitNear(x0, x1)) continue;
                    var spots = new List<int>();
                    for (int x = x0; x <= x1 - 1; x++) if (CanPit(x)) spots.Add(x);
                    if (spots.Count == 0) { ok = false; break; }
                    Dig(spots[rng.Range(0, spots.Count)]);
                }
                seams.Remove(sx);
                if (ok) gates.Add(sx);
            }
            // in the order the way meets them, from the entrance
            gates.Sort((a, b) => Mathf.Abs(a - d.entrance.x).CompareTo(Mathf.Abs(b - d.entrance.x)));
            for (int i = 0; i < gates.Count; i++)
            {
                // the first shuts the marsh (so the way goes under the lake), the next the reflection, ...
                bool shutA = i % 2 == 0;
                int y0 = shutA ? m.aLake : m.bLake, y1 = shutA ? m.aTop : m.bTop;
                for (int y = y0; y < y1; y++)
                    for (int x = gates[i] - 1; x <= gates[i]; x++) g.SetRaw(x, y, TileType.Bedrock);
                // the lake's shores stay one another's reflection: under the wall the other world's shore is shut too
                // (a gap the rooms left there would be a way through the lake that comes up inside the wall)
                for (int x = gates[i] - 1; x <= gates[i]; x++) { g.SetRaw(x, m.aLake, TileType.Bedrock); g.SetRaw(x, m.bLake, TileType.Bedrock); }
                int gx = gates[i];
                pits.RemoveAll(p => p + 1 >= gx - 1 && p <= gx);
                // (nothing of the rooms is left standing in the wall)
                below.RemoveAll(sp => !shutA && sp.cell.x >= gates[i] - 1 && sp.cell.x <= gates[i] && sp.cell.y >= y0 && sp.cell.y < y1);
                if (shutA) d.spawns.RemoveAll(sp => sp.cell.x >= gates[i] - 1 && sp.cell.x <= gates[i] && sp.cell.y >= y0 && sp.cell.y < y1 && sp.id != "door_entrance" && sp.id != "door_exit");
            }

            // more ways down along the lowest floor, kept apart
            for (int x = 3; x < W - 4; x++)
            {
                if (PitNear(x - 5, x + 6) || !CanPit(x) || !rng.Chance(area.mirrorPitChance)) continue;
                bool onGate = false;
                foreach (int gx in gates) if (x + 1 >= gx - 2 && x <= gx + 1) onGate = true;
                if (!onGate) Dig(x);
            }

            // a moon koi in some of the ways down (at the lake of the world above; param: how wide the way is) - not
            // where it would leap at a player just come in (the same room the other creatures keep from the entrance)
            bool NearEntrance(int x) => Mathf.Abs(x - d.entrance.x) <= enemySafeRadius && Mathf.Abs(m.aLake - d.entrance.y) <= enemySafeRadius;
            foreach (int x in pits)
                if (rng.Chance(area.koiChance) && !NearDoor(x) && !NearEntrance(x))
                {
                    int wide = g.IsSolid(x + 1, m.aLake) ? 1 : 2;
                    d.spawns.Add(new SpawnPoint(KoiId, new Vector2Int(x, m.aLake), 0, wide));
                }
            // moon lamps on plain floors of the world above, kept apart; each one's beam at the same place below
            var lamps = new List<Vector2Int>();
            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            foreach (var sp in below) taken.Add(new Vector2Int(sp.cell.x, sp.cell.y + (m.aLake - m.bLake)));
            int shift = m.aLake - m.bLake;
            for (int y = m.aLake + 1; y < m.aTop - 3 && area.moonLampChance > 0f; y++)
                for (int x = 3; x < W - 3; x++)
                {
                    var c = new Vector2Int(x, y);
                    bool plain(int yy) => g.IsEmpty(x, yy) && g.IsEmpty(x, yy + 1) && g.IsEmpty(x, yy + 2) && g.IsSolid(x, yy - 1) && !g.IsSpike(x, yy) && !g.IsSpike(x - 1, yy) && !g.IsSpike(x + 1, yy);
                    if (!plain(y) || !plain(y - shift) || taken.Contains(c) || InShop(x, y) || InShop(x, y + 1)) continue;
                    if (Mathf.Abs(x - d.entrance.x) <= 4 && Mathf.Abs(y - d.entrance.y) <= 3) continue;
                    if (Mathf.Abs(x - d.exit.x) <= 4 && Mathf.Abs(y - shift - d.exit.y) <= 3) continue;
                    bool apart = true;
                    foreach (var l in lamps) if (Mathf.Abs(l.x - x) + Mathf.Abs(l.y - y) < 10) { apart = false; break; }
                    if (!apart || !rng.Chance(area.moonLampChance)) continue;
                    lamps.Add(c); taken.Add(c);
                    d.spawns.Add(new SpawnPoint(LampId, c));
                    d.spawns.Add(new SpawnPoint(BeamId, new Vector2Int(x, y - shift)));
                }

            // the reflection's own things, where they still have room (not in a wall the gates or pits changed)
            foreach (var sp in below)
                if (!g.IsSolid(sp.cell.x, sp.cell.y) || sp.id == "arrowtrap") d.spawns.Add(sp);
            d.spawns.RemoveAll(sp => sp.id != "arrowtrap" && g.IsSolid(sp.cell.x, sp.cell.y));
            d.spawns.RemoveAll(sp => sp.id == "arrowtrap" && g.Get(sp.cell.x, sp.cell.y) != TileType.ArrowTrap);

            d.gateGear = gates.Count > 0 ? Gate : null;
            d.gateCount = gates.Count;
            d.gatesWanted = want;
            if (want > gates.Count) d.notes.Add($"mirror gates: {gates.Count} of {want}");
        }
    }
}
