using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// How many of each thing an area's levels hold, over many seeds (creatures, traps): for seeing whether an area's
    /// creatures and traps come up as often as meant. Batch: -executeMethod Gloomdelve.EditorTools.SpawnCensus.Batch
    /// -censusAreas "hours,mirrormere" [-seeds 40]; writes TestResults/spawn_census.txt.
    /// </summary>
    public static class SpawnCensus
    {
        public static void Batch()
        {
            var args = System.Environment.GetCommandLineArgs();
            string areas = "hours"; int seeds = 40;
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-censusAreas") areas = args[i + 1];
                if (args[i] == "-seeds") int.TryParse(args[i + 1], out seeds);
            }
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Game/Data/GameConfig.asset");
            var templates = RoomTemplates.Parse(cfg.roomTemplates.text);
            var sb = new StringBuilder();
            foreach (var want in areas.Split(','))
            {
                var stages = cfg.stages.Where(s => s != null && s.kind == LevelKind.Area && s.area != null &&
                    (s.area.name.ToLowerInvariant().Contains(want) || s.area.displayName.ToLowerInvariant().Contains(want))).ToList();
                if (stages.Count == 0) { sb.AppendLine($"{want}: no levels"); continue; }
                var count = new Dictionary<string, int>(); int levels = 0, rooms = 0;
                // how the creatures are spread: creatures per open room (rooms that are not solid rock), and the rooms on the path apart
                var perRoom = new Dictionary<int, int>(); var perPathRoom = new Dictionary<int, int>(); int openRooms = 0;
                foreach (var st in stages)
                    for (int seed = 1; seed <= seeds; seed++)
                    {
                        var d = LevelGenerator.Generate(new GenRequest { seed = seed * 7919 + st.levelNumber, area = st.area, levelNumber = st.levelNumber, name = st.displayName, config = cfg, templates = templates });
                        levels++; rooms += st.area.roomsX * st.area.roomsY;
                        if (d.roomRects != null)
                            for (int ry = 0; ry < d.roomRects.GetLength(1); ry++)
                                for (int rx = 0; rx < d.roomRects.GetLength(0); rx++)
                                {
                                    if (d.roomSolid != null && d.roomSolid[rx, ry]) continue;
                                    var rr = d.roomRects[rx, ry];
                                    int n = 0;
                                    foreach (var sp in d.spawns) if (rr.Contains(sp.cell) && cfg.prefabs.Get(sp.id) is Enemy && !(cfg.prefabs.Get(sp.id) is Shopkeeper)) n++;
                                    openRooms++;
                                    int b = Mathf.Min(n, 5);
                                    perRoom.TryGetValue(b, out int c0); perRoom[b] = c0 + 1;
                                    bool onPath = d.roomTypes != null && d.roomTypes[rx, ry] > 0;
                                    if (onPath) { perPathRoom.TryGetValue(b, out int c1); perPathRoom[b] = c1 + 1; }
                                }
                        foreach (var sp in d.spawns)
                        {
                            count.TryGetValue(sp.id, out int n); count[sp.id] = n + 1;
                            // a bridge of tick blocks starts where the cell to its left is not one
                            if (sp.id == Hours.TickId && !d.spawns.Exists(o => o.id == Hours.TickId && o.cell == sp.cell + Vector2Int.left)) { count.TryGetValue("(tick bridges)", out int b); count["(tick bridges)"] = b + 1; }
                            // a pendulum whose blade can reach a door (its chain hangs to the floor under it)
                            if (sp.id == Hours.PendulumId)
                            {
                                int x = sp.cell.x, y = sp.cell.y, floor = y; while (floor > 0 && !d.grid.IsSolid(x, floor - 1)) floor--;
                                float reach = (y + 1 - floor) * 0.82f + 1f;
                                if (y + 1 - floor > 6) { count.TryGetValue("!pendulum hung too high", out int hh); count["!pendulum hung too high"] = hh + 1; }
                                foreach (var door in new[] { d.entrance, d.exit })
                                    if (Mathf.Abs(door.x - x) < reach && door.y >= floor - 1 && door.y <= y) { count.TryGetValue("!pendulum at a door", out int m); count["!pendulum at a door"] = m + 1; }
                            }
                        }
                    }
                sb.AppendLine($"{stages[0].area.displayName}: {levels} levels ({rooms / levels} rooms each) - per level:");
                foreach (var kv in count.OrderByDescending(k => k.Value)) sb.AppendLine($"   {kv.Key,-18} {kv.Value / (float)levels,6:0.0}");
                int pathRooms = perPathRoom.Values.Sum();
                sb.AppendLine($"   creatures in a room (of {openRooms / levels} open rooms a level): " + string.Join("  ", Enumerable.Range(0, 6).Select(k => $"{(k == 5 ? "5+" : k.ToString())}: {100f * (perRoom.TryGetValue(k, out int v) ? v : 0) / Mathf.Max(1, openRooms):0}%")));
                sb.AppendLine($"   ... in a room the way goes through ({pathRooms / levels} a level): " + string.Join("  ", Enumerable.Range(0, 6).Select(k => $"{(k == 5 ? "5+" : k.ToString())}: {100f * (perPathRoom.TryGetValue(k, out int v) ? v : 0) / Mathf.Max(1, pathRooms):0}%")));
                sb.AppendLine();
            }
            System.IO.Directory.CreateDirectory("TestResults");
            System.IO.File.WriteAllText("TestResults/spawn_census.txt", sb.ToString());
            Debug.Log(sb.ToString());
            EditorApplication.Exit(0);
        }
    }
}
