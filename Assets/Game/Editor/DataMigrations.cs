using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The one way code changes data assets that already exist. The data assets (Data/*.asset, the prefabs' numbers)
    /// are the truth: ProjectBuilder writes a value only when it makes the asset, and a designer tunes it in the
    /// Inspector from then on. When a value must change for everyone's copy (a rebalance, a new area's offer, a new
    /// stage), add a step at the end of Steps with the next number: Build Everything runs every step newer than
    /// GameConfig.dataVersion once, in order, and records the last one. Never change or remove a step that has run -
    /// a new asset replays them all after its first values (ProjectBuilder), so the first values stay as they were
    /// too, and each later change is a step here.
    /// </summary>
    public static class DataMigrations
    {
        const string Data = "Assets/Game/Data/";

        static readonly (int version, string what, Action<GameConfig> run)[] Steps =
        {
            (2, "economy: veins rare, less treasure", Economy2),
            (3, "economy: a second turn of the screw", Economy3),
            (4, "economy: plenty to pick up, each piece worth little", Economy4),
            (5, "level shapes: twice as long, each area its own way; the Reaper later", Shapes5),
            (6, "the crab as wide as its picture (1.5): its claws no longer go into walls", CrabWidth6),
            (7, "the piranha as wide as its picture (1.25): its head and tail no longer go into walls", PiranhaWidth7),
            (8, "the jellyfish as wide as its picture (1): its bell no longer goes into walls", JellyWidth8),
            (9, "the Tomb King rests less between moves (0.8 s) and stands dazed for less (0.9 s)", TombKingPace9),
            (10, "the Tomb King's khopesh flies faster and less far (14 cells/s, 7 cells, 0.2 s at the turn); raging, the low one follows 0.5 s after", KhopeshPace10),
            (11, "the Stilled Hours: its three levels in the catalogue (not drawn for runs while its bosses are being made)", HoursLevels11),
            (12, "the Stilled Hours less one-sided: fewer sand wraiths (0.2), more moths and spiders (0.55), about three each of star orbs and pendulums a level", HoursMix12),
            (13, "the Stilled Hours: bridges of tick blocks over its gaps (0.9) in place of the still zones; with those gone, a little fewer pendulums (0.27); star orbs only where their (smaller) loop is open air (0.25): about three of each", TickBridges13),
            (14, "the Stilled Hours' bosses: the Hourless's hall after its third level, Aeon's (its late boss) at the end of the catalogue", HoursHalls14),
            (15, "the Stilled Hours finished: its own music, the Pocket Watch and the Hourglass Charm in the shop and featured in its shops, and drawn for runs", HoursDone15),
            (16, "the tutorial in the light: an area of its own (Area0_Tutorial) that looks like the Sunfall Cliffs - their rock, sky and sunlight - with the tutorial's old music, no gear handed out, never drawn for runs", TutorialLight16),
            (17, "pieces that did one thing in one place do more: the Magnet Charm pulls gold and gems to you (4 cells), the Truth Lens shows a leaflurk too, the Warding Scarab keeps off a mummy's wrappings and a leech, the Hourglass Charm keeps an echo away, the Heavy Boots stand in a gust and take half a blow, the Ice Pick holds on while hanging or climbing, the Pocket Watch warns of spear traps and flame vents, the Sand Striders cross snowdrifts, the Obsidian Boots walk on lava, the Beekeeper's Veil takes silk's slowing, the Moonsilk Veil keeps light off - their descriptions say so", WiderPieces17),
            (18, "the echo comes back 8 s after it is scattered (not 10); in the Hourglass Charm 16 s (no longer gone for good) - the charm says so", EchoReturn18),
            (19, "the Tempered Blade tempers the blade itself: no longer a piece worn in the hand (it took the hand from every other piece), always on once bought - its description says so", BladeTempered19),
            (20, "Wyrmgut: its three levels in the catalogue (not drawn for runs while its creatures and bosses are being made)", WyrmgutLevels20),
            (21, "Wyrmgut's creatures: tapeworms on its floors, egg flies and white blood cells under its roofs", WyrmgutCreatures21),
            (22, "Wyrmgut's two more creatures: macrophages on its floors beside the tapeworms, spurting veins on its walls", WyrmgutMore22),
            (23, "a spurting vein's jet is a burst (0.4 s), short enough to be jumped - it was out longer than a jump stays up", VeinBurst23),
            (24, "a spurting vein's jet a quicker squirt still (0.25 s): 0.4 s was still longer than a jump keeps the feet over it", VeinSquirt24),
            (25, "Wyrmgut in balance: fewer creatures on its floors (0.28; the macrophage 0.5 to the tapeworm's 1), more of its own traps (villi 0.5, spurting veins 0.25)", WyrmgutBalance25),
            (26, "Wyrmgut's creatures spread evenly: at least one in every room on the way, never more than two in a room, and fewer from the rooms' own markers (0.2) to keep the count", WyrmgutSpread26),
            (27, "Wyrmgut's boss: the Scolex's hall after its third level (still not drawn for runs)", WyrmgutBoss27),
            (28, "The Scolex's shed segments bite: a \"!\", then a lunge for 1", SegmentBite28),
            (29, "The Scolex: shed segments flung clear and drawn in front of her, up to 8 at once; she lies out 1.1 s after a lash (was 1.6)", ScolexTune29),
            (30, "The Scolex: shed segments flung higher (about 3.7 cells up, was 2); she lies out 0.8 s after a lash (was 1.1)", ScolexTune30),
            (31, "Wyrmgut's late boss: the Wyrmheart's chamber, at the end of the catalogue (still not drawn for runs)", WyrmgutLateBoss31),
            (32, "Wyrmgut's own music (it borrowed Sporegloom's)", WyrmgutMusic32),
            (33, "Wyrmgut's walls lit by glowing veins in place of torches (now and then; its boss halls along their floors)", WyrmgutLamps33),
            (34, "Wyrmgut is drawn for runs: its creatures, both bosses, its music and its Challenge banner are there", WyrmgutInRuns34),
            (35, "Every shop piece described in a few words: what it does, nothing more", ShortDescriptions35),
            (36, "Wyrmgut's two pieces in the shop, featured in its shops: the Wormskin Cloak and the Host Charm", WyrmgutOffers36),
            (37, "The Mirrormere, the Stilled Hours and Wyrmgut keep the rule: the lesser piece open, the stronger one a blueprint (Moonsilk Veil at Bera's, Pocket Watch at Oswin's, Wormskin Cloak at Tam's, 2 embers each)", StrongerPlans37),
        };

        /// <summary>The number of the newest step.</summary>
        public static int Latest => Steps[Steps.Length - 1].version;

        /// <summary>Runs every step newer than cfg.dataVersion, in order.</summary>
        public static void Run(GameConfig cfg)
        {
            foreach (var (version, what, run) in Steps)
            {
                if (cfg.dataVersion >= version) continue;
                run(cfg);
                cfg.dataVersion = version;
                EditorUtility.SetDirty(cfg);
                Debug.Log($"[Data] step {version}: {what}");
            }
        }

        static readonly string[] FirstAreas = { "Area1_Mossroot", "Area2_Emberdeep", "Area3_Vault", "Area4_Sunfall", "Area5_Frost", "Area6_Sporegloom", "Area7_Gearworks" };

        static void Areas(string[] files, Action<string, AreaConfig> change)
        {
            foreach (var file in files)
            {
                var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + file + ".asset");
                if (a == null) continue;
                change(file, a);
                EditorUtility.SetDirty(a);
            }
        }

        // The economy (version 2). Levels grew to twice the length and gained a mass of solid rock, and with them the
        // gold: a level held several thousand in plain sight while a bomb bag costs 350. Now gold pieces are worth half
        // (see the pickups), veins are rare - a seam in the rock is a find, not wallpaper - and less treasure lies
        // about. Prices stay as they were. Aim: about 1000 gold in a level for someone who takes everything.
        static void Economy2(GameConfig cfg)
        {
            Areas(FirstAreas, (file, a) =>
            {
                a.goldVeinChance *= 0.12f;
                a.gemVeinChance *= 0.1f;
                a.treasureChancePath *= 0.55f;
                a.treasureChanceSide *= 0.65f;
            });
            cfg.heartstoneBonusGold = 2000;
        }

        // a second turn of the screw after measuring: 1800 a level was still too much
        static void Economy3(GameConfig cfg)
        {
            Areas(FirstAreas, (file, a) =>
            {
                a.goldVeinChance *= 0.55f;
                a.gemVeinChance *= 0.55f;
                a.treasureChancePath *= 0.7f;
                a.treasureChanceSide *= 0.7f;
            });
        }

        // Picking things up is the fun, so there is plenty to pick up again - it is each piece that is worth little
        // (nugget 10, chunk 30, gem 100, idol 400). Treasure lies about as it used to, veins are a common sight (though
        // not the wallpaper they had become), and most kills pay.
        static void Economy4(GameConfig cfg)
        {
            Areas(FirstAreas, (file, a) =>
            {
                bool rich = file == "Area2_Emberdeep" || file == "Area7_Gearworks";              // the mines and the works: more gold in the rock
                bool gems = file == "Area2_Emberdeep" || file == "Area5_Frost" || file == "Area6_Sporegloom";
                a.goldVeinChance = rich ? 0.019f : 0.015f;
                a.gemVeinChance = gems ? 0.003f : 0.002f;
                a.treasureChancePath = 0.35f;
                a.treasureChanceSide = 0.7f;
            });
        }

        // Level shapes: every level is about twice as long as the first 4x4 maps, larger grids of which only the path
        // and its branches are rooms, and each area leads its own way - down, up, or across. (An area made after this
        // is made in its shape: AreaConfig.layoutVersion 4.)
        // The crab (version 6): its picture is 24 px - a tile and a half - but its body was a tile, so a quarter tile of
        // claw went into the wall it walked up to. Its body is now as wide as the picture.
        static void CrabWidth6(GameConfig cfg)
        {
            const string path = "Assets/Game/Prefabs/Enemies/Crab.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            var crab = root.GetComponent<Crab>();
            if (crab != null && crab.size.x < 1.5f) { crab.size.x = 1.5f; PrefabUtility.SaveAsPrefabAsset(root, path); }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // The piranha (version 7): its picture is 20 px - a tile and a quarter - but its body was three quarters of a
        // tile, so its head or tail went a quarter tile into the rock it swam up to. Its body is as wide as the picture.
        static void PiranhaWidth7(GameConfig cfg)
        {
            const string path = "Assets/Game/Prefabs/Enemies/Piranha.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            var fish = root.GetComponent<Piranha>();
            if (fish != null && fish.size.x < 1.25f) { fish.size.x = 1.25f; PrefabUtility.SaveAsPrefabAsset(root, path); }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // The jellyfish (version 8): its bell is 15 px across in a 16 px picture - a tile - but its body was 0.7 of a
        // tile, so the bell went a sixth of a tile into the rock it drifted against. Its body is as wide as the picture.
        static void JellyWidth8(GameConfig cfg)
        {
            const string path = "Assets/Game/Prefabs/Enemies/Jelly.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            var jelly = root.GetComponent<Jelly>();
            if (jelly != null && jelly.size.x < 1f) { jelly.size.x = 1f; PrefabUtility.SaveAsPrefabAsset(root, path); }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // The Tomb King (version 9): his fight had too much waiting in it - 1.2 s of rest after every move and 1.5 s
        // dazed after each burst. Only the values still as they were are changed (one set in the Inspector stays).
        static void TombKingPace9(GameConfig cfg)
        {
            const string path = "Assets/Game/Prefabs/Enemies/TombKing.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            var k = root.GetComponent<TombKing>();
            bool changed = false;
            if (k != null && Mathf.Approximately(k.restTime, 1.2f)) { k.restTime = 0.8f; changed = true; }
            if (k != null && Mathf.Approximately(k.dazedTime, 1.5f)) { k.dazedTime = 0.9f; changed = true; }
            if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // The Tomb King's khopesh (version 10): he stood waiting for it about 2.5 s a throw - time to dash behind him
        // and strike at will. Now it flies 14 cells/s, 7 cells out, 0.2 s at the turn (about 1.2 s a throw; he throws
        // one each way now, so behind him is no shelter either), and raging the low one follows 0.5 s after the high
        // one. Only the values still as they were are changed (one set in the Inspector stays).
        static void KhopeshPace10(GameConfig cfg)
        {
            void Change<T>(string path, System.Func<T, bool> change) where T : Component
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
                var root = PrefabUtility.LoadPrefabContents(path);
                var c = root.GetComponent<T>();
                if (c != null && change(c)) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
            Change<Khopesh>("Assets/Game/Prefabs/Enemies/Khopesh.prefab", k =>
            {
                bool changed = false;
                if (Mathf.Approximately(k.speed, 11f)) { k.speed = 14f; changed = true; }
                if (Mathf.Approximately(k.reach, 12f)) { k.reach = 7f; changed = true; }
                if (Mathf.Approximately(k.turnTime, 0.35f)) { k.turnTime = 0.2f; changed = true; }
                return changed;
            });
            Change<TombKing>("Assets/Game/Prefabs/Enemies/TombKing.prefab", k =>
            {
                if (!Mathf.Approximately(k.pairDelay, 0.8f)) return false;
                k.pairDelay = 0.5f; return true;
            });
        }

        // The Stilled Hours (version 11): its three levels, written at the end of the catalogue (the stages of saved runs
        // keep their numbers). The area is not drawn for runs until its bosses are there (AreaConfig.inRuns).
        static void HoursLevels11(GameConfig cfg)
        {
            var hours = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area15_Hours.asset");
            if (hours != null) AddHoursLevels(cfg, hours);
        }

        // The Stilled Hours (version 12): a level was some seventeen sand wraiths and little else. Each value moves only if it
        // is still the old one.
        static void HoursMix12(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area15_Hours.asset");
            if (a == null) return;
            if (Mathf.Approximately(a.groundEnemyChance, 0.45f)) a.groundEnemyChance = 0.2f;
            if (Mathf.Approximately(a.ceilingEnemyChance, 0.35f)) a.ceilingEnemyChance = 0.55f;
            if (Mathf.Approximately(a.starOrbChance, 0.03f)) a.starOrbChance = 0.22f;
            if (Mathf.Approximately(a.pendulumChance, 0.05f)) a.pendulumChance = 0.35f;
            EditorUtility.SetDirty(a);
        }

        // The Stilled Hours (version 13): the still zones gave way to bridges of tick blocks. Each value moves only if it
        // is still the old one.
        static void TickBridges13(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area15_Hours.asset");
            if (a == null) return;
            if (a.tickBridgeChance <= 0f) a.tickBridgeChance = 0.9f;
            if (Mathf.Approximately(a.pendulumChance, 0.35f)) a.pendulumChance = 0.27f;
            if (Mathf.Approximately(a.starOrbChance, 0.22f)) a.starOrbChance = 0.25f;
            EditorUtility.SetDirty(a);
        }

        /// <summary>The Stilled Hours in the catalogue, whatever of it is not there yet: its three levels (at the end), the
        /// Hourless's hall after the third, and Aeon's hall (its late boss) at the end.</summary>
        public static void AddHoursLevels(GameConfig cfg, AreaConfig hours)
        {
            if (cfg.stages == null || hours == null) return;
            var list = new System.Collections.Generic.List<StageDef>(cfg.stages);
            if (!list.Exists(st => st != null && st.area == hours && st.kind == LevelKind.Area))
            {
                int blocks = 1; AreaConfig prev = null;
                foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && !st.lateBoss && st.area != prev) { blocks++; prev = st.area; }
                for (int lv = 1; lv <= 3; lv++) list.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = hours, levelNumber = lv });
            }
            var early = AssetDatabase.LoadAssetAtPath<TextAsset>(Data + "Levels/Boss_Hours.txt");
            var late = AssetDatabase.LoadAssetAtPath<TextAsset>(Data + "Levels/Boss_Aeon.txt");
            if (early != null && !list.Exists(st => st != null && st.area == hours && st.kind == LevelKind.Boss && !st.lateBoss))
            {
                int last = list.FindLastIndex(st => st != null && st.area == hours && st.kind == LevelKind.Area);
                string block = last >= 0 ? list[last].displayName.Split('-')[0] : "?";
                list.Insert(last + 1, new StageDef { displayName = $"{block}-4", kind = LevelKind.Boss, area = hours, levelNumber = 4, handcrafted = early });
            }
            if (late != null && !list.Exists(st => st != null && st.area == hours && st.kind == LevelKind.Boss && st.lateBoss))
                list.Add(new StageDef { displayName = "", kind = LevelKind.Boss, area = hours, levelNumber = 4, lateBoss = true, handcrafted = late });
            if (list.Count == cfg.stages.Length) return;
            cfg.stages = list.ToArray();
            EditorUtility.SetDirty(cfg);
        }

        // Wyrmgut (version 20): its three levels, written at the end of the catalogue (the stages of saved runs keep their
        // numbers). The area is not drawn for runs until its creatures and bosses are there (AreaConfig.inRuns).
        static void WyrmgutLevels20(GameConfig cfg)
        {
            var gut = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (gut != null) AddWyrmgutLevels(cfg, gut);
        }

        // Wyrmgut (version 21): its creatures, in the numbers of the other areas - the tapeworm where a snake would be, the
        // egg fly and the white blood cell where a spider and a bat would be. Only into a table still empty.
        static void WyrmgutCreatures21(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (a == null) return;
            if (a.groundEnemies == null || a.groundEnemies.Length == 0)
            {
                a.groundEnemies = new[] { new WeightedId(Gut.TapewormId, 1f) };
                a.groundEnemyChance = 0.45f;
            }
            if (a.ceilingEnemies == null || a.ceilingEnemies.Length == 0)
            {
                a.ceilingEnemies = new[] { new WeightedId(Gut.FlyId, 1f), new WeightedId(Gut.CellId, 1f) };
                a.ceilingEnemyChance = 0.4f;
            }
            if (a.extraEnemiesPerRoom <= 0f) a.extraEnemiesPerRoom = 0.25f;
            EditorUtility.SetDirty(a);
        }

        // Wyrmgut (version 22): the macrophage joins the tapeworm on the floors (half its weight: fewer, tougher), and spurting
        // veins grow on the walls. Each only if not there yet.
        static void WyrmgutMore22(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (a == null) return;
            if (a.groundEnemies != null && !a.groundEnemies.Any(w => w.id == Gut.MacrophageId))
                a.groundEnemies = a.groundEnemies.Concat(new[] { new WeightedId(Gut.MacrophageId, 0.6f) }).ToArray();
            if (a.veinChance <= 0f) a.veinChance = 0.08f;
            EditorUtility.SetDirty(a);
        }

        // The spurting vein (version 23): its jet was out 0.7 s, longer than a jump keeps the player off the floor - no
        // dodging it. Now a burst. Only if it is still the old value.
        static void VeinBurst23(GameConfig cfg)
        {
            const string path = "Assets/Game/Prefabs/Enemies/SpurtVein.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            var v = root.GetComponent<SpurtVein>();
            if (v != null && Mathf.Approximately(v.spurtTime, 0.7f)) { v.spurtTime = 0.4f; PrefabUtility.SaveAsPrefabAsset(root, path); }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // The spurting vein (version 24): a jump keeps the feet over the jet only a part of its rise and fall; 0.25 s it can
        // be jumped. Only if it is still the old value.
        static void VeinSquirt24(GameConfig cfg)
        {
            const string path = "Assets/Game/Prefabs/Enemies/SpurtVein.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            var v = root.GetComponent<SpurtVein>();
            if (v != null && Mathf.Approximately(v.spurtTime, 0.4f)) { v.spurtTime = 0.25f; PrefabUtility.SaveAsPrefabAsset(root, path); }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Wyrmgut (version 25): a level was some fourteen tapeworms and eight macrophages on its floors, and hardly a trap of
        // its own (under one villi carpet, under one vein). Fewer on the floors, more traps. Each value only if still the old one.
        static void WyrmgutBalance25(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (a == null) return;
            if (Mathf.Approximately(a.groundEnemyChance, 0.45f)) a.groundEnemyChance = 0.28f;
            if (a.groundEnemies != null)
                foreach (var w in a.groundEnemies) if (w.id == Gut.MacrophageId && Mathf.Approximately(w.weight, 0.6f)) w.weight = 0.5f;
            if (Mathf.Approximately(a.villiChance, 0.18f)) a.villiChance = 0.5f;
            if (Mathf.Approximately(a.veinChance, 0.08f)) a.veinChance = 0.25f;
            EditorUtility.SetDirty(a);
        }

        // Wyrmgut (version 26): half the rooms on the way were empty and a few held three or four. Each value only if not set yet.
        static void WyrmgutSpread26(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (a == null) return;
            if (a.minCreaturesPerPathRoom == 0) a.minCreaturesPerPathRoom = 1;
            if (a.maxCreaturesPerRoom == 0) a.maxCreaturesPerRoom = 2;
            if (Mathf.Approximately(a.groundEnemyChance, 0.28f)) a.groundEnemyChance = 0.2f;
            EditorUtility.SetDirty(a);
        }

        /// <summary>Every shop piece's words (version 35): its id, what it said before, and the few words it says now. A shop
        /// made afresh is written with the new words (ProjectBuilder's Offer).</summary>
        public static readonly (string id, string was, string now)[] ShopTexts =
        {
            ("bombs", "+3 bombs", "+3 bombs"),
            ("ropes", "+3 ropes", "+3 ropes"),
            ("heart", "+3 health", "+3 health"),
            ("springboots", "jump about 40% higher", "jump higher"),
            ("ironwhip", "your blade itself is tempered: 2 damage, and it reaches further", "blade: 2 damage, longer reach"),
            ("compass", "points to the exit", "points to the exit"),
            ("blastpowder", "bigger bomb blasts", "bigger bomb blasts"),
            ("iceboots", "spiked soles: no sliding on ice", "no sliding on ice"),
            ("warmcoat", "snowballs only slow you instead of freezing you", "snowballs can't freeze you"),
            ("sporemask", "spore clouds cannot make you dizzy", "spores can't daze you"),
            ("lantern", "your light reaches much further in the dark", "light reaches further"),
            ("heavyboots", "iron soles: conveyor belts cannot carry you, a gust cannot push you on your feet, a blow throws you half as far", "belts, gusts and blows barely move you"),
            ("magnetcharm", "pulls gold and gems to you, and an iron shield aside: your blade cuts through a sentry's guard", "pulls in gold; cuts through shields"),
            ("vigor", "+1 heart for this climb", "+1 max health this climb"),
            ("lampoil", "the Reaper comes 2 minutes later", "reaper comes 2 min later"),
            ("heart3", "+5 health", "+5 health"),
            ("heartfull", "back to full health", "full health"),
            ("sandstriders", "wide woven soles: quicksand holds like stone, and a snowdrift does not slow you", "walk on quicksand and snow"),
            ("wardscarab", "nothing takes hold of you: a mummy cannot take your gold or pull you in, a leech cannot latch on", "nothing can grab you"),
            ("dampener", "the shards of a bursting crystal pass through you", "crystal shards pass through you"),
            ("truthlens", "a mimic in disguise shows red, and a leaflurk hidden in the leaves shows plainly", "reveals mimics and leaflurks"),
            ("pebblepouch", "carry 10 more pebbles for the slingshot", "carry 10 more pebbles"),
            ("paper", "a clean sheet and a stick of charcoal: for copying down what cannot be carried away", "copy down signs and murals"),
            ("map", "yours for good. Hold the map button to unfold it: it draws each level as you walk it", "kept for good. Maps each level"),
            ("hobnailboots", "iron-studded soles: a stomp does 2 damage", "stomps deal 2 damage"),
            ("ironcap", "what falls on your head does 1 less damage", "falling things hurt 1 less"),
            ("softsoles", "a fall must be 12 tiles to hurt you, not 9", "safe falls up to 12 tiles"),
            ("spyglass", "look up or down twice as far", "look twice as far"),
            ("lostletter", "yours for good. A level that holds a caged villager tells you so, and your map marks the cage", "kept for good. Finds caged villagers"),
            ("flares", "three flares to throw: each burns red for half a minute and lights the dark", "3 flares to light the dark"),
            ("pebbles", "+5 pebbles for the slingshot", "+5 pebbles"),
            ("wisp", "once, a death is turned away: you rise with 5 health", "survive one death with 5 health"),
            ("mendingcharm", "1 health back at the start of every level", "+1 health each level"),
            ("antidote", "webs do not hold you, and venom does 1 less damage", "webs don't hold; venom hurts 1 less"),
            ("grapplinghook", "ropes fly 3 tiles higher and hang 3 tiles longer", "ropes fly 3 tiles higher"),
            ("climbgloves", "climb ladders and ropes half as fast again", "climb faster"),
            ("firecloak", "flame vents, lava vents and burning ground do not hurt you", "vents and fire don't hurt"),
            ("flippers", "webbed fins: you swim much faster", "swim faster"),
            ("divinghelm", "a brass helm: your breath lasts three times as long under water", "breath lasts 3x longer"),
            ("briargloves", "thick hide: brambles do nothing, a snapjaw bites 1 less", "thorns don't hurt; bites hurt less"),
            ("vinegrip", "vines are caught from further off and swing higher", "catch vines further, swing higher"),
            ("beekeeperveil", "honey and silk cannot slow you, and a glob of honey does you no harm", "honey and silk can't slow you"),
            ("combhooks", "climb the honey walls faster and leap further off them", "climb honey walls faster"),
            ("icepick", "no gust moves you - on your feet, hanging from an edge or climbing", "wind can't push you"),
            ("sparkwrench", "Tinkers leave your switches alone", "tinkers leave your switches alone"),
            ("minerspick", "used, not worn: one blow breaks a cell of any rock in front, above or below; 1 damage", "use it: break any rock"),
            ("obsidianboots", "soles of volcanic glass: you walk on lava as on stone", "walk on lava"),
            ("frostflask", "two flasks to throw: into lava, each freezes a bridge three cells wide for 8 seconds", "2 flasks: freeze lava into a bridge"),
            ("moonsilkveil", "light cannot hurt you: the waves of the moon lamps, a glint's beam, a lens's beam", "light beams can't hurt you"),
            ("quicksilverlens", "the world on the other side of the Mirrormere's lake shows faintly over this one", "see the other side of the lake"),
            ("willowflute", "yours for good. Play it from the bag; the singing crystals answer it", "kept for good. Crystals answer it"),
            ("pocketwatch", "what goes by the clock warns twice as long: tick blocks blink, spear tips show, flame vents sputter", "timed traps warn twice as long"),
            ("hourglasscharm", "a sand wraith struck down stays down, and a scattered echo takes twice as long to come back", "wraiths and echoes stay down longer"),
        };

        // The shop's pieces (version 35): long descriptions nobody reads, cut to what each does. Each only if it still says
        // what it said.
        static void ShortDescriptions35(GameConfig cfg)
        {
            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(Data + "ShopConfig.asset");
            if (shop == null) return;
            foreach (var o in shop.offers)
            {
                if (o == null) continue;
                foreach (var t in ShopTexts) if (o.id == t.id && o.description == t.was) o.description = t.now;
            }
            EditorUtility.SetDirty(shop);
        }

        // Wyrmgut (version 33): glowing veins on its walls where another area hangs a torch (it had none). Each only if not set.
        static void WyrmgutLamps33(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (a == null) return;
            if (a.torchBracket == null) a.torchBracket = ArtGenerator.S("Sprites/Props/veinlamp");
            if (a.torchFlames == null || a.torchFlames.Length == 0)
                a.torchFlames = new[] { ArtGenerator.S("Sprites/Props/veinlamp_glow_0"), ArtGenerator.S("Sprites/Props/veinlamp_glow_1"), ArtGenerator.S("Sprites/Props/veinlamp_glow_2") };
            if (Mathf.Approximately(a.torchFps, 9f)) a.torchFps = 3f;
            if (a.torchChance <= 0f) a.torchChance = 0.04f;
            EditorUtility.SetDirty(a);
        }

        // Wyrmgut (version 34): finished - drawn for runs like the other areas.
        static void WyrmgutInRuns34(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (a == null) return;
            a.inRuns = true;
            EditorUtility.SetDirty(a);
        }

        // Wyrmgut (version 32): its own tune, in place of Sporegloom's it borrowed. Only if it is still the borrowed one.
        static void WyrmgutMusic32(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (a == null || a.musicId != "sporegloom") return;
            a.musicId = "wyrmgut";
            EditorUtility.SetDirty(a);
        }

        // Wyrmgut (version 31): its late boss, the Wyrmheart, in its chamber at the end of the catalogue.
        static void WyrmgutLateBoss31(GameConfig cfg)
        {
            var gut = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (gut != null) AddWyrmgutLevels(cfg, gut);
        }

        // Wyrmgut (version 27): its boss, the Scolex, in her hall after the third level.
        static void WyrmgutBoss27(GameConfig cfg)
        {
            var gut = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (gut != null) AddWyrmgutLevels(cfg, gut);
        }

        // The Scolex's shed segments (version 28): harmless at first, now they bite (1) after their tell. Only if still 0.
        static void SegmentBite28(GameConfig cfg)
        {
            const string path = "Assets/Game/Prefabs/Enemies/Proglottid.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            var s = root.GetComponent<Proglottid>();
            if (s != null && s.contactDamage == 0) { s.contactDamage = 1; PrefabUtility.SaveAsPrefabAsset(root, path); }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // The Scolex (version 29): her shed segments are drawn in front of her (they were hidden under her body), up to 8 of
        // them at once (4); she lies out after a lash 1.1 s (1.6). Each only if still the old value.
        static void ScolexTune29(GameConfig cfg)
        {
            const string seg = "Assets/Game/Prefabs/Enemies/Proglottid.prefab", boss = "Assets/Game/Prefabs/Enemies/Scolex.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(seg) != null)
            {
                var root = PrefabUtility.LoadPrefabContents(seg);
                var r = root.GetComponentInChildren<SpriteRenderer>();
                if (r != null && r.sortingOrder == 14) { r.sortingOrder = 16; PrefabUtility.SaveAsPrefabAsset(root, seg); }
                PrefabUtility.UnloadPrefabContents(root);
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(boss) != null)
            {
                var root = PrefabUtility.LoadPrefabContents(boss);
                var s = root.GetComponent<Scolex>();
                bool changed = false;
                if (s != null && Mathf.Approximately(s.spentTime, 1.6f)) { s.spentTime = 1.1f; changed = true; }
                if (s != null && s.maxSegments == 4) { s.maxSegments = 8; changed = true; }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, boss);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The Scolex (version 30): her shed segments flung higher, so they are seen against the hall; she lies out after a
        // lash 0.8 s. Each only if still the old value.
        static void ScolexTune30(GameConfig cfg)
        {
            const string boss = "Assets/Game/Prefabs/Enemies/Scolex.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(boss) == null) return;
            var root = PrefabUtility.LoadPrefabContents(boss);
            var s = root.GetComponent<Scolex>();
            bool changed = false;
            if (s != null && Mathf.Approximately(s.spentTime, 1.1f)) { s.spentTime = 0.8f; changed = true; }
            if (s != null && Mathf.Approximately(s.shedFling.y, 10f)) { s.shedFling.y = 15f; changed = true; }
            if (changed) PrefabUtility.SaveAsPrefabAsset(root, boss);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Wyrmgut in the catalogue, whatever of it is not there yet: its three levels (at the end), the
        /// Scolex's hall after the third, and the Wyrmheart's chamber (its late boss) at the end.</summary>
        public static void AddWyrmgutLevels(GameConfig cfg, AreaConfig gut)
        {
            if (cfg.stages == null || gut == null) return;
            var list = new System.Collections.Generic.List<StageDef>(cfg.stages);
            if (!list.Exists(st => st != null && st.area == gut && st.kind == LevelKind.Area))
            {
                int blocks = 1; AreaConfig prev = null;
                foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && !st.lateBoss && st.area != prev) { blocks++; prev = st.area; }
                for (int lv = 1; lv <= 3; lv++) list.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = gut, levelNumber = lv });
            }
            var hall = AssetDatabase.LoadAssetAtPath<TextAsset>(Data + "Levels/Boss_Wyrmgut.txt");
            if (hall != null && !list.Exists(st => st != null && st.area == gut && st.kind == LevelKind.Boss && !st.lateBoss))
            {
                int last = list.FindLastIndex(st => st != null && st.area == gut && st.kind == LevelKind.Area);
                string block = last >= 0 ? list[last].displayName.Split('-')[0] : "?";
                list.Insert(last + 1, new StageDef { displayName = $"{block}-4", kind = LevelKind.Boss, area = gut, levelNumber = 4, handcrafted = hall });
            }
            var late = AssetDatabase.LoadAssetAtPath<TextAsset>(Data + "Levels/Boss_Wyrmheart.txt");
            if (late != null && !list.Exists(st => st != null && st.area == gut && st.kind == LevelKind.Boss && st.lateBoss))
                list.Add(new StageDef { displayName = "", kind = LevelKind.Boss, area = gut, levelNumber = 4, lateBoss = true, handcrafted = late });
            if (list.Count == cfg.stages.Length) return;
            cfg.stages = list.ToArray();
            EditorUtility.SetDirty(cfg);
        }

        // The rule of each area's pair (version 37): the lesser piece open from the start, the stronger one a blueprint at a
        // villager's. The Mirrormere, the Stilled Hours and Wyrmgut had both open. Each only if not there yet.
        static void StrongerPlans37(GameConfig cfg)
        {
            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(Data + "ShopConfig.asset");
            if (shop != null)
            {
                foreach (var id in new[] { "moonsilkveil", "pocketwatch", "wormskincloak" })
                {
                    var o = shop.offers.Find(x => x != null && x.id == id);
                    if (o != null && o.blueprintPrice <= 0) o.blueprintPrice = 2;
                }
                EditorUtility.SetDirty(shop);
            }
            var vc = AssetDatabase.LoadAssetAtPath<VillagerCatalog>("Assets/Game/Resources/" + VillagerCatalog.ResourceName + ".asset");
            if (vc == null || vc.villagers == null) return;
            foreach (var (who, ware) in new[] { ("roper", "wormskincloak"), ("lamplighter", "moonsilkveil"), ("mapper", "pocketwatch") })
            {
                var v = System.Array.Find(vc.villagers, x => x != null && x.id == who);
                if (v == null || (v.wares != null && System.Array.IndexOf(v.wares, ware) >= 0)) continue;
                var w = new System.Collections.Generic.List<string>(v.wares ?? new string[0]);
                // (before the key wares - the Lost Letter stays last on Oswin's list)
                int at = w.FindIndex(Villagers.IsKeyWare);
                if (at < 0) w.Add(ware); else w.Insert(at, ware);
                v.wares = w.ToArray();
            }
            EditorUtility.SetDirty(vc);
        }

        /// <summary>Wyrmgut's two pieces in the shop: the Wormskin Cloak (worms leave you alone), the Host Charm (blood cells
        /// ignore you).</summary>
        public static ShopOffer[] WyrmgutOffers() => new[]
        {
            new ShopOffer { id = "wormskincloak", displayName = "Wormskin Cloak", price = 600, isUpgrade = true, slot = "body",
                description = "worms leave you alone", modifiers = new StatModifiers { wormWard = 1f } },
            new ShopOffer { id = "hostcharm", displayName = "Host Charm", price = 550, isUpgrade = true, slot = "charm",
                description = "blood cells ignore you", modifiers = new StatModifiers { cellWard = 1f } },
        };

        // Wyrmgut (version 36): its two pieces in the shop (each with its icon), featured in its shops. Each only if not there yet.
        static void WyrmgutOffers36(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area16_Wyrmgut.asset");
            if (a != null && (a.shopFeatured == null || a.shopFeatured.Length == 0))
            {
                a.shopFeatured = new[] { "wormskincloak", "hostcharm" };
                EditorUtility.SetDirty(a);
            }
            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(Data + "ShopConfig.asset");
            if (shop == null) return;
            foreach (var o in WyrmgutOffers())
            {
                if (shop.offers.Exists(x => x != null && x.id == o.id)) continue;
                o.icon = AssetDatabase.LoadAllAssetsAtPath("Assets/Game/Art/Sprites/Items/" + o.id + ".png").OfType<Sprite>().FirstOrDefault();
                shop.offers.Add(o);
            }
            EditorUtility.SetDirty(shop);
        }

        /// <summary>The Stilled Hours' two pieces in the shop: the Pocket Watch, the Hourglass Charm.</summary>
        public static ShopOffer[] HoursOffers() => new[]
        {
            new ShopOffer { id = "pocketwatch", displayName = "Pocket Watch", price = 500, isUpgrade = true, slot = "charm",
                description = "the tick blocks of the Stilled Hours blink twice as long before they go", modifiers = new StatModifiers { watchSense = 1f } },
            new ShopOffer { id = "hourglasscharm", displayName = "Hourglass Charm", price = 550, isUpgrade = true, slot = "charm",
                description = "a sand wraith struck down stays down", modifiers = new StatModifiers { sandBane = 1f } },
        };

        // The Tempered Blade (version 19): the blade itself, not a piece worn in the hand - slot-less upgrades are always
        // on (RunState.Wear), so the hand is free for the other pieces. Each value moves only if it is still the old one.
        static void BladeTempered19(GameConfig cfg)
        {
            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(Data + "ShopConfig.asset");
            if (shop == null) return;
            foreach (var o in shop.offers)
            {
                if (o == null || o.id != "ironwhip") continue;
                if (o.slot == "hand") o.slot = "";
                if (o.description == "blade deals 2 damage and reaches further") o.description = "your blade itself is tempered: 2 damage, and it reaches further";
            }
            EditorUtility.SetDirty(shop);
        }

        // The echo (version 18): scattered, it comes back after 8 s (10 before); the Hourglass Charm doubles that rather
        // than keeping it away for good, and says so. Each value moves only if it is still the old one.
        static void EchoReturn18(GameConfig cfg)
        {
            const string path = "Assets/Game/Prefabs/Enemies/Echo.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                var echo = root.GetComponent<Echo>();
                if (echo != null && Mathf.Approximately(echo.scatteredFor, 10f)) { echo.scatteredFor = 8f; PrefabUtility.SaveAsPrefabAsset(root, path); }
                PrefabUtility.UnloadPrefabContents(root);
            }
            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(Data + "ShopConfig.asset");
            if (shop == null) return;
            foreach (var o in shop.offers)
                if (o != null && o.id == "hourglasscharm" && o.description == "what is struck down stays down: a sand wraith, your echo")
                    o.description = "a sand wraith struck down stays down, and a scattered echo takes twice as long to come back";
            EditorUtility.SetDirty(shop);
        }

        // Narrow pieces made wider (version 17): each description moves only if it is still the old one; the Magnet
        // Charm gets its pull; the Waxmoth's silk is marked silk (the Beekeeper's Veil takes its slowing away).
        static void WiderPieces17(GameConfig cfg)
        {
            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(Data + "ShopConfig.asset");
            if (shop != null)
            {
                var texts = new (string id, string was, string now)[]
                {
                ("magnetcharm", "pulls shields aside: your blade cuts through a sentry's guard", "pulls gold and gems to you, and an iron shield aside: your blade cuts through a sentry's guard"),
                ("truthlens", "a mimic in disguise shows red", "a mimic in disguise shows red, and a leaflurk hidden in the leaves shows plainly"),
                ("wardscarab", "a mummy's grab cannot take your gold", "nothing takes hold of you: a mummy cannot take your gold or pull you in, a leech cannot latch on"),
                ("hourglasscharm", "a sand wraith struck down stays down", "what is struck down stays down: a sand wraith, your echo"),
                ("heavyboots", "iron soles: conveyor belts cannot carry you", "iron soles: conveyor belts cannot carry you, a gust cannot push you on your feet, a blow throws you half as far"),
                ("icepick", "no gust moves you while on your feet", "no gust moves you - on your feet, hanging from an edge or climbing"),
                ("pocketwatch", "the tick blocks of the Stilled Hours blink twice as long before they go", "what goes by the clock warns twice as long: tick blocks blink, spear tips show, flame vents sputter"),
                ("sandstriders", "wide woven soles: quicksand holds like stone", "wide woven soles: quicksand holds like stone, and a snowdrift does not slow you"),
                ("obsidianboots", "soles of volcanic glass: lava does 1 less damage", "soles of volcanic glass: you walk on lava as on stone"),
                ("beekeeperveil", "honey cannot slow you, and a glob of honey does you no harm", "honey and silk cannot slow you, and a glob of honey does you no harm"),
                ("moonsilkveil", "the waves of the moon lamps under the Mirrormere's lake do not hurt you", "light cannot hurt you: the waves of the moon lamps, a glint's beam, a lens's beam"),
                };
                foreach (var o in shop.offers)
                {
                    if (o == null) continue;
                    foreach (var t in texts) if (o.id == t.id && o.description == t.was) o.description = t.now;
                    if (o.id == "magnetcharm" && o.modifiers != null && o.modifiers.goldPull <= 0f) o.modifiers.goldPull = 4f;
                }
                EditorUtility.SetDirty(shop);
            }
            const string silkPath = "Assets/Game/Prefabs/Enemies/SilkShot.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(silkPath) != null)
            {
                var root = PrefabUtility.LoadPrefabContents(silkPath);
                var shot = root.GetComponent<BossShot>();
                if (shot != null && !shot.silk) { shot.silk = true; PrefabUtility.SaveAsPrefabAsset(root, silkPath); }
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The tutorial (version 16): out of the dark Mossroot into the light - an area of its own, made from the Sunfall
        // Cliffs as they are (rock, sky, light, motes), that keeps the tutorial's music and hands out no gear (the
        // Sunfall's glider chest), has no flying creatures of its own and is never drawn for runs.
        static void TutorialLight16(GameConfig cfg)
        {
            const string path = Data + "Area0_Tutorial.asset";
            var sun = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area4_Sunfall.asset");
            if (sun == null || cfg.tutorial == null) return;
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(path);
            if (a == null)
            {
                a = UnityEngine.Object.Instantiate(sun);
                a.displayName = "Tutorial";
                a.musicId = cfg.tutorial.area != null ? cfg.tutorial.area.musicId : "mossroot";
                a.grantGear = "";
                a.requiredGear = "";
                a.airEnemies = new WeightedId[0];
                a.airEnemiesPerLevel = 0;
                a.inRuns = false;
                AssetDatabase.CreateAsset(a, path);
            }
            cfg.tutorial.area = a;
            EditorUtility.SetDirty(cfg);
        }

        // The Stilled Hours (version 15): finished - its own music; its two pieces in the shop (each with its icon) and
        // featured in its shops; drawn for runs. Each value moves only if it is still the old one.
        static void HoursDone15(GameConfig cfg)
        {
            var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area15_Hours.asset");
            if (a != null)
            {
                if (a.musicId == "mirrormere") a.musicId = "hours";
                if (a.shopFeatured == null || a.shopFeatured.Length == 0) a.shopFeatured = new[] { "pocketwatch", "hourglasscharm" };
                a.inRuns = true;
                EditorUtility.SetDirty(a);
            }
            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(Data + "ShopConfig.asset");
            if (shop != null)
            {
                foreach (var o in HoursOffers())
                {
                    if (shop.offers.Exists(x => x != null && x.id == o.id)) continue;
                    o.icon = AssetDatabase.LoadAllAssetsAtPath("Assets/Game/Art/Sprites/Items/" + o.id + ".png").OfType<Sprite>().FirstOrDefault();
                    shop.offers.Add(o);
                }
                EditorUtility.SetDirty(shop);
            }
        }

        // The Stilled Hours (version 14): its bosses' halls - the Hourless's after its third level, Aeon's (the late boss)
        // at the end of the catalogue.
        static void HoursHalls14(GameConfig cfg)
        {
            var hours = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + "Area15_Hours.asset");
            if (hours != null) AddHoursLevels(cfg, hours);
        }

        static void Shapes5(GameConfig cfg)
        {
            void Shape(string file, int rx, int ry, bool acrossMap, float up, float side, float down, bool fromBottom)
            {
                var a = AssetDatabase.LoadAssetAtPath<AreaConfig>(Data + file + ".asset");
                if (a == null || a.layoutVersion >= 4) return;
                a.roomsX = rx; a.roomsY = ry;
                a.pathAcross = acrossMap; a.pathUp = up; a.pathSide = side; a.pathDown = down; a.pathStartBottom = fromBottom;
                a.branchDensity = 0.24f;        // (more branches, most of them false drops)
                a.layoutVersion = 4;
                EditorUtility.SetDirty(a);
            }
            Shape("Area1_Mossroot", 6, 9, false, 0f, 3f, 1f, false);        // a descent
            Shape("Area2_Emberdeep", 6, 9, false, 0f, 3f, 1f, false);       // a descent
            Shape("Area3_Vault", 6, 9, false, 0f, 3f, 1f, false);
            Shape("Area4_Sunfall", 6, 8, false, 2f, 3f, 0.3f, true);        // a climb
            Shape("Area5_Frost", 11, 5, true, 0.7f, 3f, 0.9f, false);       // across: long icy runs
            Shape("Area6_Sporegloom", 6, 9, false, 0f, 3f, 1f, false);      // a descent
            Shape("Area7_Gearworks", 11, 5, true, 1f, 3f, 1f, false);       // across, changing floors often
            // twice the level, twice the time before the Reaper comes
            cfg.pressureWarnTime = 540f; cfg.pressureSpawnTime = 600f;
        }
    }
}
