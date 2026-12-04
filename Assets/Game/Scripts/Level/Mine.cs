using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep Mines: the workings of a level - what can be brought down and blown up. Room templates lay some of it:
    /// 'g' a gas pocket in the rock (TileType.GasPocket; the bomb gate gate_bomb_c has one in its rubble, so fire opens
    /// it as well as a bomb), 't' a mine torch in its bracket, 'L' the deck of a winch lift at the foot of its shaft and
    /// 'l' a cell of the row it stops at on top. The rest is laid here: timber props under stretches of loose roof
    /// (TileType.LooseRock) where a floor has a low roof over it, gas pockets in the walls (a torch never far from one),
    /// ore carts on short rails along plain floors running up to a wall, tripwire charges in walls at the end of a
    /// floor, mine rats in packs. The route check takes loose roof as rock and a gas pocket as rock that can be cleared
    /// like rubble (LevelValidator.GearGrid); it leaves the props, carts, lifts and charges out.
    /// </summary>
    public static class Mine
    {
        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale,
                                List<Vector2Int> gasMarks, List<Vector2Int> torchMarks, List<Vector2Int> liftMarks, List<Vector2Int> liftTops)
        {
            var g = d.grid;
            // (no draws from rng in other areas: their levels stay what they were)
            if (gasMarks.Count == 0 && torchMarks.Count == 0 && liftMarks.Count == 0 && area.timberChance <= 0f && area.gasPocketChance <= 0f &&
                area.oreCartChance <= 0f && area.tripwireChance <= 0f && area.ratPackChance <= 0f) return;
            bool NearADoor(int x, int y, int r) =>
                (Mathf.Abs(x - d.entrance.x) <= r && Mathf.Abs(y - d.entrance.y) <= 2) || (Mathf.Abs(x - d.exit.x) <= r && Mathf.Abs(y - d.exit.y) <= 2);
            var taken = new HashSet<Vector2Int>();
            foreach (var sp in d.spawns) taken.Add(sp.cell);
            bool PlainFloor(int x, int y) =>
                g.IsEmpty(x, y) && g.IsEmpty(x, y + 1) && g.IsSolid(x, y - 1) && g.Get(x, y - 1) != TileType.CartDeck &&
                !g.IsSpike(x, y) && !inShop(x, y) && !taken.Contains(new Vector2Int(x, y));
            bool Rock(TileType t) => t == TileType.Dirt || t == TileType.GoldVein || t == TileType.GemVein;

            // ---- what the templates laid
            var pockets = new List<Vector2Int>();
            foreach (var c in gasMarks) { g.SetRaw(c.x, c.y, TileType.GasPocket); pockets.Add(c); d.spawns.Add(new SpawnPoint("gaspocket", c)); taken.Add(c); }
            var torches = new List<Vector2Int>(torchMarks);
            foreach (var c in torchMarks) { d.spawns.Add(new SpawnPoint("minetorch", c, WallSide(g, c))); taken.Add(c); }
            foreach (var c in liftMarks)
            {
                if (liftMarks.Contains(new Vector2Int(c.x - 1, c.y))) continue;                  // not the left cell of its deck
                int top = -1;
                foreach (var t in liftTops) if (t.x >= c.x && t.x < c.x + WinchLift.Width && t.y > c.y) top = t.y;
                if (top < 0) continue;
                d.spawns.Add(new SpawnPoint("winchlift", c, 0, top));
                for (int k = 0; k < WinchLift.Width; k++) taken.Add(new Vector2Int(c.x + k, c.y));
            }

            // ---- timber props: a floor with a low roof over it (2-3 cells), the roof plain rock 3-5 cells wide and rock
            // over that again; the roof becomes loose rock, the prop stands in the middle of it
            if (area.timberChance > 0f)
            {
                var props = new List<Vector2Int>();
                for (int y = 2; y < g.Height - 5; y++)
                    for (int x = 2; x < g.Width - 3; x++)
                    {
                        if (!PlainFloor(x, y)) continue;
                        int h = 0;
                        while (h < 4 && g.IsEmpty(x, y + h)) h++;
                        if (h < 2 || h > 3 || !Rock(g.Get(x, y + h))) continue;
                        int w = 0;
                        while (w < 5 && PlainFloor(x + w, y) && Rock(g.Get(x + w, y + h)) && Rock(g.Get(x + w, y + h + 1)) &&
                               OpenColumn(g, x + w, y, h)) w++;
                        if (w < 3) continue;
                        var here = new Vector2Int(x + w / 2, y);
                        if (NearADoor(here.x, y, 3) || inShop(here.x, y + h) || !Apart(props, here, 12) || !rng.Chance(area.timberChance * Mathf.Min(scale, 1.6f))) { x += w; continue; }
                        props.Add(here);
                        for (int k = 0; k < w; k++)
                        {
                            g.SetRaw(x + k, y + h, TileType.LooseRock);
                            if (rng.Chance(0.5f) && Rock(g.Get(x + k, y + h + 1)) && g.IsSolid(x + k, y + h + 2)) g.SetRaw(x + k, y + h + 1, TileType.LooseRock);
                        }
                        taken.Add(here);
                        d.spawns.Add(new SpawnPoint("timberprop", here, 0, h, $"{x},{x + w - 1}"));
                        x += w;
                    }
            }

            // ---- gas pockets: a cell of wall at head height beside a floor, a torch not far off
            if (area.gasPocketChance > 0f)
            {
                for (int y = 3; y < g.Height - 2; y++)
                    for (int x = 1; x < g.Width - 1; x++)
                        for (int dir = -1; dir <= 1; dir += 2)
                        {
                            if (!Rock(g.Get(x, y)) || !g.IsSolid(x, y + 1) || !g.IsEmpty(x + dir, y) || !g.IsEmpty(x + dir, y - 1) || !g.IsSolid(x + dir, y - 2)) continue;
                            var here = new Vector2Int(x, y);
                            if (inShop(x + dir, y) || NearADoor(x + dir, y - 1, 4) || !Apart(pockets, here, 10) || !rng.Chance(area.gasPocketChance * Mathf.Min(scale, 1.6f))) continue;
                            g.SetRaw(x, y, TileType.GasPocket);
                            pockets.Add(here); taken.Add(here);
                            d.spawns.Add(new SpawnPoint("gaspocket", here));
                            // a torch in a bracket along the floor, a few cells off (none near yet)
                            if (!Near(torches, here, 9))
                                for (int k = 3; k <= 7; k++)
                                {
                                    var tc = new Vector2Int(x + dir * k, y - 1);
                                    if (!PlainFloor(tc.x, tc.y)) continue;
                                    torches.Add(tc); taken.Add(tc);
                                    d.spawns.Add(new SpawnPoint("minetorch", tc, WallSide(g, tc)));
                                    break;
                                }
                        }
            }

            // ---- ore carts: a rail along a plain floor running up to a wall at one end, the cart at the other
            if (area.oreCartChance > 0f)
            {
                var carts = new List<Vector2Int>();
                for (int y = 2; y < g.Height - 3; y++)
                    for (int x = 2; x < g.Width - 2; x++)
                    {
                        if (!PlainFloor(x, y)) continue;
                        int end = x;
                        while (end + 1 < g.Width - 2 && PlainFloor(end + 1, y)) end++;
                        int len = end - x + 1;
                        if (len >= 6 && rng.Chance(area.oreCartChance * Mathf.Min(scale, 1.6f)))
                        {
                            int rl = Mathf.Min(len, 6 + rng.Range(0, 7));
                            bool wallR = g.IsSolid(end + 1, y), wallL = g.IsSolid(x - 1, y);
                            int a = wallR || !wallL ? end + 1 - rl : x;            // (against the wall where there is one)
                            int b = a + rl - 1;
                            int cartAt = wallR ? a : b;                             // the cart waits at the open end
                            var here = new Vector2Int(cartAt, y);
                            if (!NearADoor((a + b) / 2, y, rl / 2 + 2) && Apart(carts, here, 14))
                            {
                                carts.Add(here);
                                for (int k = a; k <= b; k++) taken.Add(new Vector2Int(k, y));
                                d.spawns.Add(new SpawnPoint("orecart", here, 0, 0, $"{a},{b}"));
                            }
                        }
                        x = end;
                    }
            }

            // ---- tripwire charges: in the wall at the end of a floor, the wire run out 3-5 cells along it
            if (area.tripwireChance > 0f)
            {
                var charges = new List<Vector2Int>();
                for (int y = 2; y < g.Height - 2; y++)
                    for (int x = 1; x < g.Width - 1; x++)
                        for (int dir = -1; dir <= 1; dir += 2)
                        {
                            if (!Rock(g.Get(x, y)) || !g.IsSolid(x, y + 1)) continue;
                            int run = 0;
                            while (run < 6 && PlainFloor(x + dir * (run + 1), y)) run++;
                            if (run < 4) continue;
                            var here = new Vector2Int(x, y);
                            if (NearADoor(x + dir * 2, y, 5) || inShop(x + dir, y) || !Apart(charges, here, 14) || !Apart(pockets, here, 5) ||
                                !rng.Chance(area.tripwireChance * Mathf.Min(scale, 1.6f))) continue;
                            int len = Mathf.Min(run - 1, 3 + rng.Range(0, 3));
                            charges.Add(here);
                            for (int k = 1; k <= len; k++) taken.Add(new Vector2Int(x + dir * k, y));
                            d.spawns.Add(new SpawnPoint("tripcharge", here, dir, len));
                        }
            }

            // ---- mine rats come in packs: one or two more beside each
            if (area.ratPackChance > 0f)
            {
                int n = d.spawns.Count;
                for (int i = 0; i < n; i++)
                {
                    var sp = d.spawns[i];
                    if (sp.id != "minerat") continue;
                    int more = rng.Chance(area.ratPackChance) ? 1 + rng.Range(0, 2) : 0;
                    for (int k = 1; k <= more; k++)
                        foreach (int side in new[] { k, -k })
                        {
                            var c = new Vector2Int(sp.cell.x + side, sp.cell.y);
                            if (!PlainFloor(c.x, c.y) || NearADoor(c.x, c.y, 3)) continue;
                            taken.Add(c);
                            d.spawns.Add(new SpawnPoint("minerat", c, side > 0 ? 1 : -1));
                            break;
                        }
                }
            }
        }

        /// <summary>The cells of a prop's column are open air all the way up to its roof.</summary>
        static bool OpenColumn(TileGrid g, int x, int y, int h)
        {
            for (int k = 0; k < h; k++) if (!g.IsEmpty(x, y + k)) return false;
            return true;
        }

        /// <summary>The side of a torch's cell with wall beside it (its bracket), or 0 (on the back wall).</summary>
        static int WallSide(TileGrid g, Vector2Int c) => g.IsSolid(c.x - 1, c.y) ? -1 : g.IsSolid(c.x + 1, c.y) ? 1 : 0;

        static bool Apart(List<Vector2Int> list, Vector2Int c, int dist)
        {
            foreach (var o in list) if (Mathf.Abs(o.x - c.x) + Mathf.Abs(o.y - c.y) < dist) return false;
            return true;
        }

        static bool Near(List<Vector2Int> list, Vector2Int c, int dist) => !Apart(list, c, dist);

        // ------------------------------------------------------------------ the grid the route check plans on

        /// <summary>The grid with its gas pockets gone (fire or a bomb clears them as it clears rubble).</summary>
        public static void ClearPockets(TileGrid g)
        {
            for (int y = 0; y < g.Height; y++)
                for (int x = 0; x < g.Width; x++)
                    if (g.Get(x, y) == TileType.GasPocket) g.SetRaw(x, y, TileType.Empty);
        }

        // ------------------------------------------------------------------ the Miner's Pick

        [System.ThreadStatic] static Dictionary<int, int> wear;
        [System.ThreadStatic] static TileGrid wearGrid;

        /// <summary>A blow of the blade by whoever carries the Miner's Pick on a cell of rubble: 'Blows' of them and it
        /// breaks. True when it broke.</summary>
        public static bool StrikeRubble(World w, int x, int y)
        {
            if (w == null || w.Grid.Get(x, y) != TileType.Rubble) return false;
            if (wearGrid != w.Grid || wear == null) { wearGrid = w.Grid; wear = new Dictionary<int, int>(); }
            int key = y * w.Grid.Width + x;
            wear.TryGetValue(key, out int n);
            n++;
            var at = new Vector2(x + 0.5f, y + 0.5f);
            if (n >= PickBlows)
            {
                wear.Remove(key);
                w.DestroyTile(x, y);
                Sfx.Play("crack", at, 0.9f, 0.9f);
                return true;
            }
            wear[key] = n;
            Fx.Debris(at, new Color(0.5f, 0.42f, 0.4f), 3);
            Sfx.Play("clang", at, 0.5f, 1.4f);
            return false;
        }

        /// <summary>Blows of the blade a cell of rubble takes from whoever carries the Miner's Pick.</summary>
        public const int PickBlows = 3;
    }
}
