using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// Proves the data assets are the truth: makes one designer edit of each kind (as if in the Inspector), runs
    /// Build Everything, checks every edit is still there, then puts every value back as it was.
    /// Batch: -executeMethod Gloomdelve.EditorTools.DesignerEditTests.BatchRun
    /// </summary>
    public static class DesignerEditTests
    {
        const string D = "Assets/Game/Data/";
        const string P = "Assets/Game/Prefabs/";

        [MenuItem("Brindlemoor/Tests/Designer Edits Survive A Build")]
        public static void RunMenu() => Run();

        public static void BatchRun() => EditorApplication.Exit(Run() ? 0 : 1);

        /// <summary>One edit: what it is, how to make it (returns the undo), and how to tell it is still there.</summary>
        class Edit { public string what; public Func<Action> make; public Func<bool> holds; public Action undo; }

        static T A<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);

        /// <summary>Changes one component of a prefab asset and saves it, as the Inspector would.</summary>
        static void EditPrefab<T>(string path, Action<T> change) where T : Component
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { change(root.GetComponentInChildren<T>(true)); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static T Read<T>(string path) where T : Component => A<GameObject>(path).GetComponentInChildren<T>(true);

        static void Dirty(UnityEngine.Object o) { EditorUtility.SetDirty(o); AssetDatabase.SaveAssets(); }

        public static bool Run()
        {
            var edits = new List<Edit>
            {
                new Edit { what = "an area's number (Sandsunk quicksand chance)", make = () =>
                {
                    var a = A<AreaConfig>(D + "Area8_Sandsunk.asset"); float was = a.quicksandChance;
                    a.quicksandChance = was + 0.07f; Dirty(a);
                    return () => { var b = A<AreaConfig>(D + "Area8_Sandsunk.asset"); b.quicksandChance = was; Dirty(b); };
                }, holds = () => Mathf.Approximately(A<AreaConfig>(D + "Area8_Sandsunk.asset").quicksandChance, 0.55f + 0.07f) },

                new Edit { what = "an area's colour (Sandsunk ambient light)", make = () =>
                {
                    var a = A<AreaConfig>(D + "Area8_Sandsunk.asset"); var was = a.ambientColor;
                    a.ambientColor = new Color(0.5f, 0.25f, 0.75f); Dirty(a);
                    return () => { var b = A<AreaConfig>(D + "Area8_Sandsunk.asset"); b.ambientColor = was; Dirty(b); };
                }, holds = () => A<AreaConfig>(D + "Area8_Sandsunk.asset").ambientColor == new Color(0.5f, 0.25f, 0.75f) },

                new Edit { what = "an area's list (Geode items)", make = () =>
                {
                    var a = A<AreaConfig>(D + "Area9_Geode.asset"); var was = a.items;
                    a.items = new[] { new WeightedId("rock", 5f) }; Dirty(a);
                    return () => { var b = A<AreaConfig>(D + "Area9_Geode.asset"); b.items = was; Dirty(b); };
                }, holds = () => { var i = A<AreaConfig>(D + "Area9_Geode.asset").items; return i.Length == 1 && i[0].id == "rock" && i[0].weight == 5f; } },

                new Edit { what = "a stage's hall (Frostdeep's two boss halls swapped)", make = () =>
                {
                    var cfg = A<GameConfig>(D + "GameConfig.asset");
                    var st = cfg.stages.Where(s => s.area != null && s.area.displayName == "Frostdeep Hollows" && s.kind == LevelKind.Boss).ToArray();
                    TextAsset early = st.First(s => !s.lateBoss).handcrafted, late = st.First(s => s.lateBoss).handcrafted;
                    st.First(s => !s.lateBoss).handcrafted = late; st.First(s => s.lateBoss).handcrafted = early; Dirty(cfg);
                    return () =>
                    {
                        var c = A<GameConfig>(D + "GameConfig.asset");
                        foreach (var s in c.stages) if (s.area != null && s.area.displayName == "Frostdeep Hollows" && s.kind == LevelKind.Boss) s.handcrafted = s.lateBoss ? late : early;
                        Dirty(c);
                    };
                }, holds = () => A<GameConfig>(D + "GameConfig.asset").stages.First(s => s.area != null && s.area.displayName == "Frostdeep Hollows" && s.kind == LevelKind.Boss && !s.lateBoss).handcrafted.name == "Boss_Frost" },

                new Edit { what = "a shop price (Bomb Bag)", make = () =>
                {
                    var shop = A<ShopConfig>(D + "ShopConfig.asset"); int was = shop.Find("bombs").price;
                    shop.Find("bombs").price = was + 11; Dirty(shop);
                    return () => { var s = A<ShopConfig>(D + "ShopConfig.asset"); s.Find("bombs").price = was; Dirty(s); };
                }, holds = () => A<ShopConfig>(D + "ShopConfig.asset").Find("bombs").price == 361 },

                new Edit { what = "a shop text (Ice Pick description)", make = () =>
                {
                    var shop = A<ShopConfig>(D + "ShopConfig.asset"); string was = shop.Find("icepick").description;
                    shop.Find("icepick").description = "a designer's text"; Dirty(shop);
                    return () => { var s = A<ShopConfig>(D + "ShopConfig.asset"); s.Find("icepick").description = was; Dirty(s); };
                }, holds = () => A<ShopConfig>(D + "ShopConfig.asset").Find("icepick").description == "a designer's text" },

                new Edit { what = "an offer taken out of the shop (Compass)", make = () =>
                {
                    var shop = A<ShopConfig>(D + "ShopConfig.asset"); int at = shop.offers.FindIndex(o => o.id == "compass"); var was = shop.offers[at];
                    shop.offers.RemoveAt(at); Dirty(shop);
                    return () => { var s = A<ShopConfig>(D + "ShopConfig.asset"); s.offers.Insert(at, was); Dirty(s); };
                }, holds = () => A<ShopConfig>(D + "ShopConfig.asset").Find("compass") == null },

                new Edit { what = "gear text (Bombs description)", make = () =>
                {
                    var g = A<EquipmentDef>(D + "Gear_Bomb.asset"); string was = g.description;
                    g.description = "a designer's bomb"; Dirty(g);
                    return () => { var h = A<EquipmentDef>(D + "Gear_Bomb.asset"); h.description = was; Dirty(h); };
                }, holds = () => A<EquipmentDef>(D + "Gear_Bomb.asset").description == "a designer's bomb" },

                new Edit { what = "a boss's health (Yeti King)", make = () =>
                {
                    int was = Read<Entity>(P + "Enemies/YetiKing.prefab").maxHealth;
                    EditPrefab<Entity>(P + "Enemies/YetiKing.prefab", e => e.maxHealth = was + 7);
                    return () => EditPrefab<Entity>(P + "Enemies/YetiKing.prefab", e => e.maxHealth = was);
                }, holds = () => Read<Entity>(P + "Enemies/YetiKing.prefab").maxHealth == YetiHealth + 7 },

                new Edit { what = "a creature's speed (Ember Bat)", make = () =>
                {
                    float was = Read<Bat>(P + "Enemies/EmberBat.prefab").speed;
                    EditPrefab<Bat>(P + "Enemies/EmberBat.prefab", e => e.speed = was + 1.5f);
                    return () => EditPrefab<Bat>(P + "Enemies/EmberBat.prefab", e => e.speed = was);
                }, holds = () => Mathf.Approximately(Read<Bat>(P + "Enemies/EmberBat.prefab").speed, 4.6f + 1.5f) },

                new Edit { what = "a light's radius (Rimecaller's glow)", make = () =>
                {
                    float was = Read<GlowLight>(P + "Enemies/Rimecaller.prefab").radius;
                    EditPrefab<GlowLight>(P + "Enemies/Rimecaller.prefab", g => g.radius = was + 2f);
                    return () => EditPrefab<GlowLight>(P + "Enemies/Rimecaller.prefab", g => g.radius = was);
                }, holds = () => Mathf.Approximately(Read<GlowLight>(P + "Enemies/Rimecaller.prefab").radius, 6f) },

                new Edit { what = "a music volume (title)", make = () =>
                {
                    var lib = A<SfxLibrary>(D + "SfxLibrary.asset"); var m = lib.music.First(x => x.id == "title"); float was = m.volume;
                    m.volume = 0.31f; Dirty(lib);
                    return () => { var l = A<SfxLibrary>(D + "SfxLibrary.asset"); l.music.First(x => x.id == "title").volume = was; Dirty(l); };
                }, holds = () => Mathf.Approximately(A<SfxLibrary>(D + "SfxLibrary.asset").music.First(x => x.id == "title").volume, 0.31f) },

                new Edit { what = "a sound's reach (explosion)", make = () =>
                {
                    var lib = A<SfxLibrary>(D + "SfxLibrary.asset"); var s = lib.sounds.First(x => x.id == "explosion"); float was = s.hearRange;
                    s.hearRange = 0f; Dirty(lib);
                    return () => { var l = A<SfxLibrary>(D + "SfxLibrary.asset"); l.sounds.First(x => x.id == "explosion").hearRange = was; Dirty(l); };
                }, holds = () => A<SfxLibrary>(D + "SfxLibrary.asset").sounds.First(x => x.id == "explosion").hearRange == 0f },

                new Edit { what = "a villager's wares (Hilde's first two swapped)", make = () =>
                {
                    var vc = A<VillagerCatalog>("Assets/Game/Resources/Villagers.asset"); var w = vc.villagers[0].wares; var was = (string[])w.Clone();
                    (w[0], w[1]) = (w[1], w[0]); Dirty(vc);
                    return () => { var v = A<VillagerCatalog>("Assets/Game/Resources/Villagers.asset"); v.villagers[0].wares = was; Dirty(v); };
                }, holds = () => { var w = A<VillagerCatalog>("Assets/Game/Resources/Villagers.asset").villagers[0].wares; return w[0] == "blastpowder" && w[1] == "ironwhip"; } },

                new Edit { what = "a villager's line (Hilde at home)", make = () =>
                {
                    var vc = A<VillagerCatalog>("Assets/Game/Resources/Villagers.asset"); string was = vc.villagers[0].homeLine;
                    vc.villagers[0].homeLine = "A designer's line."; Dirty(vc);
                    return () => { var v = A<VillagerCatalog>("Assets/Game/Resources/Villagers.asset"); v.villagers[0].homeLine = was; Dirty(v); };
                }, holds = () => A<VillagerCatalog>("Assets/Game/Resources/Villagers.asset").villagers[0].homeLine == "A designer's line." },
            };

            YetiHealth = Read<Entity>(P + "Enemies/YetiKing.prefab").maxHealth;
            var report = new System.Text.StringBuilder();
            bool ok = true;
            try
            {
                foreach (var e in edits) e.undo = e.make();
                foreach (var e in edits) if (!e.holds()) { ok = false; report.AppendLine("NOT MADE: " + e.what); }
                ProjectBuilder.BuildEverything();
                foreach (var e in edits)
                {
                    bool held = e.holds();
                    if (!held) ok = false;
                    report.AppendLine((held ? "KEPT  " : "LOST  ") + e.what);
                }
            }
            catch (Exception ex) { ok = false; report.AppendLine("ERROR " + ex); }
            finally
            {
                for (int i = edits.Count - 1; i >= 0; i--)
                    try { edits[i].undo?.Invoke(); } catch (Exception ex) { ok = false; report.AppendLine("UNDO FAILED " + edits[i].what + ": " + ex.Message); }
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[DesignerEdits] {(ok ? "PASS" : "FAIL")}\n{report}");
            return ok;
        }

        static int YetiHealth;
    }
}
