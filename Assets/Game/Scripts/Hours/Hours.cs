using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours (a level's own pieces, LevelGenerator section 9p): still zones in open rooms, pendulum blades
    /// hung from long ceilings, star orbs in open air, and the level's one echo. Areas with none of these draw nothing
    /// (no rng is used: other areas' levels stay as they were).
    /// </summary>
    public static class Hours
    {
        public const string TickId = "tickblock", PendulumId = "pendulum", OrbId = "starorb", EchoId = "echo";

        public static void Fill(LevelData d, AreaConfig area, Rng rng, System.Func<int, int, bool> inShop, float scale)
        {
            if (area.tickBridgeChance <= 0f && area.pendulumChance <= 0f && !area.echo && area.starOrbChance <= 0f) return;
            var g = d.grid;
            int W = g.Width, H = g.Height;
            var placed = new List<Vector2Int>();
            bool Near(Vector2Int c, int dist) { foreach (var o in placed) if (Mathf.Abs(o.x - c.x) < dist && Mathf.Abs(o.y - c.y) < dist) return true; return false; }
            bool NearDoor(Vector2Int c, int dist) => Mathf.Abs(c.x - d.entrance.x) + Mathf.Abs(c.y - d.entrance.y) < dist || Mathf.Abs(c.x - d.exit.x) + Mathf.Abs(c.y - d.exit.y) < dist;
            bool Open(int x0, int y0, int r)
            {
                for (int y = y0 - r; y <= y0 + r; y++)
                    for (int x = x0 - r; x <= x0 + r; x++)
                        if (!g.InBounds(x, y) || g.IsSolid(x, y)) return false;
                return true;
            }

            // ---- bridges of tick blocks: over a gap of two to seven cells between two floors at the same height (a drop
            // of two or more under it), the gap's cells at the floors' height taken in turn by tick and tock blocks
            if (area.tickBridgeChance > 0f)
                for (int y = 2; y < H - 3; y++)
                    for (int x = 2; x < W - 8; x++)
                    {
                        // a floor's edge at x-1 (solid, room to stand on it), then the gap
                        if (!g.IsSolid(x - 1, y) || g.IsSolid(x - 1, y + 1) || !g.IsEmpty(x, y)) continue;
                        int len = 0;
                        while (len <= 7 && g.IsEmpty(x + len, y) && !g.IsSolid(x + len, y - 1) && g.IsEmpty(x + len, y + 1)) len++;
                        int x1 = x + len;          // the far floor
                        if (len < 2 || len > 7 || !g.IsSolid(x1, y) || g.IsSolid(x1, y + 1)) continue;
                        bool ok = true;
                        for (int k = 0; k < len && ok; k++)
                            if (inShop(x + k, y) || g.IsLadder(x + k, y) || g.IsLadder(x + k, y + 1)) ok = false;
                        var c = new Vector2Int(x + len / 2, y);
                        if (!ok || Near(c, 8) || NearDoor(c, 5)) continue;
                        if (!rng.Chance(area.tickBridgeChance * Mathf.Min(scale, 1.6f))) continue;
                        placed.Add(c);
                        for (int k = 0; k < len; k++) d.spawns.Add(new SpawnPoint(TickId, new Vector2Int(x + k, y), 0, k % 2));
                        x = x1;
                    }

            // ---- pendulums: under a ceiling with a floor four to six cells below (its chain hangs to just over that
            // floor), and the whole fan it swings through open air - its chain and blade never pass through rock
            if (area.pendulumChance > 0f)
                for (int y = 5; y < H - 1; y++)
                    for (int x = 3; x < W - 3; x++)
                    {
                        if (!g.IsSolid(x, y + 1) || g.IsSolid(x, y)) continue;
                        int floor = y; while (floor > 0 && !g.IsSolid(x, floor - 1)) floor--;
                        int drop = y + 1 - floor;
                        if (drop < 4 || drop > 6) continue;
                        float len = drop - 0.75f;
                        var hook = new Vector2(x + 0.5f, y + 1f);
                        bool room = true;
                        for (float ang = -60f; ang <= 60f && room; ang += 5f)
                            for (float r = 0.5f; r <= len + 0.5f && room; r += 0.4f)
                            {
                                var q = hook + new Vector2(Mathf.Sin(ang * Mathf.Deg2Rad), -Mathf.Cos(ang * Mathf.Deg2Rad)) * r;
                                if (g.IsSolid(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y))) room = false;
                            }
                        var c = new Vector2Int(x, y);
                        if (!room || inShop(x, y) || Near(c, 6) || NearDoor(c, 5)) continue;
                        // its blade sweeps down to the floor under it and out to the sides: never across a door's way
                        float reach = (y + 1 - floor) * 0.85f + 2.5f;
                        bool SweepsDoor(Vector2Int door) => Mathf.Abs(door.x - x) < reach && door.y >= floor - 2 && door.y <= y + 1;
                        if (SweepsDoor(d.entrance) || SweepsDoor(d.exit)) continue;
                        if (!rng.Chance(area.pendulumChance * Mathf.Min(scale, 1.6f))) continue;
                        placed.Add(c);
                        d.spawns.Add(new SpawnPoint(PendulumId, c, 0, rng.Range(0, 6)));
                    }

            // ---- star orbs: open air all round the loop it flies (two cells to each side, one up and down)
            bool LoopOpen(int x0, int y0)
            {
                for (int y = y0 - 1; y <= y0 + 1; y++)
                    for (int x = x0 - 2; x <= x0 + 2; x++)
                        if (!g.InBounds(x, y) || g.IsSolid(x, y)) return false;
                return true;
            }
            if (area.starOrbChance > 0f)
                for (int y = 4; y < H - 3; y += 3)
                    for (int x = 4; x < W - 4; x += 3)
                    {
                        var c = new Vector2Int(x, y);
                        if (inShop(x, y) || !g.IsEmpty(x, y) || !LoopOpen(x, y) || Near(c, 7) || NearDoor(c, 8)) continue;
                        if (!rng.Chance(area.starOrbChance * Mathf.Min(scale, 1.6f))) continue;
                        placed.Add(c);
                        d.spawns.Add(new SpawnPoint(OrbId, c));
                    }

            // ---- the echo: one a level, where the player comes in
            if (area.echo) d.spawns.Add(new SpawnPoint(EchoId, d.entrance));
        }
    }
}
