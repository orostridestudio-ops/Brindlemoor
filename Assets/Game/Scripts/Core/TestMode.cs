using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gloomdelve
{
    /// <summary>
    /// The test build (Builds/Test, compiled with BRINDLEMOOR_TEST by ProjectBuilder.BuildTest): one build for trying
    /// any area. A window (F1 shows / hides it) starts any level or boss of any area straight away, and switches on what
    /// makes testing easy: no health lost (blows still land - the flash, the knock - only nothing is taken), bags that
    /// never empty, gold, every piece of gear, any shop item. It keeps its own save folder, apart from the game's. In
    /// every other build On is false and the window does not exist.
    /// </summary>
    public static class TestMode
    {
#if BRINDLEMOOR_TEST
        public const bool On = true;
#else
        public const bool On = false;
#endif
        /// <summary>Blows land but take no health.</summary>
        public static bool Invincible;
        /// <summary>Bombs and ropes are refilled as they are used.</summary>
        public static bool EndlessBags;
    }

#if BRINDLEMOOR_TEST
    public class TestPanel : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (AutoTest.Active || ScenarioRunner.Active) return;
            var go = new GameObject("TestPanel");
            DontDestroyOnLoad(go);
            go.AddComponent<TestPanel>();
        }

        // open on the menu; closed once a stage is under way (it would cover the health and the gold) - F1 brings it back
        void OnEnable() { SceneManager.sceneLoaded += Loaded; }
        void OnDisable() { SceneManager.sceneLoaded -= Loaded; }
        void Loaded(Scene s, LoadSceneMode m) { show = s.name == GameConst.SceneMenu; }

        bool show = true, showShop;
        string seedText = "";
        Vector2 scroll, shopScroll;
        Rect win = new Rect(10, 10, 430, 640);
        GameConfig cfg;
        // the catalogue's areas: their name, their levels (in order), their boss and their hard boss
        readonly List<(string name, List<int> levels, int boss, int lateBoss)> areas = new List<(string, List<int>, int, int)>();

        void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f1Key.wasPressedThisFrame) show = !show;
            var run = RunSession.Current;
            if (TestMode.EndlessBags && run != null && !run.inVillage) { run.bombs = Mathf.Max(run.bombs, run.BombCap); run.ropes = Mathf.Max(run.ropes, run.RopeCap); }
        }

        GameConfig Config()
        {
            if (cfg != null) return cfg;
            var gd = FindAnyObjectByType<GameDirector>();
            if (gd != null) cfg = gd.config;
            var mm = cfg == null ? FindAnyObjectByType<MainMenuController>() : null;
            if (mm != null) cfg = mm.config;
            if (cfg != null) ReadAreas();
            return cfg;
        }

        void ReadAreas()
        {
            areas.Clear();
            var index = new Dictionary<AreaConfig, int>();
            for (int i = 0; i < cfg.stages.Length; i++)
            {
                var st = cfg.stages[i];
                if (st == null || st.area == null || (st.kind != LevelKind.Area && st.kind != LevelKind.Boss)) continue;
                if (!index.TryGetValue(st.area, out int a)) { a = areas.Count; index[st.area] = a; areas.Add((st.area.displayName, new List<int>(), -1, -1)); }
                var e = areas[a];
                if (st.kind == LevelKind.Area) e.levels.Add(i);
                else if (st.lateBoss) e.lateBoss = i;
                else e.boss = i;
                areas[a] = e;
            }
            foreach (var e in areas) e.levels.Sort((x, y) => cfg.stages[x].levelNumber.CompareTo(cfg.stages[y].levelNumber));
        }

        void OnGUI()
        {
            if (!show)
            {
                GUI.Label(new Rect(8, Screen.height - 22, 200, 20), "F1: bảng test");
                return;
            }
            if (Config() == null) return;
            float k = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            win = GUILayout.Window(91731, win, Draw, "TEST  (F1 ẩn / hiện)");
        }

        void Draw(int id)
        {
            var run = RunSession.Current;
            bool inGame = GameDirector.Instance != null && run != null && !run.inVillage;
            TestMode.Invincible = GUILayout.Toggle(TestMode.Invincible, " Bất tử (bị đánh vẫn bị hất, không mất máu)");
            TestMode.EndlessBags = GUILayout.Toggle(TestMode.EndlessBags, " Bom, dây vô hạn");
            GUI.enabled = inGame;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Hồi đầy máu")) run.health = run.maxHealth;
            if (GUILayout.Button("+1000 vàng")) run.gold += 1000;
            if (GUILayout.Button("Qua màn này")) GameDirector.Instance.TestSkipStage();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Đủ mọi trang bị"))
                foreach (var g in cfg.equipment) if (g != null && !run.gear.Contains(g.id)) run.gear.Add(g.id);
            showShop = GUILayout.Toggle(showShop, " Đồ cửa hàng...", "Button");
            GUILayout.EndHorizontal();
            if (showShop && inGame)
            {
                // every wearable shop item at once: ticked when all of them are owned
                bool all = true;
                foreach (var o in cfg.shop.offers) if (o != null && o.isUpgrade && !run.HasUpgrade(o.id)) { all = false; break; }
                bool wantAll = GUILayout.Toggle(all, " Tất cả");
                if (wantAll != all)
                    foreach (var o in cfg.shop.offers)
                    {
                        if (o == null || !o.isUpgrade) continue;
                        if (wantAll) run.AddUpgrade(o); else run.RemoveUpgrade(o.id);
                    }
                shopScroll = GUILayout.BeginScrollView(shopScroll, GUILayout.Height(160));
                foreach (var o in cfg.shop.offers)
                {
                    if (o == null || !o.isUpgrade) continue;
                    bool has = run.HasUpgrade(o.id);
                    bool want = GUILayout.Toggle(has, $" {o.displayName}");
                    if (want && !has) run.AddUpgrade(o);
                    else if (!want && has) run.RemoveUpgrade(o.id);
                }
                GUILayout.EndScrollView();
            }
            GUI.enabled = true;

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Seed (trống = ngẫu nhiên)", GUILayout.Width(170));
            seedText = GUILayout.TextField(seedText, 10);
            GUILayout.EndHorizontal();
            GUILayout.Label("Vào thẳng màn:");
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var a in areas)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(a.name, GUILayout.Width(150));
                foreach (int i in a.levels) if (GUILayout.Button(cfg.stages[i].levelNumber.ToString(), GUILayout.Width(28))) StartAt(a.levels, i, a.boss);
                if (a.boss >= 0 && GUILayout.Button("Boss", GUILayout.Width(52))) StartAt(null, -1, a.boss);
                if (a.lateBoss >= 0 && GUILayout.Button("Boss khó", GUILayout.Width(70))) StartAt(null, -1, a.lateBoss);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUI.DragWindow();
        }

        /// <summary>A run of this area from the level picked on through its boss (or the boss alone).</summary>
        void StartAt(List<int> levels, int from, int boss)
        {
            if (LoadingScreen.Busy) return;
            int seed = int.TryParse(seedText, out int s) ? s : RunSession.RandomSeed();
            var order = new List<int>();
            if (levels != null) { bool on = false; foreach (int i in levels) { if (i == from) on = true; if (on) order.Add(i); } }
            if (boss >= 0) order.Add(boss);
            if (order.Count == 0) return;
            var run = RunSession.NewRun(seed, false, cfg.player);
            run.stageOrder = order.ToArray();
            run.stageNames = new string[order.Count];
            for (int k = 0; k < order.Count; k++)
            {
                var st = cfg.stages[order[k]];
                run.stageNames[k] = st.kind == LevelKind.Boss ? (st.lateBoss ? "BOSS KHÓ" : "BOSS") : $"1-{st.levelNumber}";
            }
            run.stageIndex = 0;
            run.inVillage = false;
            SceneManager.LoadScene(GameConst.SceneGame);
        }
    }
#endif
}
