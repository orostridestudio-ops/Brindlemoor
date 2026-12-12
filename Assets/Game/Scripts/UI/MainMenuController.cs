using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gloomdelve
{
    public class MainMenuController : MonoBehaviour
    {
        public GameConfig config;
        public GameObject mainPanel;
        public GameObject recordsPanel;
        public SettingsPanel settingsPanel;
        public Button startButton, tutorialButton, settingsButton, recordsButton, quitButton;
        [Tooltip("The Achievements screen and the button on the main list that opens it.")] public Button achievementsButton;
        public AchievementsPanel achievementsPanel;
        public Button recordsBack;
        [Tooltip("Settings > Keys: the controls list, where keyboard keys can be changed.")] public KeyBindPanel keysPanel;
        public TMPro.TMP_Text recordsText;
        public TMPro.TMP_Text versionText;
        [Tooltip("The title, its subtitle and the story line: shown on the main list only, hidden behind a sub panel.")] public GameObject[] titleObjects;
        [Header("Boss test")]
        public Button bossButton, bossBack;
        public GameObject bossPanel;
        [Tooltip("One button per boss ...")] public Button[] bossButtons;
        [Tooltip("... and the stage of the run (GameConfig.stages index) each one starts.")] public int[] bossStages;
        [Tooltip("Display name of each boss (the key of its Challenge record).")] public string[] bossNames;
        [Tooltip("Shown in place of a boss's badge in Challenge until that boss is met on the mountain (ChallengeLocks).")] public Sprite bossLockIcon;
        [Tooltip("Best time / no-damage badge shown on each boss button.")] public TMPro.TMP_Text[] bossBest;
        [Tooltip("Records screen: the Challenge times of every boss (one column, in a window it scrolls in).")] public TMPro.TMP_Text bossRecordsText;
        /// <summary>Set when a boss test ends: the menu opens on the boss list instead of the main panel.</summary>
        public static bool OpenBossListOnLoad;
        [Tooltip("The studio's logo (Art/UI/studio_logo.png), animated over the screen when the game opens.")] public Sprite studioLogo;
        [Header("Save slots")]
        public GameObject slotPanel;
        [Tooltip("One button per save slot (Start Run asks which save to play).")] public Button[] slotButtons;
        public TMPro.TMP_Text[] slotTexts;
        [Tooltip("Erase button beside each slot: held down until the line round it closes, it erases (HoldToConfirm).")] public Button[] slotErase;
        public TMPro.TMP_Text[] slotEraseLabels;
        public Button slotBack;

        void Start()
        {
            Time.timeScale = 1f;
            bool firstOpen = !StudioSplash.Shown;
            StudioSplash.Shown = true;              // (a test start below, or back from a run: no splash later)
            RunSession.Clear();        // (first: back from a Challenge fight, the menu shows the save again - SaveSystem.Apart)
            SaveSystem.EnsureLoaded();
            UIUtil.Wire(startButton, OpenSlots);
            UIUtil.Wire(slotBack, ShowMain);
            if (slotButtons != null)
                for (int i = 0; i < slotButtons.Length; i++)
                {
                    int slot = i;
                    UIUtil.Wire(slotButtons[i], () => { SaveSystem.SelectSlot(slot); if (SaveSystem.SavedRun != null) ContinueRun(); else StartRun(); });
                    // erasing a save: the button has to be held until the line round it closes (HoldToConfirm) - a click does nothing
                    if (slotErase != null && i < slotErase.Length && slotErase[i] != null)
                    {
                        var hold = slotErase[i].GetComponent<HoldToConfirm>();
                        if (hold == null) hold = slotErase[i].gameObject.AddComponent<HoldToConfirm>();
                        hold.onDone = () => EraseSlot(slot);
                    }
                }
            UIUtil.Wire(tutorialButton, StartTutorial);
            UIUtil.Wire(settingsButton, () => Open(settingsPanel.gameObject, settingsPanel.First));
            UIUtil.Wire(recordsButton, () => { RefreshRecords(); Open(recordsPanel, recordsBack); });
            if (achievementsPanel != null) achievementsPanel.onStats = RefreshRecords;
            UIUtil.Wire(quitButton, GameDirector.QuitGame);
            UIUtil.Wire(recordsBack, ShowMain);
            UIUtil.Wire(achievementsButton, OpenAchievements);
            if (achievementsPanel != null) UIUtil.Wire(achievementsPanel.back, ShowMain);
            UIUtil.Wire(bossButton, OpenBossList);
            UIUtil.Wire(bossBack, ShowMain);
            if (bossButtons != null)
                for (int i = 0; i < bossButtons.Length; i++)
                {
                    int stage = bossStages != null && i < bossStages.Length ? bossStages[i] : -1;
                    // the stage list may have been edited since the menu was built: only real boss stages are offered
                    bool ok = stage >= 0 && stage < config.stages.Length && (config.stages[stage].kind == LevelKind.Boss || config.stages[stage].kind == LevelKind.Final);
                    bossButtons[i].gameObject.SetActive(ok);
                    var row = bossButtons[i];
                    if (ok) UIUtil.Wire(row, () => { if (!ChallengeLocks.Locked(row)) StartBossPractice(stage); });
                }
            settingsPanel.onBack = ShowMain;
            settingsPanel.onKeys = OpenKeys;
            if (keysPanel != null) keysPanel.onBack = () => Open(settingsPanel.gameObject, settingsPanel.keys != null ? settingsPanel.keys : settingsPanel.First);
            RefreshVersion();
            ShowMain();
            if (AudioManager.Instance != null) { AudioManager.Instance.SetMusicPitch(1f); AudioManager.Instance.PlayMusic("title"); }
            if (OpenBossListOnLoad) { OpenBossListOnLoad = false; OpenBossList(); }
            // "-bossTest N" on the command line starts boss number N (1 = the first in the list) right away
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-bossTest" && !bossTestArgUsed && int.TryParse(args[i + 1], out int n) && bossStages != null && n >= 1 && n <= bossStages.Length)
                {
                    bossTestArgUsed = true;
                    StartBossPractice(bossStages[n - 1]);
                    return;
                }

            // "-tutorialTest": straight into the tutorial, as a new game begins (for looking at it)
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-tutorialTest" && !tutorialArgUsed) { tutorialArgUsed = true; StartTutorial(); return; }
            // "-geodeTest": straight into the first level of the Shardlight Geode (its room of singing crystals), the
            // Blue Ocarina in the bag - for trying the crystals' song without climbing there (use with -saveDir: it
            // gives the ocarina to the save it runs on)
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-geodeTest" && !geodeArgUsed)
                {
                    geodeArgUsed = true;
                    int at = -1;
                    for (int s = 0; s < config.stages.Length && at < 0; s++)
                        if (config.stages[s] != null && config.stages[s].kind == LevelKind.Area && config.stages[s].area != null && config.stages[s].area.songRoom && config.stages[s].levelNumber == 1) at = s;
                    if (at < 0) break;
                    Villagers.GiveKey(Villagers.KeyOcarina);
                    var run = RunSession.NewRun(RunSession.RandomSeed(), false, config.player);
                    RunPlan.UseWholeCatalogue(run, config);
                    run.stageIndex = at;
                    run.inVillage = false;
                    SceneChange.To(GameConst.SceneGame);
                    return;
                }
            // "-areaTest <area> <level>": straight into that level of the area named (level 4: its boss, 5: its late boss; the area by its asset name or shown name, any
            // case), as generated in a run - for looking at an area's real levels (use with -saveDir). "-areaTest <area> <level> alone": a run of that
            // area alone, from that level on, named 1-1, 1-2... - as the test build's window starts one
            for (int i = 0; i + 2 < args.Length; i++)
                if (args[i] == "-areaTest" && !areaArgUsed && int.TryParse(args[i + 2], out int lvl))
                {
                    areaArgUsed = true;
                    string want = args[i + 1].ToLowerInvariant();
                    int at = -1;
                    for (int s = 0; s < config.stages.Length && at < 0; s++)
                    {
                        var st = config.stages[s];
                        // (level 4: the area's boss; 5: its late boss)
                        if (st == null || st.area == null) continue;
                        bool fits = lvl <= 3 ? st.kind == LevelKind.Area && st.levelNumber == lvl : st.kind == LevelKind.Boss && st.lateBoss == (lvl == 5);
                        if (!fits) continue;
                        if (st.area.name.ToLowerInvariant().Contains(want) || st.area.displayName.ToLowerInvariant().Contains(want)) at = s;
                    }
                    if (at < 0) break;
                    var run = RunSession.NewRun(RunSession.RandomSeed(), false, config.player);
                    if (i + 3 < args.Length && args[i + 3] == "alone")
                    {
                        var order = new System.Collections.Generic.List<int>();
                        for (int s = at; s < config.stages.Length; s++)
                            if (config.stages[s] != null && config.stages[s].area == config.stages[at].area && config.stages[s].kind == LevelKind.Area) order.Add(s);
                        run.stageOrder = order.ToArray();
                        run.stageNames = new string[order.Count];
                        for (int k = 0; k < order.Count; k++) run.stageNames[k] = $"1-{config.stages[order[k]].levelNumber}";
                        run.stageIndex = 0;
                    }
                    else { RunPlan.UseWholeCatalogue(run, config); run.stageIndex = at; }
                    run.inVillage = false;
                    SceneChange.To(GameConst.SceneGame);
                    return;
                }
            // "-shrineTest": the two little dolls in the bag, straight into the second level of the first area (the doll
            // shrine's room is there while the dolls are carried) - for trying the shrine (use with -saveDir)
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-shrineTest" && !shrineArgUsed)
                {
                    shrineArgUsed = true;
                    int at = -1;
                    for (int s = 0; s < config.stages.Length && at < 0; s++)
                        if (config.stages[s] != null && config.stages[s].kind == LevelKind.Area && config.stages[s].levelNumber == 2) at = s;
                    if (at < 0) break;
                    Villagers.GiveKey(Villagers.KeyDolls);
                    var run = RunSession.NewRun(RunSession.RandomSeed(), false, config.player);
                    RunPlan.UseWholeCatalogue(run, config);
                    run.stageIndex = at;
                    run.inVillage = false;
                    SceneChange.To(GameConst.SceneGame);
                    return;
                }
            // "-villageTest H": straight into the village street as it is at hour H (0-23), for looking at its light
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-villageTest" && VillageClock.testHour < 0 && int.TryParse(args[i + 1], out int vh) && vh >= 0)
                {
                    VillageClock.testHour = vh % 24;
                    // "-villageMinute M": and that minute of the hour (23 45: the Midnight Guest is in the street)
                    for (int k = 0; k + 1 < args.Length; k++) if (args[k] == "-villageMinute" && int.TryParse(args[k + 1], out int vm)) VillageClock.testMinute = Mathf.Clamp(vm, 0, 59);
                    for (int k = 0; k + 1 < args.Length; k++) if (args[k] == "-villageX" && float.TryParse(args[k + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float vx)) VillageClock.testX = vx;
                    RunSession.NewRun(12345, false, config.player);
                    SceneChange.To(GameConst.SceneGame);
                    return;
                }
            if (ScenarioRunner.Active) { StartCoroutine(ScenarioStart()); return; }
            // the studio's logo, the first time the menu opens after launch
            if (firstOpen && LoadingScreen.ShotDir == null && !AutoTest.Active && !Application.isBatchMode) StudioSplash.Play(studioLogo);
            if (LoadingScreen.ShotDir != null && !loadingShotUsed) { loadingShotUsed = true; Invoke(SaveSystem.SavedRun != null ? nameof(ContinueRun) : nameof(StartRun), 0.8f); return; }
            if (AutoTest.Active)
            {
                RunSession.NewRun(AutoTest.CurrentSeed, false, config.player);
                SceneChange.To(GameConst.SceneGame);
            }
        }

        System.Collections.IEnumerator ScenarioStart()
        {
            // the tests look at the screens in a normal wide window, whatever shape the desktop left the last one in
            // (unless the command line names the screen, to look at every screen at that size or shape)
            if (!GameServices.CommandLineOwnsScreen && (Screen.fullScreen || Screen.width < Screen.height * 1.5f || Screen.width > Screen.height * 2f))
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(0.6f);
            }
            // the studio's logo builds itself: pictures at a few moments of it
            if (ScenarioRunner.MenuCheck("splash"))
            {
                var splash = StudioSplash.Play(studioLogo, ScenarioRunner.OutDir);
                // the menu under it takes nothing while it plays: no event system on, and back again after
                int onDuring = 0, frames = 0; bool played = splash != null;      // (asked before it is gone: a destroyed one reads as null)
                while (StudioSplash.Running)
                {
                    yield return null;
                    frames++;
                    foreach (var e in FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None)) if (e.enabled && StudioSplash.Running) onDuring++;
                }
                int onAfter = 0;
                foreach (var e in FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None)) if (e.enabled) onAfter++;
                System.IO.File.WriteAllText(System.IO.Path.Combine(ScenarioRunner.OutDir, "splash.txt"),
                    (played ? "played" : "no logo") + $" - frames {frames}, menu input on during the splash: {onDuring} frames, event systems on after: {onAfter}");
            }
            // the snow over the title picture must be falling: where the flakes are now, and again a moment later
            var snow = FindFirstObjectByType<MenuSnow>();
            Vector2[] before = null;
            if (snow != null) { yield return null; before = new Vector2[snow.Count]; for (int i = 0; i < before.Length; i++) before[i] = snow.PositionOf(i); }
            yield return new WaitForSecondsRealtime(0.8f);
            if (snow != null)
            {
                int moved = 0, down = 0;
                for (int i = 0; i < before.Length; i++)
                {
                    var now = snow.PositionOf(i);
                    if ((now - before[i]).sqrMagnitude > 1f) moved++;
                    if (now.y < before[i].y) down++;
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_snow.txt"), $"flakes={before.Length} moved={moved} movedDown={down}");
            }
            else System.IO.File.WriteAllText(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_snow.txt"), "no MenuSnow in the scene");
            // the scarf animation must be running too: it goes through several frames in half a second
            {
                var scarf = FindFirstObjectByType<MenuSpriteAnim>();
                var seen = new System.Collections.Generic.HashSet<int>();
                for (float t0 = Time.unscaledTime; scarf != null && Time.unscaledTime - t0 < 0.6f;) { seen.Add(scarf.Frame); yield return null; }
                System.IO.File.AppendAllText(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_snow.txt"),
                    scarf != null ? $" | scarf frames={scarf.frames.Length} seenIn0.6s={seen.Count}" : " | no scarf animation in the scene");
            }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_main.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            // every menu screen is checked for texts over one another or out of their frames
            var layout = new System.Text.StringBuilder();
            void Layout(string screen)
            {
                var faults = UIOverlap.Find();
                layout.AppendLine(screen + ": " + (faults.Count == 0 ? "clean" : faults.Count + " fault(s)"));
                foreach (var f in faults) layout.AppendLine("    " + f);
                System.IO.File.WriteAllText(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_layout.txt"), layout.ToString());
            }
            Layout("main");
            // a (virtual) gamepad button here must switch the menu hints to gamepad buttons
            if (!ScenarioRunner.Filtered)       // a quick run of a few scenarios skips the menu pictures
            {
                var prevBg = UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior;
                UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
                var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>("MenuPad");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,
                    new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.LeftShoulder));
                yield return new WaitForSecondsRealtime(0.3f);
                Debug.Log("[Scenario] menu: gamepad button -> UsingGamepad = " + InputDeviceTracker.UsingGamepad);
                System.IO.File.WriteAllText(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_pad.txt"), "UsingGamepad=" + InputDeviceTracker.UsingGamepad);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_pad.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                yield return null;
                UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
                InputDeviceTracker.ResetToKeyboard();
                // the same with a PlayStation pad: the hints must show cross / circle / square / triangle
                string psResult = "not created";
                UnityEngine.InputSystem.InputDevice ps = null;
                try { ps = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.DualShock.DualShockGamepad>("MenuPadPS"); }
                catch (System.Exception ex) { psResult = "could not create a virtual DualShock: " + ex.Message; }
                if (ps != null)
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(ps,
                        new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.LeftShoulder));
                    yield return new WaitForSecondsRealtime(0.3f);
                    psResult = "UsingGamepad=" + InputDeviceTracker.UsingGamepad + " PlayStation=" + InputDeviceTracker.PlayStation;
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_ps.png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(ps, new UnityEngine.InputSystem.LowLevel.GamepadState());
                    yield return null;
                    UnityEngine.InputSystem.InputSystem.RemoveDevice(ps);
                    InputDeviceTracker.ResetToKeyboard();
                }
                System.IO.File.AppendAllText(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_pad.txt"), "\nPS: " + psResult);
                // and with a Nintendo pad (recognised by its description): B / A / Y / X as printed on it
                string swResult = "not created";
                UnityEngine.InputSystem.InputDevice sw = null;
                try
                {
                    UnityEngine.InputSystem.InputSystem.RegisterLayoutMatcher<UnityEngine.InputSystem.Gamepad>(
                        new UnityEngine.InputSystem.Layouts.InputDeviceMatcher().WithManufacturer("Nintendo").WithProduct("Scenario Pro Controller"));
                    sw = UnityEngine.InputSystem.InputSystem.AddDevice(new UnityEngine.InputSystem.Layouts.InputDeviceDescription
                        { manufacturer = "Nintendo", product = "Scenario Pro Controller" });
                }
                catch (System.Exception ex) { swResult = "could not create a virtual Switch pad: " + ex.Message; }
                if (sw != null)
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(sw,
                        new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.LeftShoulder));
                    yield return new WaitForSecondsRealtime(0.3f);
                    swResult = "UsingGamepad=" + InputDeviceTracker.UsingGamepad + " Nintendo=" + InputDeviceTracker.Nintendo + " Kind=" + InputDeviceTracker.Kind;
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_switch.png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(sw, new UnityEngine.InputSystem.LowLevel.GamepadState());
                    yield return null;
                    UnityEngine.InputSystem.InputSystem.RemoveDevice(sw);
                    InputDeviceTracker.ResetToKeyboard();
                }
                System.IO.File.AppendAllText(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_pad.txt"), "\nSwitch: " + swResult);
                UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = prevBg;
            }
            OpenSlots();
            yield return new WaitForSecondsRealtime(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_slots.png"));
            Layout("save slots");
            yield return new WaitForSecondsRealtime(0.3f);
            Open(settingsPanel.gameObject, settingsPanel.First);
            yield return new WaitForSecondsRealtime(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_settings.png"));
            Layout("settings");
            {
                // the mouse must reach every control of the settings screen: what lies under the pointer at the
                // middle of each one has to be that control (sliders and tick boxes included)
                var es = UnityEngine.EventSystems.EventSystem.current;
                var controls = new Selectable[] { settingsPanel.master, settingsPanel.music, settingsPanel.sfx, settingsPanel.fullscreen, settingsPanel.shake, settingsPanel.windowSize, settingsPanel.keys, settingsPanel.back };
                var corners = new Vector3[4];
                var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                string missed = "";
                foreach (var sel in controls)
                {
                    if (sel == null) continue;
                    ((RectTransform)sel.transform).GetWorldCorners(corners);
                    var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = (corners[0] + corners[2]) * 0.5f };
                    hits.Clear();
                    es.RaycastAll(ped, hits);
                    if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Selectable>() != sel) missed += " " + sel.name;
                }
                layout.AppendLine("settings, mouse: " + (missed.Length == 0 ? "every control can be clicked" : "CANNOT CLICK:" + missed));
                System.IO.File.WriteAllText(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_layout.txt"), layout.ToString());
            }
            yield return new WaitForSecondsRealtime(0.3f);
            OpenKeys();
            yield return new WaitForSecondsRealtime(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_keys.png"));
            Layout("keys");
            yield return new WaitForSecondsRealtime(0.3f);
            OpenBossList();
            yield return new WaitForSecondsRealtime(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_boss.png"));
            Layout("challenge");
            if (bossButtons != null)
            {
                // the foot of the list too (the newest places' banners): the last boss picked, the list scrolls to it
                Selectable last = null;
                foreach (var b in bossButtons) if (b != null && b.gameObject.activeSelf) last = b;
                if (last != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(last.gameObject);
                yield return new WaitForSecondsRealtime(0.6f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_boss_end.png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            yield return new WaitForSecondsRealtime(0.3f);
            OpenAchievements();
            yield return new WaitForSecondsRealtime(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_achievements.png"));
            Layout("achievements");
            yield return new WaitForSecondsRealtime(0.3f);
            if (achievementsPanel != null)
            {
                // the same with every achievement earned (only for this test: it is forgotten right after)
                foreach (var a in Achievements.All) Achievements.Unlock(a.id);
                achievementsPanel.Refresh();
                achievementsPanel.ToggleTip(0);         // (as if the first tile were pressed)
                yield return new WaitForSecondsRealtime(0.3f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(ScenarioRunner.OutDir, "menu_achievements_earned.png"));
                yield return new WaitForSecondsRealtime(0.3f);          // (the picture is taken at the end of the frame: the box is hidden after it)
                achievementsPanel.HideTip(0);
                Achievements.ResetTestState();
            }
            RunSession.NewRun(1, true, config.player);
            RunSession.Current.bombs = 4; RunSession.Current.ropes = 4;       // (as for every scenario after it: the tutorial itself sets out empty-handed)
            SceneChange.To(GameConst.SceneGame);
        }

        void Update()
        {
            if (StudioSplash.Running) return;          // (the studio's logo is on: the menu takes nothing until it is gone)
            // Esc, or a gamepad's back button (the bottom face button, as on a Switch), leaves the panel that is open
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || InputDeviceTracker.PadBackPressed;
            if (!back || mainPanel.activeSelf || KeyBindings.Busy) return;   // Busy: the press is cancelling a key change
            if (keysPanel != null && keysPanel.gameObject.activeSelf) keysPanel.onBack?.Invoke();                      // back to Settings
            else ShowMain();
        }

        /// <summary>The controls / change-keys screen (from the Settings panel).</summary>
        public void OpenKeys()
        {
            if (keysPanel != null) Open(keysPanel.gameObject, keysPanel.First);
        }

        void RefreshVersion()
        {
            if (versionText != null) versionText.text = $"v{GameConst.Version}   ·   save {SaveSystem.Slot + 1}";
        }

        /// <summary>The save slots: what each one holds. Picking one plays it; Erase, held down, wipes it.</summary>
        public void OpenSlots()
        {
            if (slotPanel == null) { StartRun(); return; }
            RefreshSlots();
            Selectable first = slotBack;
            if (slotButtons != null && slotButtons.Length > 0) first = slotButtons[Mathf.Clamp(SaveSystem.Slot, 0, slotButtons.Length - 1)];
            Open(slotPanel, first);
        }

        void RefreshSlots()
        {
            for (int i = 0; slotTexts != null && i < slotTexts.Length; i++)
            {
                var r = SaveSystem.PeekSlot(i);
                bool used = SaveSystem.SlotUsed(i) && r != null;
                string head = $"Save {i + 1}" + (i == SaveSystem.Slot && used ? "   (last played)" : "");
                if (!used) slotTexts[i].text = head + "\n<color=#FFFFFF99>empty  -  start a new game</color>";
                else
                {
                    int freed = r.rescued != null ? r.rescued.Count : 0;
                    string going = r.run != null && r.run.active ? $"   ·   <color=#FFD662>Continue: {r.run.stageName}</color>" : "";
                    // (a night in progress is named beside the slot's name: picking the slot goes on with it)
                    slotTexts[i].text = head + going + $"\n<color=#FFFFFFCC>{freed}/{Villagers.All.Length} villagers home   ·   {r.embers} embers, {r.sparks} sparks</color>";
                }
                if (slotErase != null && i < slotErase.Length) slotErase[i].gameObject.SetActive(used);
                FitSlot(i, used);
                if (slotEraseLabels != null && i < slotEraseLabels.Length) slotEraseLabels[i].text = "Erase";
            }
        }

        /// <summary>A save with nothing in it has no Erase button beside it: its button then reaches across the Erase
        /// button's place too, so every row of the list starts and ends at the same edges.</summary>
        void FitSlot(int i, bool used)
        {
            if (slotButtons == null || i >= slotButtons.Length || slotButtons[i] == null) return;
            var rt = (RectTransform)slotButtons[i].transform;
            if (slotShape == null) slotShape = new (Vector2, Vector2)[slotButtons.Length];
            if (slotShape[i].Item2 == Vector2.zero) slotShape[i] = (rt.anchoredPosition, rt.sizeDelta);
            var (at, size) = slotShape[i];
            var erase = slotErase != null && i < slotErase.Length && slotErase[i] != null ? (RectTransform)slotErase[i].transform : null;
            if (used || erase == null) { rt.anchoredPosition = at; rt.sizeDelta = size; }
            else
            {
                // from the slot's left edge to the Erase button's right edge
                float left = at.x - size.x * 0.5f, right = erase.anchoredPosition.x + erase.sizeDelta.x * 0.5f;
                rt.anchoredPosition = new Vector2((left + right) * 0.5f, at.y);
                rt.sizeDelta = new Vector2(right - left, size.y);
            }
            if (i < slotTexts.Length && slotTexts[i] != null) slotTexts[i].rectTransform.sizeDelta = new Vector2(rt.sizeDelta.x, slotTexts[i].rectTransform.sizeDelta.y);
        }
        (Vector2, Vector2)[] slotShape;

        void EraseSlot(int i)
        {
            SaveSystem.EraseSlot(i);
            RefreshSlots();
            RefreshVersion();
            if (slotButtons != null && i < slotButtons.Length) UIUtil.Select(slotButtons[i]);
        }

        /// <summary>Goes on with the run saved in the slot being played: the level it had reached, from its start.</summary>
        void ContinueRun()
        {
            if (SceneChange.Busy) return;
            var saved = SaveSystem.SavedRun;
            if (saved == null) { StartRun(); return; }
            var run = RunSession.Restore(saved, config);
            RunPlan.Ensure(run, config);
            int at = Mathf.Clamp(run.stageIndex, 0, run.stageOrder.Length - 1);
            if (RunPlan.Settled(config, run, at)) LevelFactory.Pregenerate(config, config.stages[Mathf.Clamp(run.stageOrder[at], 0, config.stages.Length - 1)].Named(run.stageNames[at]), run.seed, run.stageIndex);
            SceneChange.ThroughLoading(GameConst.SceneGame);
        }

        void StartRun()
        {
            if (SceneChange.Busy) return;
            // a new game begins with the tutorial (the controls first); after it Brann wakes at home in the village,
            // where the elder wants a word
            if (GameDirector.NewSaveStartsInTutorial)
            {
                GameDirector.StartTutorialOfNewSave(config.player);
                SceneChange.ThroughLoading(GameConst.SceneGame);
                return;
            }
            if (SaveSystem.TutorialDone) Codex.Give();       // (a save older than the Field Guide gets the book it would have found)
            RunSession.NewRun(RunSession.RandomSeed(), false, config.player);
            // the first level is built behind the loading screen
            var run = RunSession.Current;
            RunPlan.Ensure(run, config);
            if (run.stageOrder != null && run.stageOrder.Length > 0 && RunPlan.Settled(config, run, 0))      // (a first area still to be picked at the gate is built then)
                LevelFactory.Pregenerate(config, config.stages[Mathf.Clamp(run.stageOrder[0], 0, config.stages.Length - 1)].Named(run.stageNames[0]), run.seed, 0);
            SceneChange.ThroughLoading(GameConst.SceneGame);
        }

        static bool bossTestArgUsed, loadingShotUsed, tutorialArgUsed, geodeArgUsed, shrineArgUsed, areaArgUsed;

        /// <summary>Writes a Challenge row's best time, and shows the dark plate it sits on (so it reads over the
        /// row's banner) only when there is one.</summary>
        public static void ShowBest(TMPro.TMP_Text label, string text)
        {
            if (label == null) return;
            label.text = text;
            var plate = label.transform.parent;
            if (plate != null && plate.name == "BestPlate") plate.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>"01:00.2  [flawless]" for a boss that was beaten in Challenge, "" otherwise.</summary>
        public static string BossBest(string boss, string never)
        {
            var rec = SaveSystem.BossRecordOf(boss);
            if (rec == null) return never;
            return (rec.noDamage ? "[flawless]  " : "") + UIUtil.FormatTime(rec.bestTime);      // (the badge first: at the end of a right-aligned line it hung out past the row)
        }

        public void OpenBossList()
        {
            if (bossPanel == null) return;
            if (bossBest != null && bossNames != null)
                for (int i = 0; i < bossBest.Length && i < bossNames.Length; i++)
                    if (bossBest[i] != null) ShowBest(bossBest[i], BossBest(bossNames[i], ""));
            ChallengeLocks.Show(bossButtons, bossNames, bossLockIcon);
            Selectable first = bossBack;
            if (bossButtons != null) foreach (var b in bossButtons) if (b != null && b.gameObject.activeSelf) { first = b; break; }
            Open(bossPanel, first);
        }

        /// <summary>Boss test: straight into this boss's arena with a fresh explorer.</summary>
        public void StartBossPractice(int stageIndex)
        {
            if (SceneChange.Busy) return;
            RunSession.NewBossPractice(stageIndex, config.player);
            SceneChange.ThroughLoading(GameConst.SceneGame);
        }

        void ShowTitle(bool on)
        {
            if (titleObjects == null) return;
            foreach (var o in titleObjects) if (o != null) o.SetActive(on);
        }

        void StartTutorial()
        {
            if (SceneChange.Busy) return;
            RunSession.NewRun(1, true, config.player);
            SceneChange.ThroughLoading(GameConst.SceneGame);
        }

        void Open(GameObject panel, Selectable first)
        {
            mainPanel.SetActive(false);
            ShowTitle(false);
            if (recordsPanel != null) recordsPanel.SetActive(panel == recordsPanel);
            if (achievementsPanel != null) achievementsPanel.gameObject.SetActive(panel == achievementsPanel.gameObject);
            if (slotPanel != null) slotPanel.SetActive(panel == slotPanel);
            if (bossPanel != null) bossPanel.SetActive(panel == bossPanel);
            settingsPanel.gameObject.SetActive(panel == settingsPanel.gameObject);
            if (keysPanel != null) keysPanel.gameObject.SetActive(panel == keysPanel.gameObject);
            UIUtil.Select(first);
        }

        public void OpenAchievements()
        {
            if (achievementsPanel == null) return;
            achievementsPanel.Refresh();
            Open(achievementsPanel.gameObject, achievementsPanel.First);
        }

        void ShowMain()
        {
            mainPanel.SetActive(true);
            ShowTitle(true);
            if (recordsPanel != null) recordsPanel.SetActive(false);
            if (achievementsPanel != null) achievementsPanel.gameObject.SetActive(false);
            if (slotPanel != null) slotPanel.SetActive(false);
            if (bossPanel != null) bossPanel.SetActive(false);
            settingsPanel.gameObject.SetActive(false);
            if (keysPanel != null) keysPanel.gameObject.SetActive(false);
            UIUtil.Select(startButton);
        }

        void RefreshRecords()
        {
            // "name: value", the value in gold
            const string V = "<color=#FFD661>", E = "</color>";
            var r = SaveSystem.Totals;      // (all saves together, since the game was first played)
            recordsText.text =
                $"Runs played: {V}{r.runs}{E}\n" +
                $"Victories: {V}{r.wins}{E}\n" +
                $"Deaths: {V}{r.deaths}{E}\n" +
                $"Fastest victory: {V}{(r.fastestWin < 0 ? "--" : UIUtil.FormatTime(r.fastestWin))}{E}\n" +
                $"Creatures killed: {V}{r.kills}{E}\n" +
                $"Bosses defeated: {V}{r.bossKills}{E}";
            if (bossRecordsText != null && bossNames != null)
            {
                var sb = new System.Text.StringBuilder();
                for (int k = 0; k < bossNames.Length; k++)
                {
                    if (k > 0) sb.Append((char)10);
                    sb.Append(bossNames[k]).Append(": ").Append(V).Append(BossBest(bossNames[k], "--")).Append(E);
                }
                bossRecordsText.text = sb.ToString();
            }
        }
    }
}
