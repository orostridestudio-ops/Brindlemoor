using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Parses a hand-made level (tutorial, final vault).
    /// Header lines "key: value" (sign1..sign9 = sign texts), then a line "---", then rows top to bottom.
    /// Legend: . empty  # dirt  X bedrock  B brick  = platform  H ladder  ^ spikes  A arrow trap  f flame vent
    ///         v stalactite  w crusher  $ gold vein  T gold  * gem  S entrance  G exit  Y Heartstone on altar
    ///         s snake  b bat  x spider  t toad  r brute  e ember bat  o rock  u pot  c crate  k bomb bag  q rope pile
    ///         Z boss (id from the header line "boss: id")  h treasure chest  K shopkeeper  M shop item
    ///         (header "mirror: yes": the hall is doubled under a lake, Mirrormere.FoldArena;
    ///         "mirrorExit: below" puts its way out in the world below; "mirrorFace: sealed" makes the lake's face a
    ///         floor of glass that nothing goes through - markers on the lake's row stand on it; a mirror hall with a boss
    ///         leans the view into the world the player is in)
    ///         1-9 signs   a water   : dry basin the water may rise into (header "tide: seconds" gives it a tide)
    ///         + any symbol from GameConfig.customMarkers
    ///         Header "dark: yes": a boss hall that is not lit up (LevelLighting).
    ///         + the hall's own marks, from its header: "marks: l=moonlamp, ..." - what belongs to one hall only is said
    ///         there, never added to the legend every hall shares (a letter another hall already uses would change it)
    ///         Any other symbol is not known: it is left empty and listed (LevelData.unknownMarks; the build refuses it).
    /// </summary>
    public static class HandcraftedLevel
    {
        /// <summary>
        /// Which villager's house each 'V' door of the village street is, from left to right (numbers of Villagers.All).
        /// Pip's Oddments - every consumable for a climb - stands next to the player's own house, the last door.
        /// </summary>
        public static readonly int[] StreetOrder = { 0, 1, 2, 3, 5, 4 };

        public static LevelData Parse(string text, string name, LevelKind kind, int seed, IList<MarkerDef> customMarkers = null)
        {
            var custom = RoomLegend.CustomMap(customMarkers);
            var lines = text.Replace("\r", "").Split('\n');
            var header = new Dictionary<string, string>();
            int i = 0;
            for (; i < lines.Length; i++)
            {
                var l = lines[i];
                if (l.Trim() == "---") { i++; break; }
                int c = l.IndexOf(':');
                if (c > 0) header[l.Substring(0, c).Trim()] = l.Substring(c + 1).Trim();
            }
            // the hall's own marks ("marks: l=moonlamp, k=..."): they come before every shared one
            var own = new Dictionary<char, string>();
            if (header.TryGetValue("marks", out var marks))
                foreach (var part in marks.Split(','))
                {
                    var kv = part.Split('=');
                    if (kv.Length == 2 && kv[0].Trim().Length == 1 && kv[1].Trim().Length > 0) own[kv[0].Trim()[0]] = kv[1].Trim();
                }
            var rows = new List<string>();
            bool darkHall = header.TryGetValue("dark", out var darkV) && darkV.Trim() == "yes";
            for (; i < lines.Length; i++)
            {
                var l = lines[i].TrimEnd();
                if (l.Length == 0) continue;
                rows.Add(l);
            }
            int H = rows.Count, W = 0;
            foreach (var r in rows) W = Math.Max(W, r.Length);
            var g = new TileGrid(W, H);
            var d = new LevelData { name = name, kind = kind, seed = seed, grid = g, darkHall = darkHall };
            var rng = new Rng(seed);
            bool hasEntrance = false, hasExit = false;
            int houses = 0, rooms = 0;      // (the villagers' doors are numbered along the street by StreetOrder)
            var water = new HashSet<Vector2Int>();
            var lava = new List<Vector2Int>();             // lava cells (Cinderfall Caldera)
            var basin = new HashSet<Vector2Int>();

            for (int ry = 0; ry < H; ry++)
            {
                string row = rows[ry];
                int y = H - 1 - ry;
                for (int x = 0; x < W; x++)
                {
                    char ch = x < row.Length ? row[x] : 'X';
                    var cell = new Vector2Int(x, y);
                    TileType t = TileType.Empty;
                    if (own.TryGetValue(ch, out var ownId))
                    {
                        // "breakable": dirt, and the hall's ground keeps its shape everywhere else (TileGrid.breakableOnly)
                        // "frozensnake": a snake held fast in ice (Snake.Frozen: the tutorial's, to learn the whip on)
                        if (ownId == "frozensnake") { d.spawns.Add(new SpawnPoint("snake", cell, -1, Snake.FrozenParam)); g.SetRaw(x, y, t); continue; }
                        if (ownId == "breakable") { (g.breakableOnly ??= new HashSet<Vector2Int>()).Add(cell); g.SetRaw(x, y, TileType.Dirt); continue; }
                        // "signN" with "signN: words" in the header: one more lesson than the nine numbers hold
                        if (ownId.StartsWith("sign") && header.TryGetValue(ownId, out var ownMsg))
                        {
                            int.TryParse(ownId.Substring(4), out int ownNo);
                            d.spawns.Add(new SpawnPoint("sign", cell, 0, ownNo, ownMsg)); d.signs.Add(ownMsg); g.SetRaw(x, y, t); continue;
                        }
                        d.spawns.Add(new SpawnPoint(ownId, cell)); g.SetRaw(x, y, t); continue;
                    }
                    switch (ch)
                    {
                        case '#': t = TileType.Dirt; break;
                        case 'X': t = TileType.Bedrock; break;
                        case 'B': t = TileType.Brick; break;
                        case '=': t = TileType.Platform; break;
                        case 'H': t = TileType.Ladder; break;
                        case '^': t = TileType.Spikes; break;
                        case 'A': t = TileType.ArrowTrap; break;
                        case 'f': t = TileType.VentBlock; break;
                        case '$': t = TileType.GoldVein; break;
                        case '%': t = TileType.Rubble; break;
                        case 'S': d.entrance = cell; hasEntrance = true; break;
                        case 'G': d.exit = cell; hasExit = true; break;
                        case 'Y': d.goal = cell; d.spawns.Add(new SpawnPoint("altar", cell)); d.spawns.Add(new SpawnPoint("heartstone", cell)); break;
                        case 'v': d.spawns.Add(new SpawnPoint("stalactite", cell)); break;
                        case 'w': d.spawns.Add(new SpawnPoint("crusher", cell)); break;
                        case 'T': d.spawns.Add(new SpawnPoint(rng.Chance(0.6f) ? "gold_small" : "gold_big", cell)); break;
                        case '*': d.spawns.Add(new SpawnPoint("gem", cell)); break;
                        case 's': d.spawns.Add(new SpawnPoint("snake", cell, -1)); break;
                        case 'b': d.spawns.Add(new SpawnPoint("bat", cell)); break;
                        case 'x': d.spawns.Add(new SpawnPoint("spider", cell)); break;
                        case 't': d.spawns.Add(new SpawnPoint("toad", cell, -1)); break;
                        case 'r': d.spawns.Add(new SpawnPoint("brute", cell, -1)); break;
                        case 'e': d.spawns.Add(new SpawnPoint("emberbat", cell)); break;
                        case 'o': d.spawns.Add(new SpawnPoint("rock", cell)); break;
                        case 'u': d.spawns.Add(new SpawnPoint("pot", cell)); break;
                        case 'c': d.spawns.Add(new SpawnPoint("crate", cell)); break;
                        case 'k': d.spawns.Add(new SpawnPoint("bombbag", cell)); break;
                        case 'q': d.spawns.Add(new SpawnPoint("ropepile", cell)); break;
                        case 'Z': if (header.TryGetValue("boss", out var bossId) && bossId.Length > 0) d.spawns.Add(new SpawnPoint(bossId, cell, -1)); break;
                        case 'h': d.spawns.Add(new SpawnPoint("chest", cell)); break;
                        case 'K': d.spawns.Add(new SpawnPoint("shopkeeper", cell, -1)); break;
                        case 'M': d.spawns.Add(new SpawnPoint("shopitem", cell)); break;
                        // Brindlemoor: the doors of the street (V = the villagers' houses in the order of Villagers.All,
                        // W = the village hall, Q = the player's house) and the rooms behind them (I, in the order
                        // forge, ropewalk, apothecary, map room, oddments, lamp house, hall, home: the door of each room)
                        case 'V': d.spawns.Add(new SpawnPoint("building", cell, 0, houses < StreetOrder.Length ? StreetOrder[houses++] : houses++)); break;
                        case 'W': d.spawns.Add(new SpawnPoint("building", cell, 0, 6)); break;
                        case 'Q': d.spawns.Add(new SpawnPoint("building", cell, 0, 7)); break;
                        case 'I': d.spawns.Add(new SpawnPoint("interior", cell, 0, rooms++)); break;
                        // things that stand in the street
                        case 'j': d.spawns.Add(new SpawnPoint("crystal", cell)); break;             // a resonant crystal (the Facet's hall)
                        case 'i': d.spawns.Add(new SpawnPoint("sandpillar", cell)); break;          // a stone slab that rises and sinks, in this cell and the next (the Dune Queen's chamber)
                        case '~': d.spawns.Add(new SpawnPoint("quicksand", cell)); break;          // a cell of quicksand in the floor (the Dune Queen's chamber)
                        case 'a': water.Add(cell); break;                                           // water (Drowned Grotto)
                        case ':': basin.Add(cell); break;                                           // dry, but water may rise into it
                        case '!': lava.Add(cell); break;                                            // lava (Cinderfall Caldera)
                        case 'C': d.spawns.Add(new SpawnPoint("cocoon", cell)); break;             // a cocoon on its thread (the Broodmother's den)
                        case 'R': d.spawns.Add(new SpawnPoint("pavement", cell)); break;           // the paved street (put it in the second cell of the row)
                        case 'L': d.spawns.Add(new SpawnPoint("streetlamp", cell)); break;         // lamp post, a string of lights running on to the next
                        case 'J': d.spawns.Add(new SpawnPoint("streetlamp_end", cell)); break;     // the last post of the row
                        case 'U': d.spawns.Add(new SpawnPoint("bench", cell)); break;
                        case 'F': d.spawns.Add(new SpawnPoint("firtree", cell)); break;
                        case 'N': d.spawns.Add(new SpawnPoint("snowman", cell)); break;
                        case 'D': d.spawns.Add(new SpawnPoint("woodpile", cell)); break;
                        case 'E': d.spawns.Add(new SpawnPoint("cratestack", cell)); break;
                        case 'y': d.spawns.Add(new SpawnPoint("firsmall", cell)); break;           // a young fir, undressed
                        case 'O': d.spawns.Add(new SpawnPoint("baretree", cell)); break;           // a bare tree under snow
                        case 'P': d.spawns.Add(new SpawnPoint("shaketree", cell)); break;          // a fir like the others, by the village hall: it can be shaken (ShakeTree)
                        case 'z': d.spawns.Add(new SpawnPoint("snowbush", cell)); break;
                        case '&': d.spawns.Add(new SpawnPoint("codexchest", cell, 0, 0, Codex.Key)); break;      // the chest that holds the Field Guide (end of the tutorial)
                        case 'd': d.spawns.Add(new SpawnPoint("kennel", cell)); break;             // the kennel (it keeps the village dog)
                        case 'n': d.spawns.Add(new SpawnPoint("kennelroom", cell)); break;         // the room inside the kennel (in the first cell of its floor, by its little door)
                        default:
                            if (ch >= '1' && ch <= '9')
                            {
                                header.TryGetValue("sign" + ch, out var msg);
                                d.spawns.Add(new SpawnPoint("sign", cell, 0, ch - '0', msg ?? ""));
                                d.signs.Add(msg ?? "");
                            }
                            else if (custom.TryGetValue(ch, out var cm))
                            {
                                t = cm.tile;
                                if (!string.IsNullOrEmpty(cm.spawnId)) d.spawns.Add(new SpawnPoint(cm.spawnId, cell, -1));
                            }
                            else if (ch != '.' && ch != ' ') d.unknownMarks.Add(ch);
                            break;
                    }
                    g.SetRaw(x, y, t);
                }
            }
            if (!hasEntrance) throw new FormatException($"Level '{name}' has no entrance (S)");
            if (!hasExit) throw new FormatException($"Level '{name}' has no exit (G)");

            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var t = g.Get(x, y);
                    if (t == TileType.ArrowTrap)
                    {
                        int dir = !g.IsSolid(x - 1, y) && g.IsSolid(x + 1, y) ? -1 : (!g.IsSolid(x + 1, y) ? 1 : -1);
                        d.spawns.Add(new SpawnPoint("arrowtrap", new Vector2Int(x, y), dir));
                    }
                    else if (t == TileType.VentBlock)
                        d.spawns.Add(new SpawnPoint("flamevent", new Vector2Int(x, y), 0, (x * 3 + y) % 7));
                }
            if (lava.Count > 0) Caldera.LayLava(d, lava);
            if (water.Count > 0)
            {
                float tide = 0f;
                if (header.TryGetValue("tide", out var tv)) float.TryParse(tv, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out tide);
                WaterPools.FromMarks(d, water, basin, tide);
            }
            // "entrance: hidden" in the header: the player simply is there (waking up at home), no doorway is drawn
            bool hiddenEntrance = header.TryGetValue("entrance", out var entranceMode) && entranceMode.Trim() == "hidden";
            if (!hiddenEntrance) d.spawns.Insert(0, new SpawnPoint("door_entrance", d.entrance));
            // "exit: hidden": no way out is drawn (the last hall: the run ends where the Sunstone is taken or broken)
            bool hiddenExit = header.TryGetValue("exit", out var exitMode) && exitMode.Trim() == "hidden";
            if (!hiddenExit) d.spawns.Insert(hiddenEntrance ? 0 : 1, new SpawnPoint("door_exit", d.exit));
            // "mirror: yes": a hall of the Mirrormere - the world drawn here, and its reflection under the lake
            if (header.TryGetValue("mirror", out var mirrorMode) && mirrorMode.Trim() == "yes")
            {
                Mirrormere.FoldArena(d, header.TryGetValue("mirrorExit", out var mirrorExit) && mirrorExit.Trim() == "below");
                // "mirrorFace: sealed": its lake's face is hard as glass - the floor of both worlds (MirrorInfo.sealedFace)
                if (header.TryGetValue("mirrorFace", out var face) && face.Trim() == "sealed") d.grid.mirror.sealedFace = true;
                // a boss's hall: the fight is in one world at a time - the view leans into the player's (MirrorInfo.leanView)
                d.grid.mirror.leanView = header.TryGetValue("boss", out var hallBoss) && hallBoss.Trim().Length > 0;
            }
            // picture boards: "board3: grab @ 2.5, 3 | [right] + [jump]" - the board of the lesson of sign 3, its middle
            // that far (cells) from the sign's cell, and the buttons of each step it pictures (groups parted by ';');
            // "board6: frozen flip @ ..." turns it to face left
            foreach (var sp in d.spawns)
            {
                if (sp.id != "sign" || !header.TryGetValue("board" + sp.param, out var spec)) continue;
                var parts = spec.Split('|');
                var head = parts[0].Split('@');
                var words = head[0].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var b = new BoardSpec { art = words.Length > 0 ? words[0] : "", flip = Array.IndexOf(words, "flip") > 0, order = sp.param,
                                        at = new Vector2(sp.cell.x + 0.5f, sp.cell.y + 3f) };
                if (head.Length > 1)
                {
                    var xy = head[1].Split(',');
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    if (xy.Length == 2 && float.TryParse(xy[0].Trim(), System.Globalization.NumberStyles.Float, inv, out float dx)
                        && float.TryParse(xy[1].Trim(), System.Globalization.NumberStyles.Float, inv, out float dy))
                        b.at = new Vector2(sp.cell.x + 0.5f + dx, sp.cell.y + dy);
                }
                var groups = parts.Length > 1 ? parts[1].Split(';') : new string[0];
                b.keys = new string[groups.Length];
                for (int k = 0; k < groups.Length; k++) b.keys[k] = groups[k].Trim();
                d.boards.Add(b);
            }
            return d;
        }
    }
}
