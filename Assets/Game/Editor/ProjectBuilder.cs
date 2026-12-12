using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// One-click project setup: Brindlemoor > Build Everything (or batch: -executeMethod Gloomdelve.EditorTools.ProjectBuilder.BatchBuildEverything).
    /// Generates art + audio, URP + input settings, tiles, configs (ScriptableObjects, values kept if they exist),
    /// prefabs, the MainMenu and Game scenes and the build scene list.
    /// </summary>
    public static class ProjectBuilder
    {
        const string G = "Assets/Game/";
        static Material spriteMat;   // lit by 2D lights: terrain, characters, items
        static Material unlitMat;    // ignores lighting: sky, glows, sparks, world-space text
        static readonly Dictionary<string, SpriteAnim> anims = new Dictionary<string, SpriteAnim>();

        [MenuItem("Brindlemoor/Build Everything", priority = 0)]
        public static void BuildEverything()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Brindlemoor", "Settings", 0.05f);
                EnsureFolders();
                SetupProjectSettings();
                SetupURP();
                EditorUtility.DisplayProgressBar("Brindlemoor", "Art", 0.15f);
                ArtGenerator.GenerateAll();
                ApplyAppIcon();
                EditorUtility.DisplayProgressBar("Brindlemoor", "Audio", 0.35f);
                AudioGenerator.GenerateAll();
                EditorUtility.DisplayProgressBar("Brindlemoor", "Assets", 0.5f);
                spriteMat = SpriteMaterial("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
                unlitMat = SpriteMaterial("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
                var input = InputActions();
                CreateAnims();
                var tileSets = CreateTileSets();
                var font = CreatePixelFont();
                var sfx = CreateSfxLibrary();
                var cfg = CreateConfigs(tileSets, sfx);
                // a tile set without a trap block (ArtGenerator.NoArrowTraps) must never be given an arrow trap
                foreach (var st in cfg.stages)
                {
                    if (st?.area == null || st.area.tiles == null || st.area.tiles.trapBlock != null) continue;
                    bool hallTrap = st.handcrafted != null && st.handcrafted.text.Split(new[] { "---" }, 2, System.StringSplitOptions.None).Length > 1 &&
                                    st.handcrafted.text.Split(new[] { "---" }, 2, System.StringSplitOptions.None)[1].Contains("A");
                    if (st.area.arrowTraps || hallTrap) Debug.LogError($"[Tiles] {st.area.displayName} ({st.displayName}) can have arrow traps but its tile set has no trap block: take it out of ArtGenerator.NoArrowTraps");
                }
                EditorUtility.DisplayProgressBar("Brindlemoor", "Prefabs", 0.65f);
                CreatePrefabs(cfg, font);
                CreateServicesPrefab(cfg, sfx);
                EditorUtility.DisplayProgressBar("Brindlemoor", "Scenes", 0.85f);
                TmpFonts.Build();
                UIBuilder.font = TmpFonts.font; UIBuilder.matPlain = TmpFonts.plain; UIBuilder.matShadow = TmpFonts.shadow; UIBuilder.matTitle = TmpFonts.title; UIBuilder.matMenu = TmpFonts.menu;
                UIBuilder.panelSprite = ArtGenerator.S("UI/panel");
                UIBuilder.buttonSprite = ArtGenerator.S("UI/button");
                UIBuilder.slotSprite = ArtGenerator.S("UI/slot");
                UIBuilder.softPanelSprite = ArtGenerator.S("UI/panel_soft");
                UIBuilder.softRowSprite = ArtGenerator.S("UI/row_soft");
                UIBuilder.softSlotSprite = ArtGenerator.S("UI/slot_soft");
                // button pictures for the input tokens in UI texts ("[jump]", "[gear]"...)
                var glyphs = LoadOrCreate<InputGlyphSet>(G + "Data/InputGlyphs.asset");
                Sprite GS(string n) => ArtGenerator.S("UI/Glyphs/" + n);
                Sprite key = GS("key"), pill = GS("pill"), darkBtn = GS("pad_dark");
                Color ink = new Color(0.17f, 0.14f, 0.19f), light = new Color(0.97f, 0.96f, 0.93f);
                // PlayStation symbols in their usual colours, on a dark button
                Color psCross = new Color(0.55f, 0.75f, 1f), psCircle = new Color(1f, 0.45f, 0.45f), psSquare = new Color(1f, 0.55f, 0.95f), psTriangle = new Color(0.35f, 0.92f, 0.7f);
                // sw = the label printed on a Switch pad for the same physical button (B is at the bottom, A on the right)
                InputGlyphSet.Entry GE(string token, string kb, Sprite pad, string padLabel, bool darkInk = false, string ps = null, Color? psInk = null, Sprite psShape = null, string sw = null) => new InputGlyphSet.Entry
                {
                    token = token, keyboard = key, keyboardLabel = kb, keyboardInk = ink,
                    gamepad = pad, gamepadLabel = padLabel, gamepadInk = darkInk ? ink : light,
                    playstation = ps != null ? (psShape != null ? psShape : darkBtn) : null, playstationLabel = ps, playstationInk = psInk ?? light,
                    nintendo = sw != null ? (psShape != null ? psShape : darkBtn) : null, nintendoLabel = sw, nintendoInk = light,
                };
                glyphs.entries = new[]
                {
                    GE("jump", "Space", GS("pad_yellow"), "Y", true, "\u25B2", psTriangle, null, "X"), GE("confirm", "Enter", GS("pad_red"), "B", false, "\u25CB", psCircle, null, "A"),
                    GE("whip", "Q", GS("pad_blue"), "X", false, "\u25A1", psSquare, null, "Y"), GE("use", "W", pill, "RT", false, "R2", null, pill, "ZR"),
                    GE("enter", "E", GS("pad_red"), "B", false, "\u25CB", psCircle, null, "A"),
                    GE("gear", "Tab", pill, "R1", false, "R1", null, pill, "R"), GE("walk", "S", pill, "L1", false, "L1", null, pill, "L"), GE("dash", "Shift", GS("pad_red"), "B", false, "\u25CB", psCircle, null, "A"),
                    GE("pause", "Esc", pill, "Select", false, "Share", null, pill, "\u2212"), GE("inventory", "I", pill, "Start", false, "Options", null, pill, "+"),
                    GE("map", "M", pill, "L1", false, "L1", null, pill, "L"),
                    // the Blue Ocarina's two held buttons (OcarinaScreen: not keys a player sets, so their pictures are fixed)
                    GE("ocsharp", "Shift", pill, "R1", false, "R1", null, pill, "R"), GE("oclow", "Ctrl", pill, "L1", false, "L1", null, pill, "L"),
                    // the two buttons of a scene (EndingScene): a pad's "yes" and its "back", whatever it plays with - on
                    // every pad where a Switch has them: "yes" the right-hand button, "back" the bottom one (InputDeviceTracker)
                    GE("next", "Space", GS("pad_red"), "B", false, "\u25CB", psCircle, null, "A"), GE("skip", "Esc", GS("pad_green"), "A", false, "\u00D7", psCross, null, "B"),
                    GE("up", "\u25B2", darkBtn, "\u25B2"), GE("down", "\u25BC", darkBtn, "\u25BC"),
                    GE("left", "\u25C4", darkBtn, "\u25C4"), GE("right", "\u25BA", darkBtn, "\u25BA"),
                    GE("move", "\u25C4 \u25B2 \u25BC \u25BA", darkBtn, "L"),
                    // not a button: the "beaten without damage" badge, so any UI text can show it with "[flawless]"
                    new InputGlyphSet.Entry { token = "flawless", keyboard = GS("flawless"), keyboardLabel = "" },
                    // not buttons: the village's two kinds of money, so a price is a number and a picture ("2 [spark]", "3 [ember]")
                    new InputGlyphSet.Entry { token = "ember", keyboard = ArtGenerator.S("UI/icon_ember"), keyboardLabel = "" },
                    new InputGlyphSet.Entry { token = "spark", keyboard = ArtGenerator.S("UI/icon_spark"), keyboardLabel = "" },
                    // and a heart, as a price (the Midnight Guest takes hearts: "2 [heart]")
                    new InputGlyphSet.Entry { token = "heart", keyboard = ArtGenerator.S("UI/icon_heart"), keyboardLabel = "" },
                    // not a button either: the mark in front of a list of things to do, "up / down chooses" ("[updown]")
                    new InputGlyphSet.Entry { token = "updown", keyboard = GS("updown"), keyboardLabel = "" },
                };
                glyphs.mouseLeft = GS("mouse_left"); glyphs.mouseRight = GS("mouse_right"); glyphs.mouseMiddle = GS("mouse_middle");
                EditorUtility.SetDirty(glyphs);
                UIBuilder.glyphSet = glyphs;
                BuildMenuScene(cfg);
                BuildGameScene(cfg, input, font);
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(G + "Scenes/MainMenu.unity", true),
                    new EditorBuildSettingsScene(G + "Scenes/Game.unity", true),
                };
                AssetDatabase.SaveAssets();
                ArtGenerator.WritePreview(Path.Combine(Directory.GetCurrentDirectory(), "Logs/art_preview.png"));
                Debug.Log("[Builder] Build Everything finished.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        /// <summary>The colour most of a picture's bottom row is (its file under Art/), for what goes on below it.</summary>
        static Color BottomColour(string rel)
        {
            var tex = new Texture2D(2, 2);
            tex.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.Combine(Directory.GetCurrentDirectory(), "Assets/Game/Art/" + rel + ".png")));
            var count = new Dictionary<Color32, int>();
            for (int x = 0; x < tex.width; x++)
            {
                Color32 c = tex.GetPixel(x, 0);
                if (c.a == 0) continue;
                count[c] = count.TryGetValue(c, out int n) ? n + 1 : 1;
            }
            UnityEngine.Object.DestroyImmediate(tex);
            Color32 best = new Color32(0, 0, 0, 255); int most = -1;
            foreach (var kv in count) if (kv.Value > most) { most = kv.Value; best = kv.Key; }
            return best;
        }

        public static void BatchBuildEverything()
        {
            BuildEverything();
            EditorApplication.Exit(0);
        }

        static void EnsureFolders()
        {
            foreach (var f in new[] { "Settings", "Data", "Data/Levels", "Animations", "Tiles", "Prefabs", "Prefabs/Enemies", "Prefabs/Items",
                         "Prefabs/Traps", "Prefabs/Level", "Scenes", "Resources", "Audio", "Art" })
                Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), G + f));
            AssetDatabase.Refresh();
        }

        static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            created = a == null;
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(a, path);
            }
            return a;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject => LoadOrCreate<T>(path, out _);

        // ------------------------------------------------------------------ settings

        /// <summary>The icon of the window, the taskbar and the .exe (drawn by ArtGenerator.AppIconArt). Called once the art exists.</summary>
        static void ApplyAppIcon()
        {
            var appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(G + "Art/UI/app_icon.png");
            if (appIcon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { appIcon }, IconKind.Any);
            else Debug.LogWarning("[Build] No app icon found (Assets/Game/Art/UI/app_icon.png).");
        }

        /// <summary>
        /// The window is one of the fixed 16:9 sizes picked in Settings and cannot be dragged to another size;
        /// full screen runs at the screen's own size (GameServices.ApplyDisplaySettings).
        /// </summary>
        static void SetupWindow()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.defaultIsNativeResolution = true;
        }

        static void SetupProjectSettings()
        {
            PlayerSettings.companyName = "Brindlemoor Team";
            PlayerSettings.productName = "Brindlemoor";

            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            SetupWindow();
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.gloomdelve.game");
            QualitySettings.vSyncCount = 1;
            Time.fixedDeltaTime = GameConst.Dt;
            var tm = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset");
            if (tm.Length > 0)
            {
                var so = new SerializedObject(tm[0]);
                var p = so.FindProperty("Fixed Timestep");
                if (p != null)
                {
                    if (p.propertyType == SerializedPropertyType.Float) p.floatValue = GameConst.Dt;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        static void SetupURP()
        {
            // 2D renderer: Light2D lighting + post-processing (bloom, vignette, colour grading).
            const string urpPackage = "Packages/com.unity.render-pipelines.universal";
            string rdPath = G + "Settings/URP_Renderer2D.asset", urpPath = G + "Settings/URP_Asset.asset";
            var rd = AssetDatabase.LoadAssetAtPath<Renderer2DData>(rdPath);
            if (rd == null)
            {
                rd = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(rd, rdPath);
                ResourceReloader.ReloadAllNullIn(rd, urpPackage);
            }
            var rdSo = new SerializedObject(rd);
            var ppProp = rdSo.FindProperty("m_PostProcessData");
            if (ppProp != null && ppProp.objectReferenceValue == null)
            {
                ppProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<PostProcessData>(urpPackage + "/Runtime/Data/PostProcessData.asset");
                rdSo.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(rd);
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(urp, urpPath);
            }
            var urpSo = new SerializedObject(urp);
            var list = urpSo.FindProperty("m_RendererDataList");
            if (list != null)
            {
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = rd;
                var def = urpSo.FindProperty("m_DefaultRendererIndex");
                if (def != null) def.intValue = 0;
                urpSo.ApplyModifiedPropertiesWithoutUndo();
            }
            urp.supportsHDR = true;
            urp.msaaSampleCount = 1;
            urp.renderScale = 1f;
            urp.supportsCameraDepthTexture = false;
            urp.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp;
            int cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(cur, false);
            AssetDatabase.SaveAssets();
        }

        static Material SpriteMaterial(string name, string shaderName)
        {
            string path = G + "Settings/" + name + ".mat";
            var sh = Shader.Find(shaderName);
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) { if (m.shader != sh) { m.shader = sh; EditorUtility.SetDirty(m); } return m; }
            m = new Material(sh) { name = name };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Post-processing look of the game scene. Values in an existing profile are kept (tune them in the asset).</summary>
        static VolumeProfile PostProfile()
        {
            string path = G + "Settings/PostFX.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent
            {
                var c = profile.Add<T>(true);
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            var bloom = Add<Bloom>();
            bloom.threshold.Override(0.95f); bloom.intensity.Override(0.55f); bloom.scatter.Override(0.6f);
            var vig = Add<Vignette>();
            vig.intensity.Override(0.3f); vig.smoothness.Override(0.45f);
            var col = Add<ColorAdjustments>();
            col.contrast.Override(8f); col.saturation.Override(6f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ------------------------------------------------------------------ input

        static InputActionAsset InputActions()
        {
            string path = G + "Settings/GameInput.inputactions";
            string B(string action, string p) => "{\"name\":\"\",\"id\":\"" + Guid.NewGuid() + "\",\"path\":\"" + p + "\",\"interactions\":\"\",\"processors\":\"\",\"groups\":\"\",\"action\":\"" + action + "\",\"isComposite\":false,\"isPartOfComposite\":false}";
            string Part(string name, string p) => "{\"name\":\"" + name + "\",\"id\":\"" + Guid.NewGuid() + "\",\"path\":\"" + p + "\",\"interactions\":\"\",\"processors\":\"\",\"groups\":\"\",\"action\":\"Move\",\"isComposite\":false,\"isPartOfComposite\":true}";
            string Composite(string name) => "{\"name\":\"" + name + "\",\"id\":\"" + Guid.NewGuid() + "\",\"path\":\"2DVector\",\"interactions\":\"\",\"processors\":\"\",\"groups\":\"\",\"action\":\"Move\",\"isComposite\":true,\"isPartOfComposite\":false}";
            string A(string name, string type, string ctrl) => "{\"name\":\"" + name + "\",\"type\":\"" + type + "\",\"id\":\"" + Guid.NewGuid() + "\",\"expectedControlType\":\"" + ctrl + "\",\"processors\":\"\",\"interactions\":\"\",\"initialStateCheck\":" + (type == "Value" ? "true" : "false") + "}";
            var actions = new List<string>
            {
                A("Move", "Value", "Vector2"), A("Jump", "Button", "Button"), A("Attack", "Button", "Button"), A("Use", "Button", "Button"),
                A("Swap", "Button", "Button"), A("Interact", "Button", "Button"), A("Walk", "Button", "Button"), A("Pause", "Button", "Button"), A("Inventory", "Button", "Button"), A("Dash", "Button", "Button"), A("Map", "Button", "Button"),
            };
            var bindings = new List<string>
            {
                // W A S D are the keys of the Move slots (KeyBindings); the arrow keys move too, as extras
                Composite("WASD"), Part("up", "<Keyboard>/w"), Part("down", "<Keyboard>/s"), Part("left", "<Keyboard>/a"), Part("right", "<Keyboard>/d"),
                Composite("Arrows"), Part("up", "<Keyboard>/upArrow"), Part("down", "<Keyboard>/downArrow"), Part("left", "<Keyboard>/leftArrow"), Part("right", "<Keyboard>/rightArrow"),
                B("Move", "<Gamepad>/leftStick"), B("Move", "<Gamepad>/dpad"),
                B("Jump", "<Keyboard>/space"), B("Jump", "<Gamepad>/buttonNorth"),
                B("Attack", "<Mouse>/leftButton"), B("Attack", "<Gamepad>/buttonWest"),
                B("Use", "<Mouse>/rightButton"), B("Use", "<Gamepad>/rightTrigger"),
                B("Swap", "<Keyboard>/tab"), B("Swap", "<Gamepad>/rightShoulder"),
                B("Interact", "<Keyboard>/e"), B("Interact", "<Gamepad>/buttonEast"),
                B("Dash", "<Keyboard>/leftShift"), B("Dash", "<Gamepad>/buttonEast"),
                B("Walk", "<Keyboard>/leftCtrl"), B("Walk", "<Gamepad>/leftShoulder"),
                B("Map", "<Keyboard>/m"), B("Map", "<Gamepad>/leftShoulder"),       // (held: the map, if one is carried - the same shoulder as walking slowly)
                B("Pause", "<Keyboard>/escape"), B("Pause", "<Keyboard>/p"), B("Pause", "<Gamepad>/select"),
                B("Inventory", "<Keyboard>/i"), B("Inventory", "<Gamepad>/start"),
                // Pads the Input System does not know by name (it has layouts for Xbox, PlayStation and Switch pads; any
                // other USB pad comes in as a plain joystick with numbered buttons). The numbers follow the layout most
                // of those pads share: 1 left face button, 2 bottom, 3 right, 4 top, 5 / 6 the shoulders, 7 / 8 the
                // triggers, 9 select, 10 start - so every action sits where it does on a known pad.
                B("Move", "<Joystick>/stick"), B("Move", "<Joystick>/hat"),
                B("Jump", "<Joystick>/button4"), B("Attack", "<Joystick>/trigger"),
                B("Use", "<Joystick>/button8"), B("Swap", "<Joystick>/button6"),
                B("Interact", "<Joystick>/button3"), B("Dash", "<Joystick>/button3"),
                B("Walk", "<Joystick>/button5"), B("Map", "<Joystick>/button5"),
                B("Pause", "<Joystick>/button9"), B("Inventory", "<Joystick>/button10"),
            };
            string json = "{\n\"name\":\"GameInput\",\n\"maps\":[{\"name\":\"Player\",\"id\":\"" + Guid.NewGuid() + "\",\"actions\":[" +
                          string.Join(",", actions) + "],\"bindings\":[" + string.Join(",", bindings) + "]}],\n\"controlSchemes\":[]\n}";
            File.WriteAllText(path, json);   // always regenerated so new actions are never missing
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        }

        // ------------------------------------------------------------------ animations

        static SpriteAnim Anim(string name, Sprite[] frames, float fps, bool loop = true)
        {
            var a = LoadOrCreate<SpriteAnim>(G + "Animations/" + name + ".asset");
            a.frames = frames; a.fps = fps; a.loop = loop;
            EditorUtility.SetDirty(a);
            anims[name] = a;
            return a;
        }

        static Sprite[] F(params string[] rel)
        {
            var a = new Sprite[rel.Length];
            for (int i = 0; i < rel.Length; i++) a[i] = ArtGenerator.S(rel[i]);
            return a;
        }

        static void CreateAnims()
        {
            anims.Clear();
            const string p = "Sprites/Player/";
            Anim("player_idle", F(p + "idle_0", p + "idle_1"), 1.6f);
            Anim("player_run", ArtGenerator.Frames(p + "run", 4), 12f);
            Anim("player_jump", F(p + "jump_0"), 1);
            Anim("player_fall", F(p + "fall_0"), 1);
            Anim("player_crouch", F(p + "crouch_0"), 1);
            Anim("player_crawl", ArtGenerator.Frames(p + "crawl", 2), 6f);
            Anim("player_climb", ArtGenerator.Frames(p + "climb", 2), 8f);
            Anim("player_hang", F(p + "hang_0"), 1);
            Anim("player_vine", ArtGenerator.Frames(p + "vine", 2), 6f);
            Anim("player_whip", ArtGenerator.Frames(p + "whip", 2), 10f, false);
            Anim("player_throw", F(p + "throw_0"), 1);
            Anim("player_stunned", ArtGenerator.Frames(p + "stunned", 2), 6f);
            Anim("player_dead", F(p + "dead_0"), 1);
            Anim("player_lookup", F(p + "lookup_0"), 1);
            const string e = "Sprites/Enemies/";
            Anim("snake_walk", ArtGenerator.Frames(e + "snake", 2), 4f);
            Anim("bat_hang", F(e + "bat_2"), 1); Anim("bat_fly", F(e + "bat_0", e + "bat_1"), 10f);
            Anim("emberbat_hang", F(e + "emberbat_2"), 1); Anim("emberbat_fly", F(e + "emberbat_0", e + "emberbat_1"), 12f);
            Anim("spider_hang", F(e + "spider_2"), 1); Anim("spider_idle", F(e + "spider_0"), 1); Anim("spider_jump", F(e + "spider_1"), 1);
            Anim("toad_idle", F(e + "toad_0"), 1); Anim("toad_jump", F(e + "toad_1"), 1);
            Anim("brute_walk", F(e + "brute_0", e + "brute_1"), 4f); Anim("brute_charge", F(e + "brute_2"), 1); Anim("brute_dazed", F(e + "brute_3"), 1);
            Anim("wraith_float", ArtGenerator.Frames(e + "wraith", 2), 3f);
            Anim("frostbat_hang", F(e + "frostbat_2"), 1); Anim("frostbat_fly", F(e + "frostbat_0", e + "frostbat_1"), 10f);
            Anim("gearbat_hang", F(e + "gearbat_2"), 1); Anim("gearbat_fly", F(e + "gearbat_0", e + "gearbat_1"), 10f);
            Anim("penguin_idle", F(e + "penguin_0"), 1); Anim("penguin_windup", F(e + "penguin_1"), 1); Anim("penguin_slide", F(e + "penguin_2"), 1);
            Anim("yeti_idle", F(e + "yeti_0"), 1); Anim("yeti_throw", F(e + "yeti_1"), 1);
            Anim("eggsac_pulse", F(e + "eggsac_0", e + "eggsac_1"), 3f);
            Anim("snakeegg_pulse", F(e + "snakeegg_0", e + "snakeegg_1"), 3f);
            Anim("sporepod_pulse", F(e + "sporepod_0", e + "sporepod_1"), 3f);
            // Gearworks
            Anim("sentry_walk", F(e + "sentry_0", e + "sentry_1"), 4f); Anim("sentry_jab", F(e + "sentry_2"), 1);
            Anim("drone_hover", F(e + "drone_0", e + "drone_1"), 14f); Anim("drone_aim", F(e + "drone_2", e + "drone_1"), 14f);
            Anim("beetle_walk", F(e + "beetle_0", e + "beetle_1"), 9f); Anim("beetle_primed", F(e + "beetle_2", e + "beetle_1"), 14f);
            // Shardlight Geode
            Anim("shardling_walk", F(e + "shardling_0", e + "shardling_1"), 5f); Anim("shardling_rush", F(e + "shardling_2"), 1);
            Anim("shardlet_walk", F(e + "shardlet_0", e + "shardlet_1"), 9f);
            Anim("glint_hang", F(e + "glint_2"), 1); Anim("glint_fly", F(e + "glint_0", e + "glint_1"), 11f);
            foreach (var mk in ArtGenerator.MimicDisguises) { Anim("mimic_" + mk.key + "_dormant", F(mk.sprite), 1); Anim("mimic_" + mk.key + "_awake", F("Sprites/Mimic/" + mk.key + "_0", "Sprites/Mimic/" + mk.key + "_1"), 7f); }
            // Drowned Grotto
            Anim("piranha_swim", F(e + "piranha_0", e + "piranha_1"), 6f); Anim("piranha_bite", F(e + "piranha_2"), 1);
            Anim("jelly_pulse", F(e + "jelly_0", e + "jelly_1"), 2.5f);
            Anim("crab_walk", F(e + "crab_0", e + "crab_1"), 8f); Anim("crab_claws", F(e + "crab_2"), 1);
            // Briarwood Canopy
            Anim("monkey_walk", F(e + "monkey_0", e + "monkey_1"), 7f); Anim("monkey_throw", F(e + "monkey_2"), 1);
            Anim("shrike_fly", F(e + "shrike_0", e + "shrike_1"), 12f); Anim("shrike_dart", F(e + "shrike_2"), 1);
            Anim("leaflurk_walk", F(e + "leaflurk_0", e + "leaflurk_1"), 5f); Anim("leaflurk_lash", F(e + "leaflurk_2"), 1);
            // Waxhive
            Anim("bee_fly", F(e + "bee_0", e + "bee_1"), 14f); Anim("bee_dart", F(e + "bee_2"), 1);
            Anim("honeygrub_crawl", F(e + "honeygrub_0", e + "honeygrub_1"), 4f); Anim("honeygrub_roll", F(e + "honeygrub_2"), 1);
            Anim("soldierbee_fly", F(e + "soldierbee_0", e + "soldierbee_1"), 12f); Anim("soldierbee_plunge", F(e + "soldierbee_2"), 1);
            // Sandsunk Tombs
            Anim("quicksand_flow", F("Sprites/Props/quicksand_0", "Sprites/Props/quicksand_1"), 1.6f);
            Anim("scarab_walk", F(e + "scarab_0", e + "scarab_1"), 12f);
            Anim("mummy_walk", F(e + "mummy_0", e + "mummy_1"), 3f); Anim("mummy_grab", F(e + "mummy_2"), 1);
            Anim("sandworm_mound", F(e + "sandworm_0"), 1); Anim("sandworm_out", F(e + "sandworm_1", e + "sandworm_2"), 3f);
            // Sporegloom
            Anim("puffshroom_walk", F(e + "puffshroom_0", e + "puffshroom_1"), 4f); Anim("puffshroom_swell", F(e + "puffshroom_2"), 1); Anim("puffshroom_deflated", F(e + "puffshroom_3"), 1);
            Anim("moth_hang", F(e + "moth_2"), 1); Anim("moth_fly", F(e + "moth_0", e + "moth_1"), 14f);
            Anim("lurecap_dormant", F(e + "lurecap_0"), 1); Anim("lurecap_idle", F(e + "lurecap_1"), 1); Anim("lurecap_jump", F(e + "lurecap_2"), 1);
            const string bo = "Sprites/Bosses/";
            Anim("venom_fly", F(bo + "venom_0", bo + "venom_1"), 10f);
            Anim("shock_run", F(bo + "shock_0", bo + "shock_1"), 12f);
            Anim("magmawave_run", F(bo + "magmawave_0", bo + "magmawave_1", bo + "magmawave_2"), 14f);
            Anim("clotburst", F(bo + "clotburst_0", bo + "clotburst_1", bo + "clotburst_2"), 14f, false);
            Anim("broodmother_idle", F(bo + "broodmother_0"), 1); Anim("broodmother_walk", F(bo + "broodmother_3", bo + "broodmother_4", bo + "broodmother_5", bo + "broodmother_6"), 10f); Anim("broodmother_jump", F(bo + "broodmother_1"), 1); Anim("broodmother_fall", F(bo + "broodmother_2"), 1);
            Anim("forgebrute_walk", F(bo + "forgebrute_0", bo + "forgebrute_1"), 4f); Anim("forgebrute_charge", F(bo + "forgebrute_2"), 1); Anim("forgebrute_dazed", F(bo + "forgebrute_3"), 1);
            Anim("yetiking_idle", F(bo + "yetiking_0"), 1); Anim("yetiking_throw", F(bo + "yetiking_1"), 1); Anim("yetiking_crouch", F(bo + "yetiking_2"), 1); Anim("yetiking_slide", F(bo + "yetiking_3"), 1);
            Anim("stormhawk_fly", F(bo + "stormhawk_0", bo + "stormhawk_1"), 6f); Anim("stormhawk_dive", F(bo + "stormhawk_2"), 1);
            for (int ek = 0; ek < 2; ek++)
            {
                string es = bo + "eclipseshell_" + ek + "_", en = ek == 0 ? "" : "_cracked";
                Anim("eclipseshell_idle" + en, F(es + "0"), 1); Anim("eclipseshell_windup" + en, F(es + "1"), 1); Anim("eclipseshell_charge" + en, F(es + "2"), 1);
                Anim("eclipseshell_walk" + en, F(es + "3", es + "0", es + "4", es + "0"), 5f);
            }
            Anim("eclipseshell_open", F(bo + "eclipseshell_open"), 1);
            Anim("eclipseshell_fire", F(bo + "eclipseshell_fire_0", bo + "eclipseshell_fire_1"), 12f);
            Anim("eclipseshell_ignite", F(bo + "eclipseshell_ignite_0", bo + "eclipseshell_ignite_1", bo + "eclipseshell_ignite_2"), 5f, false);      // (three pictures in the 0.6 s of the tell)
            Anim("eclipsecore", F(bo + "eclipsecore_0", bo + "eclipsecore_1"), 6f); Anim("eclipsecore_cast", F(bo + "eclipsecore_cast"), 1); Anim("eclipsecore_open", F(bo + "eclipsecore_open"), 1);
            Anim("sunslash", F(bo + "sunslash_0", bo + "sunslash_1", bo + "sunslash_2"), 14f);
            Anim("sunwave", F(bo + "sunwave_0", bo + "sunwave_1"), 12f);
            Anim("sunstake", F(bo + "sunstake_0", bo + "sunstake_1"), 6f);
            Anim("sunblast", F(bo + "sunblast_0", bo + "sunblast_1", bo + "sunblast_2", bo + "sunblast_3"), 14f);
            Anim("sunburst", F(bo + "sunburst_0", bo + "sunburst_1", bo + "sunburst_2", bo + "sunburst_3"), 12f);
            Anim("gearwyrm_idle", F(bo + "gearwyrm_0"), 1); Anim("gearwyrm_open", F(bo + "gearwyrm_1"), 1);
            Anim("facet_idle", F(bo + "facet_0"), 1); Anim("facet_strike", F(bo + "facet_1"), 1); Anim("facet_cracked", F(bo + "facet_2"), 1);
            Anim("dunequeen_idle", F(bo + "dunequeen_0"), 1); Anim("dunequeen_rear", F(bo + "dunequeen_1"), 1); Anim("dunequeen_mound", F(bo + "dunequeen_2"), 1);
            Anim("sporeheart_beat", F(bo + "sporeheart_0", bo + "sporeheart_1"), 2.4f); Anim("sporeheart_swell", F(bo + "sporeheart_2"), 1);
            Anim("hawk_fly", F(e + "hawk_0", e + "hawk_1"), 7f);
            Anim("hawk_dive", F(e + "hawk_2"), 1);
            Anim("keeper_idle", ArtGenerator.Frames("Sprites/Shopkeeper/idle", 2), 1.5f);
            Anim("keeper_angry", ArtGenerator.Frames("Sprites/Shopkeeper/angry", 2), 6f);
            Anim("bomb_idle", F("Sprites/Items/bomb_0"), 1);
            Anim("bomb_lit", F("Sprites/Items/bomb_1", "Sprites/Items/bomb_2"), 8f);
            Anim("gearwreck_idle", F("Sprites/Items/gearwreck_0"), 1);
            Anim("gearwreck_lit", F("Sprites/Items/gearwreck_1", "Sprites/Items/gearwreck_2"), 8f);
            Anim("flame", ArtGenerator.Frames("Sprites/Traps/flame", 3), 14f);
            Anim("explosion", ArtGenerator.Frames("Center/explosion", 6), 18f, false);
            // boss counter-attack effects (played once over the boss's head)
            foreach (var fxName in new[] { "bite", "buck", "frost", "gust" })
                Anim("cfx_" + fxName, ArtGenerator.Frames("Center/cfx_" + fxName, 4), 13f, false);
        }

        // ------------------------------------------------------------------ tiles

        static TileBase MakeTile(string area, string rel)
        {
            string path = $"{G}Tiles/{area}/{Path.GetFileName(rel)}.asset";
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), $"{G}Tiles/{area}"));
            var t = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (t == null) { t = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(t, path); }
            t.sprite = ArtGenerator.S(rel);
            t.colliderType = Tile.ColliderType.None;
            t.color = Color.white;
            EditorUtility.SetDirty(t);
            return t;
        }

        static Dictionary<string, TileSet> CreateTileSets()
        {
            var result = new Dictionary<string, TileSet>();
            // "Village" is the Frost art used in the open: the snow of Brindlemoor under the night sky
            foreach (var setName in new[] { "Mossroot", "Emberdeep", "Vault", "Sunfall", "Frost", "Sporegloom", "Gearworks", "Sandsunk", "Geode", "Grotto", "Briarwood", "Waxhive", "Caldera", "Mirrormere", "MirrormereBelow", "Hours", "Wyrmgut", "Village" })
            {
                string area = setName == "Village" ? "Frost" : setName;
                string d = "Tiles/" + area + "/";
                var ts = LoadOrCreate<TileSet>($"{G}Data/TileSet_{setName}.asset");
                ts.dirt = new TileBase[32];
                for (int v = 0; v < 2; v++) for (int m = 0; m < 16; m++) ts.dirt[m + 16 * v] = MakeTile(area, $"{d}dirt_{m:00}_{v}");
                ts.bedrock = new TileBase[16];
                for (int m = 0; m < 16; m++) ts.bedrock[m] = MakeTile(area, $"{d}bedrock_{m:00}");
                ts.brick = new TileBase[16];
                for (int m = 0; m < 16; m++) ts.brick[m] = MakeTile(area, $"{d}brick_{m:00}");
                ts.background = new TileBase[4];
                for (int v = 0; v < 4; v++) ts.background[v] = MakeTile(area, $"{d}bg_{v}");
                ts.shopBackground = MakeTile("Common", "Tiles/Common/bg_shop");
                ts.platform = MakeTile(area, d + "platform");
                ts.ladder = MakeTile(area, d + "ladder");
                ts.spikes = MakeTile(area, d + "spikes");
                ts.trapBlock = System.Array.IndexOf(ArtGenerator.NoArrowTraps, area) < 0 ? MakeTile(area, d + "trapblock") : null;
                ts.ventBlock = MakeTile("Common", "Tiles/Common/ventblock");
                ts.rubble = MakeTile(area, d + "rubble");
                ts.goldOverlay = MakeTile("Common", "Tiles/Common/gold_overlay");
                ts.gemOverlay = MakeTile("Common", "Tiles/Common/gem_overlay");
                ts.shade = new TileBase[16];
                for (int m = 0; m < 16; m++) ts.shade[m] = MakeTile("Common", $"Tiles/Common/shade_{m:00}");
                ts.decorFloor = new TileBase[4];
                for (int i = 0; i < 4; i++) ts.decorFloor[i] = MakeTile(area, $"{d}decor_floor_{i}");
                ts.decorCeiling = new TileBase[3];
                for (int i = 0; i < 3; i++) ts.decorCeiling[i] = MakeTile(area, $"{d}decor_ceiling_{i}");
                ts.outdoor = setName == "Sunfall" || setName == "Village";
                ts.openAir = setName == "Briarwood";
                EditorUtility.SetDirty(ts);
                result[setName] = ts;
            }
            return result;
        }

        static PixelFont CreatePixelFont()
        {
            var f = LoadOrCreate<PixelFont>(G + "Data/PixelFont.asset");
            f.characters = ArtGenerator.FontChars;
            f.glyphs = new Sprite[f.characters.Length];
            for (int i = 0; i < f.characters.Length; i++) f.glyphs[i] = ArtGenerator.S($"Font/glyph_{i:00}");
            f.advance = 4f / 16f;
            EditorUtility.SetDirty(f);
            return f;
        }

        static SfxLibrary CreateSfxLibrary()
        {
            var lib = LoadOrCreate<SfxLibrary>(G + "Data/SfxLibrary.asset");
            var vol = new Dictionary<string, float>
            {
                ["fuse"] = 0.35f, ["coin"] = 0.6f, ["land"] = 0.5f, ["jump"] = 0.45f, ["grab"] = 0.5f, ["climb"] = 0.4f,
                ["explosion"] = 1.2f, ["menu_select"] = 0.5f, ["rumble"] = 0.6f, ["warning"] = 0.9f, ["wraith"] = 1f,
            };
            // what is heard further than the usual reach (AudioManager.HearRange, about the screen): a blast, the
            // ground shaking, a boss across its hall
            var reach = new Dictionary<string, float>
            {
                ["explosion"] = 24f, ["collapse"] = 22f, ["rumble"] = 20f, ["crusher_slam"] = 16f, ["crusher_warn"] = 14f,
                ["boss_roar_big"] = 20f, ["boss_hurt"] = 20f, ["boss_death"] = 24f, ["boss_leap"] = 18f,
                ["yeti_roar"] = 20f, ["bull_bellow"] = 20f, ["eclipse_roar"] = 20f, ["eclipse_tell"] = 20f, ["kraken_bellow"] = 20f,
                ["steam_horn"] = 20f, ["gear_grind"] = 18f, ["crystal_groan"] = 20f, ["queen_screech"] = 20f, ["tomb_moan"] = 20f,
                ["shroom_groan"] = 20f, ["heart_throb"] = 18f, ["spider_hiss"] = 18f, ["hawk_screech"] = 16f,
                ["wraith"] = 24f,
            };
            var old = new Dictionary<string, SfxLibrary.Entry>();
            foreach (var e in lib.sounds) if (e != null && e.id != null) old[e.id] = e;
            lib.sounds.Clear();
            foreach (var id in AudioGenerator.SfxIds)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioGenerator.Root}Sfx/{id}.wav");
                // a sound's volume and reach are written when it first comes in; the library is the truth after that
                var e = old.TryGetValue(id, out var o) ? o : new SfxLibrary.Entry { id = id, volume = vol.TryGetValue(id, out var v) ? v : 0.8f,
                                                                                   hearRange = reach.TryGetValue(id, out var r) ? r : 0f };
                e.clips = new[] { clip };
                lib.sounds.Add(e);
            }
            // the same for the music: a piece's volume is written when it first comes in
            var oldMusic = new Dictionary<string, SfxLibrary.Music>();
            foreach (var m in lib.music) if (m != null && m.id != null) oldMusic[m.id] = m;
            lib.music.Clear();
            foreach (var id in AudioGenerator.MusicIds)
            {
                var m = oldMusic.TryGetValue(id, out var om) ? om : new SfxLibrary.Music { id = id, volume = id == "title" ? 0.6f : 0.55f };
                m.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioGenerator.Root}Music/{id}.wav");
                lib.music.Add(m);
            }
            // a sound the code plays that has no file would be silence: said loudly here; and a sound nothing names (the
            // game's scripts, or this builder handing it out) is a forgotten file: said too
            var named = new System.Text.StringBuilder(System.IO.File.ReadAllText(G + "Editor/ProjectBuilder.cs"));
            foreach (var f in System.IO.Directory.GetFiles(G + "Scripts", "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string text = System.IO.File.ReadAllText(f);
                named.Append(text);
                foreach (System.Text.RegularExpressions.Match mm in System.Text.RegularExpressions.Regex.Matches(text, "(?:Sfx\\.Play(?:UI)?|Instance\\.Play|[sS]fx =)\\(?\\s*\"([a-z_0-9]+)\""))
                    if (!AudioGenerator.SfxIds.Contains(mm.Groups[1].Value)) Debug.LogError($"[Audio] {System.IO.Path.GetFileName(f)} plays \"{mm.Groups[1].Value}\", which has no sound");
            }
            string all = named.ToString();
            foreach (var id in AudioGenerator.SfxIds)
                if (!all.Contains("\"" + id + "\"") && !all.Contains("/" + id + ".wav"))
                    Debug.LogWarning($"[Audio] Sfx/{id}.wav is never played: use it, or delete it and its line in AudioGenerator");
            EditorUtility.SetDirty(lib);
            return lib;
        }

        // ------------------------------------------------------------------ configs

        static GameConfig CreateConfigs(Dictionary<string, TileSet> ts, SfxLibrary sfx)
        {
            // Everything below follows one rule: the builder writes a value when it makes the asset (or the entry in a
            // list), never again. From then on the asset is the truth and a designer tunes it in the Inspector; a change
            // meant for everyone's copy of an asset that exists is a numbered step in DataMigrations.
            var player = LoadOrCreate<PlayerConfig>(G + "Data/PlayerConfig.asset", out bool newPlayer);
            if (newPlayer)
            {
                // the slingshot first: the first of the starting gear is what a run begins with in hand (RunState.NewRun)
                player.startingGear = new[] { "slingshot", "bomb", "rope", "recall" };
                EditorUtility.SetDirty(player);
            }
            // the people of Brindlemoor (Villagers.All reads this asset)
            var villagers = LoadOrCreate<VillagerCatalog>(G + "Resources/" + VillagerCatalog.ResourceName + ".asset", out bool newVillagers);
            if (newVillagers)
            {
                villagers.villagers = Villagers.FirstVillagers();
                EditorUtility.SetDirty(villagers);
                AssetDatabase.SaveAssets();
            }

            // The shop's offers, written when the asset is made (each with its icon, slot,
            // modifiers and blueprint price); from then on ShopConfig is the truth - prices, texts and stats are tuned
            // in the Inspector. To change a shipped offer for everyone, add a step to DataMigrations.
            var shop = LoadOrCreate<ShopConfig>(G + "Data/ShopConfig.asset", out bool newShop);
            var icons = new Dictionary<string, string>
            {
                ["iceboots"] = "Sprites/Items/iceboots", ["warmcoat"] = "Sprites/Items/warmcoat", ["sporemask"] = "Sprites/Items/sporemask", ["heavyboots"] = "Sprites/Items/heavyboots", ["magnetcharm"] = "Sprites/Items/magnetcharm", ["lantern"] = "Sprites/Items/lantern",
                ["bombs"] = "Sprites/Items/bombbag", ["ropes"] = "Sprites/Items/ropepile", ["heart"] = "Sprites/Items/heart", ["heart3"] = "Sprites/Items/healflask", ["heartfull"] = "Sprites/Items/elixir",
                ["springboots"] = "Sprites/Items/springboots", ["ironwhip"] = "Sprites/Items/ironwhip", ["compass"] = "Sprites/Items/compass",
                ["blastpowder"] = "Sprites/Items/blastpowder",
            };
            icons["dampener"] = "Sprites/Items/dampener"; icons["truthlens"] = "Sprites/Items/truthlens";
            icons["sandstriders"] = "Sprites/Items/sandstriders"; icons["wardscarab"] = "Sprites/Items/wardscarab";
            icons["flippers"] = "Sprites/Items/flippers"; icons["divinghelm"] = "Sprites/Items/divinghelm";
            icons["briargloves"] = "Sprites/Items/briargloves"; icons["vinegrip"] = "Sprites/Items/vinegrip";
            icons["beekeeperveil"] = "Sprites/Items/beekeeperveil"; icons["combhooks"] = "Sprites/Items/combhooks";
            icons["icepick"] = "Sprites/Items/icepick"; icons["sparkwrench"] = "Sprites/Items/sparkwrench"; icons["minerspick"] = "Sprites/Items/minerspick";
            icons["pebblepouch"] = "Sprites/Items/pebblepouch";
            icons["moonsilkveil"] = "Sprites/Items/moonsilkveil"; icons["quicksilverlens"] = "Sprites/Items/quicksilverlens";
            icons["pocketwatch"] = "Sprites/Items/pocketwatch"; icons["hourglasscharm"] = "Sprites/Items/hourglasscharm";
            icons["wormskincloak"] = "Sprites/Items/wormskincloak"; icons["hostcharm"] = "Sprites/Items/hostcharm";
            icons["obsidianboots"] = "Sprites/Items/obsidianboots"; icons[FrostFlaskGear.OfferId] = "Sprites/Items/frostflask";
            icons[Story.Paper] = "Sprites/Items/paper";
            icons[MapScreen.ItemId] = "Sprites/Items/map";
            icons["pebbles"] = "Sprites/Items/pebbles";
            icons["hobnailboots"] = "Sprites/Items/hobnailboots"; icons["ironcap"] = "Sprites/Items/ironcap"; icons["softsoles"] = "Sprites/Items/softsoles";
            icons["spyglass"] = "Sprites/Items/spyglass"; icons["wisp"] = "Sprites/Items/wisp";
            icons["mendingcharm"] = "Sprites/Items/mendingcharm"; icons["antidote"] = "Sprites/Items/antidote"; icons["grapplinghook"] = "Sprites/Items/grapplinghook";
            icons["climbgloves"] = "Sprites/Items/climbgloves"; icons["firecloak"] = "Sprites/Items/firecloak"; icons[Villagers.KeyLetter] = "Sprites/Items/lostletter"; icons[Villagers.KeyFlute] = "Sprites/Items/" + Villagers.KeyFlute; icons[FlareGear.OfferId] = "Sprites/Items/flarepack";
            icons["vigor"] = "Sprites/NPC/ware_vigor"; icons["lampoil"] = "Sprites/NPC/ware_lampoil";
            // what the villagers ask for the blueprints (Blueprints), in embers: the strong pieces for every area dearer,
            // an area's own piece and the consumables cheaper
            var plans = new Dictionary<string, int>
            {
                ["ironwhip"] = 4, ["springboots"] = 4, ["blastpowder"] = 3, ["hobnailboots"] = 3, ["spyglass"] = 2,
                ["iceboots"] = 2, ["lantern"] = 2, ["magnetcharm"] = 2, ["sandstriders"] = 2, ["dampener"] = 2,
                ["lampoil"] = 1, [FlareGear.OfferId] = 2, ["vigor"] = 2, ["wisp"] = 4,
                ["mendingcharm"] = 3, ["antidote"] = 2, ["grapplinghook"] = 3, ["climbgloves"] = 2, ["firecloak"] = 3,
                ["divinghelm"] = 2, ["vinegrip"] = 2, ["combhooks"] = 2, ["icepick"] = 2, ["sparkwrench"] = 2, ["minerspick"] = 2,
                ["moonsilkveil"] = 2, ["pocketwatch"] = 2, ["wormskincloak"] = 2,
            };
            void Offer(ShopOffer o)
            {
                if (!newShop) return;       // (an offer for a shop asset that exists: a DataMigrations step)
                foreach (var t in DataMigrations.ShopTexts) if (t.id == o.id) o.description = t.now;      // (its few words)
                if (o.modifiers == null) o.modifiers = new StatModifiers();
                if (o.isUpgrade && o.slot == null) o.slot = "charm";
                if (icons.TryGetValue(o.id, out var ic)) o.icon = ArtGenerator.S(ic);
                if (plans.TryGetValue(o.id, out var bp)) o.blueprintPrice = bp;
                shop.offers.Add(o);
                EditorUtility.SetDirty(shop);
            }
            Offer(new ShopOffer { id = "bombs", displayName = "Bomb Bag", price = 350, resource = Res.Bombs, amount = 3, description = "+3 bombs" });
            Offer(new ShopOffer { id = "ropes", displayName = "Rope Pile", price = 250, resource = Res.Ropes, amount = 3, description = "+3 ropes" });
            Offer(new ShopOffer { id = "heart", displayName = "Heart Tonic", price = 150, resource = Res.Health, amount = 3, description = "+3 health" });
            Offer(new ShopOffer { id = "springboots", displayName = "Spring Boots", price = 900, isUpgrade = true, slot = "feet", description = "jump about 40% higher",
                modifiers = new StatModifiers { jumpBonus = 0.17f } });
            Offer(new ShopOffer { id = "ironwhip", displayName = "Tempered Blade", price = 750, isUpgrade = true, slot = "", description = "your blade itself is tempered: 2 damage, and it reaches further",
                modifiers = new StatModifiers { whipDamageBonus = 1, whipRangeBonus = 0.45f } });
            Offer(new ShopOffer { id = "compass", displayName = "Compass", price = 450, isUpgrade = true, description = "marks the exit on screen" });
            Offer(new ShopOffer { id = "blastpowder", displayName = "Blast Powder", price = 800, isUpgrade = true, description = "bigger bomb blasts",
                modifiers = new StatModifiers { blastRadiusBonus = 0.9f } });
            // village-only wares: the Healer's draught and the Lamplighter's oil (never on the mountain shelves: not equipment)
            Offer(new ShopOffer { id = "vigor", displayName = "Heart Draught", price = 400, resource = "vigor", amount = 1, description = "+1 heart for this climb" });
            // Healing: a sip is cheap, and there is more than one size of bottle. A shelf carries one of the three.
            Offer(new ShopOffer { id = "heart3", displayName = "Healing Flask", price = 250, resource = Res.Health, amount = 5, description = "+5 health" });
            Offer(new ShopOffer { id = "heartfull", displayName = "Elixir of Dawn", price = 500, resource = Res.Health, amount = 99, description = "back to full health" });
            Offer(new ShopOffer { id = "lampoil", displayName = "Lamp Oil", price = 200, resource = "lampoil", amount = 120, description = "the Reaper comes 2 minutes later" });
            Offer(new ShopOffer { id = Story.Paper, displayName = "Sheet of Paper", price = 250, resource = Story.Paper, amount = 1,
                description = "a clean sheet and a stick of charcoal: for copying down what cannot be carried away" });
            // (no longer sold since 04/12 - every save has the map; the offer stays for its name and picture in the bag)
            Offer(new ShopOffer { id = MapScreen.ItemId, displayName = "Map", price = 500, resource = MapScreen.ItemId, amount = 1,
                description = "yours for good. Hold the map button to unfold it: it draws each level as you walk it" });
            Offer(new ShopOffer { id = "pebblepouch", displayName = "Pebble Pouch", price = 450, isUpgrade = true, slot = "charm",
                description = "carry 10 more pebbles for the slingshot", modifiers = new StatModifiers { pebbleBonus = 10 } });
            // Wearable equipment: every upgrade has a slot, and each area gets its own pieces.
            Offer(new ShopOffer { id = "iceboots", displayName = "Ice Cleats", price = 600, isUpgrade = true, slot = "feet",
                description = "spiked soles: no sliding on ice", modifiers = new StatModifiers { iceGrip = 1f } });
            Offer(new ShopOffer { id = "warmcoat", displayName = "Fur Coat", price = 650, isUpgrade = true, slot = "body",
                description = "snowballs only slow you instead of freezing you", modifiers = new StatModifiers { coldResist = 1f } });
            Offer(new ShopOffer { id = "sporemask", displayName = "Spore Mask", price = 550, isUpgrade = true, slot = "charm",
                description = "spore clouds cannot make you dizzy", modifiers = new StatModifiers { sporeResist = 1f } });
            Offer(new ShopOffer { id = "heavyboots", displayName = "Heavy Boots", price = 600, isUpgrade = true, slot = "feet",
                description = "iron soles: conveyor belts cannot carry you, a gust cannot push you on your feet, a blow throws you half as far", modifiers = new StatModifiers { beltGrip = 1f } });
            Offer(new ShopOffer { id = "magnetcharm", displayName = "Magnet Charm", price = 650, isUpgrade = true, slot = "charm",
                description = "pulls gold and gems to you, and an iron shield aside: your blade cuts through a sentry's guard", modifiers = new StatModifiers { shieldPierce = 1f, goldPull = 4f } });
            Offer(new ShopOffer { id = "lantern", displayName = "Lantern", price = 600, isUpgrade = true, slot = "charm",
                description = "your light reaches much further in the dark", modifiers = new StatModifiers { lightBonus = 0.6f } });
            // Shardlight Geode: the two things worth having there
            Offer(new ShopOffer { id = "dampener", displayName = "Dampener", price = 600, isUpgrade = true, slot = "charm",
                description = "the shards of a bursting crystal pass through you", modifiers = new StatModifiers { shardWard = 1f } });
            Offer(new ShopOffer { id = "truthlens", displayName = "Truth Lens", price = 500, isUpgrade = true, slot = "charm",
                description = "a mimic in disguise shows red, and a leaflurk hidden in the leaves shows plainly", modifiers = new StatModifiers { mimicSight = 1f } });
            // Sandsunk Tombs: the two things worth having there
            Offer(new ShopOffer { id = "sandstriders", displayName = "Sand Striders", price = 600, isUpgrade = true, slot = "feet",
                description = "wide woven soles: quicksand holds like stone, and a snowdrift does not slow you", modifiers = new StatModifiers { sandGrip = 1f } });
            Offer(new ShopOffer { id = "wardscarab", displayName = "Warding Scarab", price = 550, isUpgrade = true, slot = "charm",
                description = "nothing takes hold of you: a mummy cannot take your gold or pull you in, a leech cannot latch on", modifiers = new StatModifiers { goldWard = 1f } });
            // Drowned Grotto: the two things worth having there
            Offer(new ShopOffer { id = "flippers", displayName = "Flippers", price = 500, isUpgrade = true, slot = "feet",
                description = "webbed fins: you swim much faster", modifiers = new StatModifiers { swimBonus = 0.6f } });
            Offer(new ShopOffer { id = "divinghelm", displayName = "Diving Helm", price = 650, isUpgrade = true, slot = "body",
                description = "a brass helm: your breath lasts three times as long under water", modifiers = new StatModifiers { breathBonus = 2f } });
            // Briarwood Canopy: the two things worth having there
            Offer(new ShopOffer { id = "briargloves", displayName = "Briar Gloves", price = 500, isUpgrade = true, slot = "hand",
                description = "thick hide: brambles do nothing, a snapjaw bites 1 less", modifiers = new StatModifiers { thornGuard = 1f } });
            Offer(new ShopOffer { id = "vinegrip", displayName = "Vine Grip", price = 600, isUpgrade = true, slot = "charm",
                description = "vines are caught from further below and crossed faster", modifiers = new StatModifiers { vineReach = 0.8f } });
            // Waxhive: honey kept off, and a better grip on the honey walls
            Offer(new ShopOffer { id = "beekeeperveil", displayName = "Beekeeper's Veil", price = 500, isUpgrade = true, slot = "body",
                description = "honey and silk cannot slow you, and a glob of honey does you no harm", modifiers = new StatModifiers { honeyGuard = 1f } });
            Offer(new ShopOffer { id = "combhooks", displayName = "Comb Hooks", price = 600, isUpgrade = true, slot = "hand",
                description = "climb the honey walls faster and leap further off them", modifiers = new StatModifiers { honeyClimb = 0.6f } });
            // Frostdeep Hollows: the third piece, for the thin ice, the blocks and the gusts
            Offer(new ShopOffer { id = "icepick", displayName = "Ice Pick", price = 550, isUpgrade = true, slot = "hand",
                description = "no gust moves you - on your feet, hanging from an edge or climbing", modifiers = new StatModifiers { icePick = 1f } });
            // Gearworks: the third piece, for its machines
            Offer(new ShopOffer { id = "sparkwrench", displayName = "Spark Wrench", price = 600, isUpgrade = true, slot = "hand",
                description = "Tinkers leave your switches alone", modifiers = new StatModifiers { sparkWrench = 1f } });
            // Emberdeep Mines: the third piece - a pick for the use button (used, not worn), any rock in one blow
            Offer(new ShopOffer { id = PickGear.Id, displayName = "Miner's Pick", price = 600, isUpgrade = true, slot = "", gear = PickGear.Id,
                description = "used, not worn: one blow breaks a cell of any rock in front, above or below; 1 damage" });
            // shot for the slingshot: one of the three consumables every mountain shelf may carry from the start (Blueprints)
            Offer(new ShopOffer { id = "pebbles", displayName = "Pebble Sack", price = 100, resource = Res.Pebbles, amount = 5, description = "+5 pebbles for the slingshot" });
            // the villagers' wares: Hilde's boots and cap, Tam's soft soles, Oswin's spyglass and letter, Bera's flares
            Offer(new ShopOffer { id = "hobnailboots", displayName = "Hobnail Boots", price = 700, isUpgrade = true, slot = "feet",
                description = "iron-studded soles: a stomp does 2 damage", modifiers = new StatModifiers { stompBonus = 1 } });
            Offer(new ShopOffer { id = "ironcap", displayName = "Iron Cap", price = 550, isUpgrade = true, slot = "body",
                description = "what falls on your head does 1 less damage", modifiers = new StatModifiers { headGuard = 1f } });
            Offer(new ShopOffer { id = "softsoles", displayName = "Soft-Sole Boots", price = 600, isUpgrade = true, slot = "feet",
                description = "a fall must be 12 tiles to hurt you, not 9", modifiers = new StatModifiers { fallBonus = 3f } });
            Offer(new ShopOffer { id = "spyglass", displayName = "Spyglass", price = 500, isUpgrade = true, slot = "charm",
                description = "look up or down twice as far", modifiers = new StatModifiers { lookBonus = 1f } });
            // Maren's spirit: worn, it turns a death away once
            Offer(new ShopOffer { id = "wisp", displayName = "Hearth Wisp", price = 1200, isUpgrade = true, slot = "charm",
                description = "once, a death is turned away: you rise with 5 health", modifiers = new StatModifiers { revive = 5 } });
            // Maren's charm and vial, Tam's hook and gloves, Bera's cloak
            Offer(new ShopOffer { id = "mendingcharm", displayName = "Mending Charm", price = 900, isUpgrade = true, slot = "charm",
                description = "1 health back at the start of every level", modifiers = new StatModifiers { mend = 1 } });
            Offer(new ShopOffer { id = "antidote", displayName = "Antidote Vial", price = 500, isUpgrade = true, slot = "charm",
                description = "webs do not hold you, and venom does 1 less damage", modifiers = new StatModifiers { venomGuard = 1f } });
            Offer(new ShopOffer { id = "grapplinghook", displayName = "Grappling Hook", price = 750, isUpgrade = true, slot = "charm",
                description = "ropes fly 3 tiles higher and hang 3 tiles longer", modifiers = new StatModifiers { ropeBonus = 3 } });
            Offer(new ShopOffer { id = "climbgloves", displayName = "Climbing Gloves", price = 550, isUpgrade = true, slot = "hand",
                description = "climb ladders and ropes half as fast again", modifiers = new StatModifiers { climbBonus = 0.5f } });
            Offer(new ShopOffer { id = "firecloak", displayName = "Fire Cloak", price = 700, isUpgrade = true, slot = "body",
                description = "flame vents, lava vents and burning ground do not hurt you", modifiers = new StatModifiers { fireGuard = 1f } });
            // Cinderfall Caldera: lava costs 1 less, and a bridge to throw
            Offer(new ShopOffer { id = "obsidianboots", displayName = "Obsidian Boots", price = 650, isUpgrade = true, slot = "feet",
                description = "soles of volcanic glass: you walk on lava as on stone", modifiers = new StatModifiers { lavaGuard = 1f } });
            Offer(new ShopOffer { id = FrostFlaskGear.OfferId, displayName = "Frost Flasks", price = 450, resource = FrostFlaskGear.AmmoId, amount = 2,
                description = "two flasks to throw: into lava, each freezes a bridge three cells wide for 8 seconds" });
            // The Mirrormere: the beams under the lake, and a look at the other world
            Offer(new ShopOffer { id = "moonsilkveil", displayName = "Moonsilk Veil", price = 600, isUpgrade = true, slot = "body",
                description = "light cannot hurt you: the waves of the moon lamps, a glint's beam, a lens's beam", modifiers = new StatModifiers { beamWard = 1f } });
            foreach (var o in DataMigrations.HoursOffers()) Offer(o);
            foreach (var o in DataMigrations.WyrmgutOffers()) Offer(o);
            Offer(new ShopOffer { id = "quicksilverlens", displayName = "Quicksilver Lens", price = 550, isUpgrade = true, slot = "charm",
                description = "the world on the other side of the Mirrormere's lake shows faintly over this one", modifiers = new StatModifiers { mirrorSight = 1f } });
            Offer(new ShopOffer { id = Villagers.KeyLetter, displayName = "Lost Letter", price = 750, resource = Villagers.KeyLetter, amount = 1,
                description = "yours for good. A level that holds a caged villager tells you so, and your map marks the cage" });
            // (500 on the mountain's scale: two embers at Pip's)
            Offer(new ShopOffer { id = Villagers.KeyFlute, displayName = "Willow Flute", price = 500, resource = Villagers.KeyFlute, amount = 1,
                description = "yours for good. Play it from the bag; the singing crystals answer it" });
            Offer(new ShopOffer { id = FlareGear.OfferId, displayName = "Flares", price = 400, resource = FlareGear.AmmoId, amount = 3,
                description = "three flares to throw: each burns red for half a minute and lights the dark" });

            var moss = LoadOrCreate<AreaConfig>(G + "Data/Area1_Mossroot.asset", out bool newMoss);
            if (newMoss)
            {
                moss.displayName = "Mossroot Caverns"; moss.areaNumber = 1; moss.musicId = "mossroot";
                moss.cameraBackground = new Color(0.08f, 0.06f, 0.05f);
                moss.groundEnemies = new[] { new WeightedId("snake", 1f) };
                moss.ceilingEnemies = new[] { new WeightedId("bat", 1f), new WeightedId("spider", 1f) };
                moss.spikes = true; moss.arrowTraps = true; moss.stalactites = true; moss.crushers = false; moss.flameVents = false;
                moss.spikeDensity = 0.035f; moss.arrowTrapDensity = 0.02f;
                moss.ambientColor = new Color(0.66f, 0.74f, 0.9f); moss.ambientIntensity = 0.58f;
                moss.torchColor = new Color(1f, 0.74f, 0.42f); moss.torchChance = 0.07f;
                moss.ambientParticles = AmbientParticles.Dust; moss.ambientParticleCount = 45;
                moss.backdropTint = new Color(0.42f, 0.36f, 0.34f);
                moss.tiles = ts["Mossroot"];
                // (05/12: the moss turtle shares the snake's floor weight - snake 1 becomes snake 1 + turtle 1 over the same
                // ground chance, so Mossroot keeps its monster count)
                moss.groundEnemies = new[] { new WeightedId("snake", 1f), new WeightedId("mossturtle", 1f) };
                moss.requiredGear = "rope";
                EditorUtility.SetDirty(moss);
            }

            var ember = LoadOrCreate<AreaConfig>(G + "Data/Area2_Emberdeep.asset", out bool newEmber);
            if (newEmber)
            {
                ember.displayName = "Emberdeep Mines"; ember.areaNumber = 2; ember.musicId = "emberdeep";
                ember.cameraBackground = new Color(0.08f, 0.03f, 0.035f);
                ember.groundEnemies = new[] { new WeightedId("toad", 2f), new WeightedId("brute", 1f) };
                ember.ceilingEnemies = new[] { new WeightedId("emberbat", 1f) };
                ember.items = new[] { new WeightedId("rock", 2f), new WeightedId("pot", 2f), new WeightedId("crate", 1.5f) };
                ember.spikes = true; ember.arrowTraps = true; ember.stalactites = false; ember.crushers = true; ember.flameVents = true;
                ember.spikeDensity = 0.03f; ember.arrowTrapDensity = 0.012f; ember.groundEnemyChance = 0.5f; ember.ceilingEnemyChance = 0.45f;
                ember.goldVeinChance = 0.045f; ember.gemVeinChance = 0.012f;
                ember.ambientColor = new Color(0.95f, 0.62f, 0.52f); ember.ambientIntensity = 0.55f;
                ember.torchColor = new Color(1f, 0.6f, 0.3f); ember.torchChance = 0.05f;
                ember.ambientParticles = AmbientParticles.Embers; ember.ambientParticleCount = 35;
                ember.backdropTint = new Color(0.5f, 0.24f, 0.2f);
                ember.tiles = ts["Emberdeep"];
                ember.requiredGear = "bomb";
                // Emberdeep made over (04/12): a working mine to bring down and blow up. Timber props under loose roof, gas
                // pockets fire sets off (one sits in the rubble of a gate: fire opens it as well as a bomb), mine torches to
                // carry the fire, ore carts to send along their rails, winch lifts up to vaults, tripwire charges; Miners
                // that dig through earth to you, mine rats in packs, cave bats. Its fire creatures go to the lava biome to
                // come (the flame vents stay, fewer: they light the gas). Crushers, brutes, spikes and arrows stay.
                ember.requiredGear = "bomb"; ember.gatesByLevel = new[] { 1, 1, 2 };
                ember.groundEnemies = new[] { new WeightedId("miner", 2f), new WeightedId("brute", 1f), new WeightedId("minerat", 1.5f) };
                ember.ceilingEnemies = new[] { new WeightedId("kobold", 1f) };     // (04/12: the kobold takes the plain bat's place)
                ember.flameVents = true; ember.crushers = true; ember.flameVentShare = 0.5f;
                ember.timberChance = 0.9f; ember.gasPocketChance = 0.05f; ember.oreCartChance = 0.25f; ember.tripwireChance = 0.3f; ember.ratPackChance = 0.7f;
                ember.shopFeatured = new[] { "firecloak", "minerspick" };
                EditorUtility.SetDirty(ember);
            }

            var sunfall = LoadOrCreate<AreaConfig>(G + "Data/Area4_Sunfall.asset", out bool newSun);
            if (newSun)
            {
                sunfall.displayName = "Sunfall Cliffs"; sunfall.areaNumber = 4; sunfall.musicId = "sunfall";
                sunfall.cameraBackground = new Color(0.19f, 0.27f, 0.55f);
                sunfall.outdoor = true; sunfall.skyRows = 7; sunfall.roomsX = 4; sunfall.roomsY = 3; sunfall.treeChance = 0.3f;
                sunfall.groundEnemies = new[] { new WeightedId("snake", 1f), new WeightedId("toad", 1f) };
                sunfall.ceilingEnemies = new[] { new WeightedId("bat", 1f) };
                sunfall.airEnemies = new[] { new WeightedId("hawk", 1f) };
                sunfall.airEnemiesPerLevel = 2f;
                sunfall.spikes = true; sunfall.arrowTraps = true; sunfall.stalactites = false; sunfall.crushers = false; sunfall.flameVents = false;
                sunfall.spikeDensity = 0.03f; sunfall.arrowTrapDensity = 0.012f;
                sunfall.requiredGear = "glider"; sunfall.grantGear = "glider";
                sunfall.ambientColor = new Color(1f, 0.95f, 0.88f); sunfall.ambientIntensity = 0.92f;
                sunfall.playerLightIntensity = 0.25f; sunfall.torchChance = 0f;
                sunfall.ambientParticles = AmbientParticles.Pollen; sunfall.ambientParticleCount = 30;
                // The cliffs are a climb: enter at the bottom, leave at the top, the path goes up as well as sideways.
                sunfall.pathUp = 2f; sunfall.pathSide = 3f; sunfall.pathDown = 0.3f; sunfall.pathStartBottom = true;
                sunfall.roomsX = 4; sunfall.roomsY = 4;
                sunfall.tiles = ts["Sunfall"];
                // (05/12: the borrowed creatures go, one for one by weight - the mountain goat for the snake, the marmot for
                // the cinder toad, the wall lizard for the bat: as many creatures as before)
                sunfall.groundEnemies = new[] { new WeightedId("goat", 1f), new WeightedId("marmot", 1f) };
                sunfall.ceilingEnemies = new[] { new WeightedId("walllizard", 1f) };
                EditorUtility.SetDirty(sunfall);
            }

            var frost = LoadOrCreate<AreaConfig>(G + "Data/Area5_Frost.asset", out bool newFrost);
            if (newFrost)
            {
                frost.displayName = "Frostdeep Hollows"; frost.areaNumber = 5; frost.musicId = "frostdeep";
                frost.cameraBackground = new Color(0.05f, 0.08f, 0.14f);
                frost.groundGrip = 0.3f;
                frost.groundEnemies = new[] { new WeightedId("snake", 1f), new WeightedId("brute", 1f) };
                frost.ceilingEnemies = new[] { new WeightedId("bat", 2f), new WeightedId("spider", 1f) };
                frost.spikes = true; frost.arrowTraps = true; frost.stalactites = true; frost.crushers = false; frost.flameVents = false;
                frost.spikeDensity = 0.03f; frost.arrowTrapDensity = 0.015f; frost.ceilingHazardChance = 0.75f;
                frost.gemVeinChance = 0.014f;
                frost.requiredGear = ""; frost.gatesByLevel = new[] { 0, 0, 0 };
                frost.ambientColor = new Color(0.72f, 0.86f, 1f); frost.ambientIntensity = 0.7f;
                frost.torchColor = new Color(1f, 0.78f, 0.5f); frost.torchChance = 0.05f;
                frost.ambientParticles = AmbientParticles.Snow; frost.ambientParticleCount = 55;
                frost.backdropTint = new Color(0.4f, 0.52f, 0.72f);
                // its own creatures (also upgrades a Frost area saved before they existed)
                frost.groundEnemies = new[] { new WeightedId("penguin", 2f), new WeightedId("yeti", 1f), new WeightedId("snake", 1f) };
                frost.ceilingEnemies = new[] { new WeightedId("frostbat", 2f), new WeightedId("spider", 1f) };
                // shops in the cold sell what the cold calls for, and the first frozen level always has one
                frost.shopFeatured = new[] { "iceboots", "warmcoat" };
                frost.shopChanceByLevel = new[] { 1f, 1f, 0.5f };
                // Frostdeep made over (03/12): thin ice over spikes is its gate (keep running), gust vents blow you across the
                // ice, blocks of ice to strike sliding, snowdrifts that take a fall (a fox hiding in some); fewer arrow traps.
                frost.requiredGear = Floe.IceGate; frost.gatesByLevel = new[] { 1, 1, 2 };
                // (05/12: the walrus hunter takes the plain spider's place. The spider was a third of the ceiling spawns: the
                // ceiling chance drops by that third (the frost bats keep their number) and the same number goes to the
                // ground - its chance up, the walrus at a weight that leaves penguins, yetis and foxes as many as before)
                frost.groundEnemies = new[] { new WeightedId("penguin", 2f), new WeightedId("yeti", 1f), new WeightedId("snowfox", 1f), new WeightedId("walrus", 0.4f) };
                frost.ceilingEnemies = new[] { new WeightedId("frostbat", 2f) };
                frost.groundEnemyChance = 0.495f; frost.ceilingEnemyChance = 0.27f;
                frost.arrowTrapDensity = 0.006f;
                frost.gustVentChance = 0.05f; frost.snowdriftChance = 0.035f; frost.foxInDriftChance = 0.45f; frost.iceBlockChance = 0.02f;
                frost.shopFeatured = new[] { "iceboots", "warmcoat", "icepick" };
                frost.tiles = ts["Frost"];
                EditorUtility.SetDirty(frost);
            }

            // Brindlemoor itself: the village in the snow, at night. No enemies, no traps - the player walks through it
            // before every run and meets the people they have brought home.
            var villageArea = LoadOrCreate<AreaConfig>(G + "Data/Area0_Village.asset", out bool newVillage);
            if (newVillage)
            {
                villageArea.displayName = "Brindlemoor"; villageArea.areaNumber = 0; villageArea.musicId = "village";
                villageArea.outdoor = true; villageArea.skyRows = 0; villageArea.treeChance = 0f;
                villageArea.roomsX = 2; villageArea.roomsY = 2;
                villageArea.cameraBackground = new Color(0.04f, 0.05f, 0.12f);
                villageArea.groundEnemies = new WeightedId[0]; villageArea.ceilingEnemies = new WeightedId[0];
                villageArea.spikes = false; villageArea.arrowTraps = false; villageArea.stalactites = false;
                villageArea.ambientColor = new Color(0.62f, 0.7f, 1f); villageArea.ambientIntensity = 0.62f;
                villageArea.playerLightIntensity = 0.7f; villageArea.torchChance = 0f;
                villageArea.ambientParticles = AmbientParticles.Snow; villageArea.ambientParticleCount = 70;
                villageArea.skyTint = new Color(0.3f, 0.36f, 0.62f);
                villageArea.layoutVersion = 2;
                // a quiet night: the lamps of the houses light the street, the player carries only a little light
                villageArea.playerLightIntensity = 0.25f; villageArea.ambientIntensity = 0.55f;
                villageArea.ambientParticles = AmbientParticles.Snow; villageArea.ambientParticleCount = 170;      // it is snowing in Brindlemoor
                villageArea.tiles = ts["Village"];
                EditorUtility.SetDirty(villageArea);
            }

            // Sporegloom: a fungus forest in the dark. Almost no ambient light: the player's own light, the glowing
            // plants and the bounce mushrooms are all there is to see by. No arrow traps (unfair in the dark).
            var spore = LoadOrCreate<AreaConfig>(G + "Data/Area6_Sporegloom.asset", out bool newSpore);
            if (newSpore)
            {
                spore.displayName = "Sporegloom"; spore.areaNumber = 6; spore.musicId = "sporegloom";
                spore.cameraBackground = new Color(0.03f, 0.025f, 0.055f);
                spore.groundEnemies = new[] { new WeightedId("puffshroom", 2f), new WeightedId("lurecap", 1.5f), new WeightedId("snake", 1f) };
                spore.ceilingEnemies = new[] { new WeightedId("moth", 2f), new WeightedId("spider", 1f), new WeightedId("bat", 1f) };
                spore.spikes = true; spore.arrowTraps = false; spore.stalactites = true; spore.crushers = false; spore.flameVents = false;
                spore.spikeDensity = 0.03f; spore.arrowTrapDensity = 0f; spore.ceilingHazardChance = 0.4f;
                spore.gemVeinChance = 0.012f;
                spore.requiredGear = ""; spore.gatesByLevel = new[] { 0, 0, 0 };
                spore.bounceCapChance = 0.06f; spore.glowPlantChance = 0.12f;
                spore.shopFeatured = new[] { "sporemask" };
                spore.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                spore.ambientColor = new Color(0.55f, 0.62f, 0.95f); spore.ambientIntensity = 0.17f;
                spore.playerLightIntensity = 0.9f; spore.playerLightRadius = 5.5f;
                spore.torchChance = 0f;
                spore.ambientParticles = AmbientParticles.Pollen; spore.ambientParticleCount = 60;
                spore.backdropTint = new Color(0.3f, 0.24f, 0.44f);
                // both helpers of the dark are on every shelf here (they make the area easier; neither is needed to get through)
                spore.shopFeatured = new[] { "lantern", "sporemask" };
                spore.tiles = ts["Sporegloom"];
                // (05/12: the plain creatures go, one for one by weight - the jellycap for the spider and the bat, the spore
                // ant for the snake: each area keeps its number of creatures)
                spore.groundEnemies = new[] { new WeightedId("puffshroom", 2f), new WeightedId("lurecap", 1.5f), new WeightedId("sporeant", 1f) };
                spore.ceilingEnemies = new[] { new WeightedId("moth", 2f), new WeightedId("jellycap", 2f) };
                EditorUtility.SetDirty(spore);
            }

            // Gearworks: an old machine hall. Conveyor belts on the long floors, crushers overhead, three machines.
            var gear = LoadOrCreate<AreaConfig>(G + "Data/Area7_Gearworks.asset", out bool newGear);
            if (newGear)
            {
                gear.displayName = "Gearworks"; gear.areaNumber = 7; gear.musicId = "gearworks";
                gear.cameraBackground = new Color(0.07f, 0.06f, 0.055f);
                gear.groundEnemies = new[] { new WeightedId("sentry", 2f), new WeightedId("beetle", 2f) };
                gear.ceilingEnemies = new[] { new WeightedId("drone", 2f), new WeightedId("bat", 1f) };
                gear.items = new[] { new WeightedId("rock", 3f), new WeightedId("pot", 1f), new WeightedId("crate", 2f) };
                gear.spikes = true; gear.arrowTraps = true; gear.stalactites = false; gear.crushers = true; gear.flameVents = false;
                gear.spikeDensity = 0.025f; gear.arrowTrapDensity = 0.012f; gear.ceilingHazardChance = 0.5f;
                gear.goldVeinChance = 0.04f;
                gear.requiredGear = ""; gear.gatesByLevel = new[] { 0, 0, 0 };
                gear.conveyorChance = 0.6f;
                gear.shopFeatured = new[] { "heavyboots", "magnetcharm" };
                gear.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                gear.ambientColor = new Color(1f, 0.86f, 0.68f); gear.ambientIntensity = 0.6f;
                gear.torchColor = new Color(1f, 0.7f, 0.35f); gear.torchChance = 0.06f;
                gear.ambientParticles = AmbientParticles.Embers; gear.ambientParticleCount = 18;
                gear.backdropTint = new Color(0.42f, 0.34f, 0.26f);
                gear.sawChance = 0.45f;        // its own trap: saw blades on rails
                gear.tiles = ts["Gearworks"];
                // Gearworks made over (04/12): machines the player works. An iron door a switch opens a few seconds is its gate
                // (strike and run), rail carts over pits too wide to jump, side vaults behind a fast belt a switch turns round,
                // arc coils (some with a switch), Tinkers that set the machines back; no crushers (Emberdeep has them).
                gear.requiredGear = Works.PowerGate; gear.gatesByLevel = new[] { 1, 1, 2 };
                gear.crushers = false;
                gear.groundEnemies = new[] { new WeightedId("sentry", 2f), new WeightedId("beetle", 2f), new WeightedId("tinker", 1.5f) };
                gear.ceilingEnemies = new[] { new WeightedId("drone", 2f), new WeightedId("gearbat", 1f) };     // (04/12: the clockwork bat takes the plain bat's place, same weight)
                gear.arcCoilChance = 0.12f; gear.coilSwitchChance = 0.35f;
                gear.shopFeatured = new[] { "heavyboots", "magnetcharm", "sparkwrench" };
                EditorUtility.SetDirty(gear);
            }

            // Sandsunk Tombs: a buried tomb. Pools of quicksand in the long floors, spear plates, arrow traps in the
            // walls; scarabs in packs, mummies that take gold instead of blood, worms waiting under the floor.
            var sand = LoadOrCreate<AreaConfig>(G + "Data/Area8_Sandsunk.asset", out bool newSand);
            if (newSand)
            {
                sand.displayName = "Sandsunk Tombs"; sand.areaNumber = 8; sand.musicId = "sandsunk";
                sand.cameraBackground = new Color(0.09f, 0.07f, 0.05f);
                sand.groundEnemies = new[] { new WeightedId("scarab", 2f), new WeightedId("mummy", 1.5f), new WeightedId("sandworm", 1.5f) };
                sand.ceilingEnemies = new[] { new WeightedId("bat", 1f) };
                sand.items = new[] { new WeightedId("rock", 2f), new WeightedId("pot", 3f), new WeightedId("crate", 1f) };
                sand.spikes = true; sand.arrowTraps = true; sand.stalactites = true; sand.crushers = false; sand.flameVents = false;
                sand.spikeDensity = 0.02f; sand.arrowTrapDensity = 0.018f; sand.ceilingHazardChance = 0.3f;
                sand.goldVeinChance = 0.019f; sand.gemVeinChance = 0.003f; sand.treasureChancePath = 0.35f; sand.treasureChanceSide = 0.7f;
                sand.requiredGear = ""; sand.gatesByLevel = new[] { 0, 0, 0 };
                sand.quicksandChance = 0.55f; sand.spearChance = 0.4f;
                sand.shopFeatured = new[] { "sandstriders", "wardscarab" };
                sand.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                // a descent, like the other tombs and caverns (layout version 4)
                sand.roomsX = 6; sand.roomsY = 9;
                sand.pathAcross = false; sand.pathUp = 0f; sand.pathSide = 3f; sand.pathDown = 1f; sand.pathStartBottom = false;
                sand.branchDensity = 0.24f; sand.layoutVersion = 4;
                sand.ambientColor = new Color(1f, 0.9f, 0.7f); sand.ambientIntensity = 0.56f;
                sand.torchColor = new Color(1f, 0.72f, 0.38f); sand.torchChance = 0.07f;
                sand.ambientParticles = AmbientParticles.Dust; sand.ambientParticleCount = 26;
                sand.backdropTint = new Color(0.5f, 0.4f, 0.28f);
                // As many creatures and traps as any other area: what makes the tombs press is what each creature does.
                // (05/12: the temple cat takes the plain bat's place. The bat was every ceiling spawn: the ceiling goes empty, and
                // the cats stand on plain floor by a pass of their own (as many as the bats were), on top of the ground
                // markers' creatures - scarabs, mummies and worms keep their numbers)
                sand.groundEnemyChance = 0.45f; sand.ceilingEnemyChance = 0f; sand.extraEnemiesPerRoom = 0.25f;
                sand.groundEnemies = new[] { new WeightedId("scarab", 2f), new WeightedId("mummy", 1.5f), new WeightedId("sandworm", 2f) };
                sand.templeCatChance = 0.045f;
                sand.ceilingEnemies = new WeightedId[0];
                sand.quicksandChance = 0.55f; sand.spearChance = 0.4f; sand.arrowTrapDensity = 0.018f; sand.spikeDensity = 0.02f;
                // a softer, less yellow light on the stone
                sand.ambientColor = new Color(1f, 0.94f, 0.84f); sand.ambientIntensity = 0.58f;
                sand.torchColor = new Color(1f, 0.78f, 0.5f);
                sand.backdropTint = new Color(0.46f, 0.4f, 0.32f);
                sand.tiles = ts["Sandsunk"];
                EditorUtility.SetDirty(sand);
            }

            // Shardlight Geode: the inside of a great crystal-lined hollow. Resonant crystals in the floors, lenses in
            // the ceilings; shardlings that come apart, glints that shoot light, gems that bite.
            var geode = LoadOrCreate<AreaConfig>(G + "Data/Area9_Geode.asset", out bool newGeode);
            if (newGeode)
            {
                geode.displayName = "Shardlight Geode"; geode.areaNumber = 9; geode.musicId = "geode";
                geode.songRoom = true;          // (the singing crystals: SongCrystal)
                geode.cameraBackground = new Color(0.05f, 0.05f, 0.1f);
                geode.items = new[] { new WeightedId("rock", 3f), new WeightedId("pot", 1f), new WeightedId("crate", 1f) };
                geode.spikes = true; geode.arrowTraps = false; geode.stalactites = true; geode.crushers = false; geode.flameVents = false;
                geode.spikeDensity = 0.022f; geode.ceilingHazardChance = 0.35f;
                geode.goldVeinChance = 0.015f; geode.gemVeinChance = 0.006f; geode.treasureChancePath = 0.35f; geode.treasureChanceSide = 0.7f;
                geode.requiredGear = ""; geode.gatesByLevel = new[] { 0, 0, 0 };
                geode.shopFeatured = new[] { "dampener", "truthlens" };
                geode.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                geode.roomsX = 6; geode.roomsY = 9;
                geode.pathAcross = false; geode.pathUp = 0f; geode.pathSide = 3f; geode.pathDown = 1f; geode.pathStartBottom = false;
                geode.branchDensity = 0.24f; geode.layoutVersion = 4;
                // (a mimic in every disguise it has: together about as common as the single one used to be)
                var geodeGround = new List<WeightedId> { new WeightedId("shardling", 2f) };
                foreach (var mk in ArtGenerator.MimicDisguises) geodeGround.Add(new WeightedId("mimic_" + mk.key, 0.4f));
                geode.groundEnemies = geodeGround.ToArray();
                geode.ceilingEnemies = new[] { new WeightedId("glint", 2f), new WeightedId("bellsnail", 1f) };     // (04/12: the bell snail takes the plain bat's place, same weight)
                geode.crystalChance = 0.05f; geode.lensChance = 0.035f;
                geode.ambientColor = new Color(0.78f, 0.86f, 1f); geode.ambientIntensity = 0.46f;
                geode.torchColor = new Color(0.6f, 0.9f, 1f); geode.torchChance = 0.03f;
                geode.ambientParticles = AmbientParticles.Spirits; geode.ambientParticleCount = 22;
                geode.backdropTint = new Color(0.3f, 0.32f, 0.5f);
                geode.tiles = ts["Geode"];
                EditorUtility.SetDirty(geode);
            }

            // Drowned Grotto: caves the sea comes into. Pools in every hollow of the floor and pits in the long ones, a tide
            // that rises and falls in each of them; piranhas, jellyfish, crabs on the banks, whirlpools in the deep pools.
            var grotto = LoadOrCreate<AreaConfig>(G + "Data/Area10_Grotto.asset", out bool newGrotto);
            if (newGrotto)
            {
                grotto.displayName = "Drowned Grotto"; grotto.areaNumber = 10; grotto.musicId = "grotto";
                grotto.cameraBackground = new Color(0.03f, 0.06f, 0.09f);
                grotto.items = new[] { new WeightedId("rock", 2f), new WeightedId("pot", 2f), new WeightedId("crate", 2f) };
                grotto.spikes = true; grotto.arrowTraps = true; grotto.stalactites = true; grotto.crushers = false; grotto.flameVents = false;
                grotto.goldVeinChance = 0.016f; grotto.gemVeinChance = 0.005f; grotto.treasureChancePath = 0.35f; grotto.treasureChanceSide = 0.7f;
                grotto.requiredGear = ""; grotto.gatesByLevel = new[] { 0, 0, 0 };
                grotto.shopFeatured = new[] { "flippers", "divinghelm" };
                grotto.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                grotto.roomsX = 6; grotto.roomsY = 9;
                grotto.pathAcross = false; grotto.pathUp = 0f; grotto.pathSide = 3f; grotto.pathDown = 1f; grotto.pathStartBottom = false;
                grotto.branchDensity = 0.24f; grotto.layoutVersion = 4;
                grotto.groundEnemies = new[] { new WeightedId("crab", 1f) };          // (under water: only what lives there)
                grotto.ceilingEnemies = new[] { new WeightedId("leech", 3f) };     // (04/12: the leech takes the bat's and spider's places)
                grotto.groundEnemyChance = 0.45f; grotto.ceilingEnemyChance = 0.4f; grotto.extraEnemiesPerRoom = 0.25f;
                grotto.spikeDensity = 0.02f; grotto.arrowTrapDensity = 0.012f; grotto.ceilingHazardChance = 0.4f;
                // the grotto runs sideways and every room is flooded but for a band of air under its ceiling: the way on
                // is a dive, and the air is up there (11 x 5 rooms, like the other sideways areas)
                grotto.roomsX = 11; grotto.roomsY = 5;
                grotto.pathAcross = true; grotto.pathUp = 0.8f; grotto.pathSide = 3f; grotto.pathDown = 0.8f; grotto.pathStartBottom = false;
                grotto.branchDensity = 0.24f;
                grotto.floodRooms = true; grotto.floodDryRows = 1; grotto.shopHigh = true;
                grotto.poolChance = 0f; grotto.pitChance = 0f; grotto.tideRows = 1; grotto.tidePeriod = 14f;
                grotto.piranhaChance = 0.55f; grotto.jellyChance = 0.6f; grotto.whirlpoolChance = 0.35f;
                grotto.ambientColor = new Color(0.6f, 0.84f, 0.95f); grotto.ambientIntensity = 0.42f;
                // no torches under the sea: corals that glow light the grotto, in the water and out of it
                grotto.torchChance = 0f;
                grotto.glowPlantChance = 0.11f; grotto.glowPlantId = "glowcoral"; grotto.bounceCapChance = 0f;
                grotto.ambientParticles = AmbientParticles.Dust; grotto.ambientParticleCount = 20;
                grotto.backdropTint = new Color(0.26f, 0.38f, 0.46f);
                grotto.tiles = ts["Grotto"];
                EditorUtility.SetDirty(grotto);
            }

            // Briarwood Canopy: up through the crown of a forest so old its branches have grown into rock. A climb, like
            // the cliffs; vines hang from the ceilings to swing on, and the vine gates can be crossed no other way.
            // Brambles and snapjaws on the floors; monkeys that throw, shrikes that dart, lizards you cannot see.
            var briar = LoadOrCreate<AreaConfig>(G + "Data/Area11_Briarwood.asset", out bool newBriar);
            if (newBriar)
            {
                briar.displayName = "Briarwood Canopy"; briar.areaNumber = 11; briar.musicId = "briarwood";
                briar.items = new[] { new WeightedId("rock", 2f), new WeightedId("pot", 2f), new WeightedId("crate", 2f) };
                briar.spikes = true; briar.arrowTraps = true; briar.stalactites = false; briar.crushers = false; briar.flameVents = false;
                briar.goldVeinChance = 0.02f; briar.gemVeinChance = 0.006f; briar.treasureChancePath = 0.35f; briar.treasureChanceSide = 0.7f;
                briar.requiredGear = Canopy.VineGate; briar.gatesByLevel = new[] { 1, 1, 2 };
                briar.shopFeatured = new[] { "briargloves", "vinegrip" };
                briar.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                briar.roomsX = 5; briar.roomsY = 6;
                briar.pathAcross = false; briar.pathUp = 2f; briar.pathSide = 3f; briar.pathDown = 0.3f; briar.pathStartBottom = true;
                briar.branchDensity = 0.22f; briar.layoutVersion = 4;
                // (04/12: the hedgehog takes the snake's place, the flying squirrel the spider's and bat's)
                briar.groundEnemies = new[] { new WeightedId("monkey", 2f), new WeightedId("leaflurk", 1.5f), new WeightedId("hedgehog", 0.5f) };
                briar.ceilingEnemies = new[] { new WeightedId("flyingsquirrel", 1.5f) };
                briar.airEnemies = new[] { new WeightedId("shrike", 1f) };
                briar.airEnemiesPerLevel = 3f;
                briar.groundEnemyChance = 0.45f; briar.ceilingEnemyChance = 0.3f; briar.extraEnemiesPerRoom = 0.25f;
                briar.spikeDensity = 0.022f; briar.arrowTrapDensity = 0.012f; briar.ceilingHazardChance = 0.3f;
                briar.vineChance = 0.3f; briar.brambleChance = 0.03f; briar.snapjawChance = 0.025f;
                // in the open (a forest crown, not a cave): islands in the air before the forest far off, a bright sky
                // colour behind the backdrop, full daylight, no torches
                briar.openAir = true;
                briar.cameraBackground = new Color(0.62f, 0.8f, 0.84f);
                briar.ambientColor = new Color(0.98f, 1f, 0.92f); briar.ambientIntensity = 0.95f;
                briar.torchColor = new Color(1f, 0.8f, 0.45f); briar.torchChance = 0f;
                briar.playerLightIntensity = 0.25f;     // (in daylight a lamp hardly shows - as in Sunfall)
                briar.ambientParticles = AmbientParticles.Pollen; briar.ambientParticleCount = 34;
                briar.backdropTint = new Color(0.4f, 0.56f, 0.34f);
                briar.tiles = ts["Briarwood"];
                EditorUtility.SetDirty(briar);
            }

            // Waxhive: a hive the size of a mountain, its comb grown into the rock. Honey glazes the comb walls: jump at
            // one and you stick, climb it slowly, leap off it - the honey gates can be climbed no other way. Puddles of
            // honey slow you, full combs under the ceilings drip; grubs that roll, soldier bees that plunge, workers that dart.
            var hive = LoadOrCreate<AreaConfig>(G + "Data/Area12_Waxhive.asset", out bool newHive);
            if (newHive)
            {
                hive.displayName = "Waxhive"; hive.areaNumber = 12; hive.musicId = "waxhive";
                hive.cameraBackground = new Color(0.09f, 0.05f, 0.02f);
                hive.items = new[] { new WeightedId("rock", 2f), new WeightedId("pot", 2f), new WeightedId("crate", 2f) };
                hive.spikes = true; hive.arrowTraps = true; hive.stalactites = false; hive.crushers = false; hive.flameVents = false;
                hive.goldVeinChance = 0.02f; hive.gemVeinChance = 0.006f; hive.treasureChancePath = 0.35f; hive.treasureChanceSide = 0.7f;
                hive.requiredGear = Hive.HoneyGate; hive.gatesByLevel = new[] { 1, 1, 2 };
                hive.shopFeatured = new[] { "beekeeperveil", "combhooks" };
                hive.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                hive.roomsX = 5; hive.roomsY = 6;
                hive.pathAcross = false; hive.pathUp = 0.3f; hive.pathSide = 3f; hive.pathDown = 1.6f; hive.pathStartBottom = false;
                hive.branchDensity = 0.22f; hive.layoutVersion = 4;
                // (04/12: the hive beetle takes the spider's place - Hive.Fill sets it in a honey wall - and the stinger bee the bat's and spider's)
                hive.groundEnemies = new[] { new WeightedId("honeygrub", 2f), new WeightedId("soldierbee", 1.2f), new WeightedId("hivebeetle", 0.4f) };
                hive.ceilingEnemies = new[] { new WeightedId("stingerbee", 2f) };
                hive.airEnemies = new[] { new WeightedId("bee", 1f) };
                hive.airEnemiesPerLevel = 3f;
                hive.groundEnemyChance = 0.45f; hive.ceilingEnemyChance = 0.3f; hive.extraEnemiesPerRoom = 0.25f;
                hive.spikeDensity = 0.02f; hive.arrowTrapDensity = 0.012f; hive.ceilingHazardChance = 0.3f;
                hive.honeyWallChance = 0.25f; hive.honeyPuddleChance = 0.03f; hive.dripcombChance = 0.03f; hive.hiveBeetleChance = 0.015f;
                // warm and close: amber light through the wax, torches burning low
                hive.ambientColor = new Color(1f, 0.84f, 0.62f); hive.ambientIntensity = 0.4f;
                hive.torchColor = new Color(1f, 0.72f, 0.3f); hive.torchChance = 0.5f;
                hive.ambientParticles = AmbientParticles.Pollen; hive.ambientParticleCount = 22;
                hive.backdropTint = new Color(0.5f, 0.34f, 0.14f);
                hive.tiles = ts["Waxhive"];
                EditorUtility.SetDirty(hive);
            }

            // Cinderfall Caldera: the inside of a volcano, climbed from the bottom up. Lava in pools and pits (things
            // thrown in leave a crust to stand on), lava vents in the floors, rivers of lava crossed on a pumice raft
            // (its gate); the fire toad and the ember bat (out of Emberdeep), the fire salamander in the lava, the
            // magma scorpion on the floors.
            var caldera = LoadOrCreate<AreaConfig>(G + "Data/Area13_Caldera.asset", out bool newCaldera);
            if (newCaldera)
            {
                caldera.displayName = "Cinderfall Caldera"; caldera.areaNumber = 13; caldera.musicId = "caldera";
                caldera.cameraBackground = new Color(0.1f, 0.03f, 0.02f);
                caldera.items = new[] { new WeightedId("rock", 3f), new WeightedId("pot", 1.5f), new WeightedId("crate", 1.5f) };
                caldera.spikes = true; caldera.arrowTraps = true; caldera.stalactites = false; caldera.crushers = false; caldera.flameVents = false;
                caldera.goldVeinChance = 0.025f; caldera.gemVeinChance = 0.008f; caldera.treasureChancePath = 0.35f; caldera.treasureChanceSide = 0.7f;
                caldera.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                caldera.roomsX = 5; caldera.roomsY = 6;
                caldera.pathAcross = false; caldera.pathUp = 2f; caldera.pathSide = 3f; caldera.pathDown = 0.3f; caldera.pathStartBottom = true;
                caldera.branchDensity = 0.22f; caldera.layoutVersion = 4;
                caldera.requiredGear = Caldera.LavaGate; caldera.gatesByLevel = new[] { 1, 1, 2 };
                caldera.cartId = "raft";
                caldera.groundEnemies = new[] { new WeightedId("toad", 1.5f), new WeightedId("scorpion", 1.5f) };
                caldera.ceilingEnemies = new[] { new WeightedId("emberbat", 1f) };
                caldera.groundEnemyChance = 0.45f; caldera.ceilingEnemyChance = 0.35f; caldera.extraEnemiesPerRoom = 0.2f;
                caldera.spikeDensity = 0.02f; caldera.arrowTrapDensity = 0.01f; caldera.ceilingHazardChance = 0f;
                caldera.lavaPitChance = 0.3f; caldera.lavaVentChance = 0.035f; caldera.salamanderChance = 0.6f;
                caldera.shopFeatured = new[] { "firecloak", "obsidianboots", FrostFlaskGear.OfferId };
                // the light of the lava from below, smoke and embers in the air
                caldera.ambientColor = new Color(1f, 0.6f, 0.45f); caldera.ambientIntensity = 0.45f;
                caldera.torchColor = new Color(1f, 0.55f, 0.25f); caldera.torchChance = 0.04f;
                caldera.ambientParticles = AmbientParticles.Embers; caldera.ambientParticleCount = 45;
                caldera.backdropTint = new Color(0.46f, 0.22f, 0.18f);
                caldera.tiles = ts["Caldera"];
                EditorUtility.SetDirty(caldera);
            }

            // The Mirrormere: a moonlit marsh over a lake, and under the lake its reflection, upside down, where the way
            // goes on (Mirrormere.Fold): sideways, two rows of rooms in each world, in at the left above, out at the
            // right below. Its gates are walls in one world that are open in the other.
            var mirror = LoadOrCreate<AreaConfig>(G + "Data/Area14_Mirrormere.asset", out bool newMirror);
            if (newMirror)
            {
                mirror.displayName = "The Mirrormere"; mirror.areaNumber = 14; mirror.musicId = "mirrormere";
                mirror.cameraBackground = new Color(0.05f, 0.05f, 0.1f);
                mirror.items = new[] { new WeightedId("rock", 3f), new WeightedId("pot", 2f), new WeightedId("crate", 1f) };
                mirror.spikes = true; mirror.arrowTraps = true; mirror.stalactites = false; mirror.crushers = false; mirror.flameVents = false;
                mirror.goldVeinChance = 0.025f; mirror.gemVeinChance = 0.01f; mirror.treasureChancePath = 0.35f; mirror.treasureChanceSide = 0.7f;
                mirror.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                mirror.branchDensity = 0.17f; mirror.layoutVersion = 1;
                mirror.roomsX = 8; mirror.roomsY = 2;
                mirror.pathAcross = true; mirror.pathUp = 0.6f; mirror.pathSide = 3f; mirror.pathDown = 0.6f; mirror.pathStartBottom = false;
                mirror.mirrorWorld = true; mirror.mirrorPitChance = 0.3f;
                mirror.requiredGear = ""; mirror.gatesByLevel = new[] { 1, 1, 2 };
                mirror.groundEnemies = new[] { new WeightedId("heron", 1.5f), new WeightedId("moonrabbit", 1.5f) };
                mirror.ceilingEnemies = new[] { new WeightedId("swallow", 1f), new WeightedId("moonglass", 1f) };
                mirror.shopFeatured = new[] { "moonsilkveil", "quicksilverlens" };
                mirror.koiChance = 0.35f; mirror.moonLampChance = 0.06f;
                mirror.groundEnemyChance = 0.45f; mirror.ceilingEnemyChance = 0.35f; mirror.extraEnemiesPerRoom = 0.2f;
                mirror.spikeDensity = 0.02f; mirror.arrowTrapDensity = 0.01f; mirror.ceilingHazardChance = 0f;
                // silver moonlight above (the reflection keeps its own violet: its tiles)
                mirror.ambientColor = new Color(0.72f, 0.8f, 1f); mirror.ambientIntensity = 0.5f;
                mirror.torchColor = new Color(0.7f, 0.85f, 1f); mirror.torchChance = 0.03f;
                mirror.ambientParticles = AmbientParticles.Spirits; mirror.ambientParticleCount = 30;
                mirror.backdropTint = new Color(0.3f, 0.32f, 0.46f);
                mirror.tiles = ts["Mirrormere"];
                mirror.mirrorTiles = ts["MirrormereBelow"];
                mirror.mirrorFace = new Sprite[4];
                for (int v = 0; v < 4; v++) mirror.mirrorFace[v] = ArtGenerator.S("Tiles/Mirrormere/mirror_" + v);
                EditorUtility.SetDirty(mirror);
            }

            // The Stilled Hours: a tower where time is stuck, climbed from the bottom up. Bridges of tick blocks (two
            // kinds taking turns on the beat), pendulum blades, star orbs, the level's echo. Not drawn for runs while its
            // bosses are being made (inRuns).
            var hours = LoadOrCreate<AreaConfig>(G + "Data/Area15_Hours.asset", out bool newHours);
            if (newHours)
            {
                hours.displayName = "The Stilled Hours"; hours.areaNumber = 15; hours.musicId = "hours";
                hours.cameraBackground = new Color(0.06f, 0.05f, 0.09f);
                hours.items = new[] { new WeightedId("rock", 3f), new WeightedId("pot", 2f), new WeightedId("crate", 1f) };
                hours.spikes = true; hours.arrowTraps = true; hours.stalactites = false; hours.crushers = false; hours.flameVents = false;
                hours.goldVeinChance = 0.025f; hours.gemVeinChance = 0.01f; hours.treasureChancePath = 0.35f; hours.treasureChanceSide = 0.7f;
                hours.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                hours.roomsX = 5; hours.roomsY = 7;
                hours.pathAcross = false; hours.pathUp = 2f; hours.pathSide = 3f; hours.pathDown = 0.3f; hours.pathStartBottom = true;
                hours.branchDensity = 0.2f; hours.layoutVersion = 4;
                hours.groundEnemies = new[] { new WeightedId("sandwraith", 2f) };
                hours.ceilingEnemies = new[] { new WeightedId("hoursmoth", 1f), new WeightedId("minutespider", 1f) };
                hours.groundEnemyChance = 0.2f; hours.ceilingEnemyChance = 0.55f; hours.extraEnemiesPerRoom = 0.2f;
                hours.spikeDensity = 0.02f; hours.arrowTrapDensity = 0.01f; hours.ceilingHazardChance = 0f;
                hours.tickBridgeChance = 0.9f; hours.pendulumChance = 0.27f; hours.starOrbChance = 0.25f; hours.echo = true;
                hours.shopFeatured = new[] { "pocketwatch", "hourglasscharm" };
                hours.inRuns = true;
                hours.ambientColor = new Color(1f, 0.86f, 0.66f); hours.ambientIntensity = 0.55f;
                hours.torchColor = new Color(1f, 0.8f, 0.45f); hours.torchChance = 0.035f;
                hours.ambientParticles = AmbientParticles.Spirits; hours.ambientParticleCount = 25;
                hours.backdropTint = new Color(0.3f, 0.26f, 0.32f);
                hours.tiles = ts["Hours"];
                EditorUtility.SetDirty(hours);
            }

            // Wyrmgut: the belly of a great sleeping worm, gone down into. Walls of muscle that open and shut on its breath
            // (the gates), carpets of villi that wrap the feet. Not drawn for runs while its creatures and bosses are being
            // made (inRuns): its three levels are tried from the test window.
            var gut = LoadOrCreate<AreaConfig>(G + "Data/Area16_Wyrmgut.asset", out bool newGut);
            if (newGut)
            {
                gut.displayName = "Wyrmgut"; gut.areaNumber = 16; gut.musicId = "wyrmgut";
                gut.cameraBackground = new Color(0.08f, 0.02f, 0.04f);
                gut.items = new[] { new WeightedId("rock", 3f), new WeightedId("pot", 2f), new WeightedId("crate", 1f) };
                gut.spikes = true; gut.arrowTraps = false; gut.stalactites = false; gut.crushers = false; gut.flameVents = false;
                gut.spikeDensity = 0.025f; gut.arrowTrapDensity = 0f; gut.ceilingHazardChance = 0f;
                gut.goldVeinChance = 0.02f; gut.gemVeinChance = 0.006f; gut.treasureChancePath = 0.35f; gut.treasureChanceSide = 0.7f;
                gut.requiredGear = Gut.BreathGate; gut.gatesByLevel = new[] { 1, 1, 2 };
                gut.villiChance = 0.18f;
                gut.shopChanceByLevel = new[] { 1f, 0.6f, 0.5f };
                // a descent (layout version 4), like the caverns and the tombs
                gut.roomsX = 6; gut.roomsY = 9;
                gut.pathAcross = false; gut.pathUp = 0f; gut.pathSide = 3f; gut.pathDown = 1f; gut.pathStartBottom = false;
                gut.branchDensity = 0.24f; gut.layoutVersion = 4;
                // its own creatures come later: none yet
                gut.groundEnemies = new WeightedId[0]; gut.ceilingEnemies = new WeightedId[0];
                gut.groundEnemyChance = 0f; gut.ceilingEnemyChance = 0f; gut.extraEnemiesPerRoom = 0f;
                gut.inRuns = true;
                gut.shopFeatured = new[] { "wormskincloak", "hostcharm" };
                gut.torchChance = 0.04f; gut.torchFps = 3f;
                gut.torchBracket = ArtGenerator.S("Sprites/Props/veinlamp");
                gut.torchFlames = new[] { ArtGenerator.S("Sprites/Props/veinlamp_glow_0"), ArtGenerator.S("Sprites/Props/veinlamp_glow_1"), ArtGenerator.S("Sprites/Props/veinlamp_glow_2") };
                // no torches in a belly: a warm red dark, the player's own light
                gut.ambientColor = new Color(1f, 0.62f, 0.62f); gut.ambientIntensity = 0.6f;
                gut.torchColor = new Color(1f, 0.55f, 0.75f); gut.torchChance = 0f;
                gut.ambientParticles = AmbientParticles.Spirits; gut.ambientParticleCount = 18;
                gut.backdropTint = new Color(0.42f, 0.16f, 0.2f);
                gut.tiles = ts["Wyrmgut"];
                EditorUtility.SetDirty(gut);
            }

            var vault = LoadOrCreate<AreaConfig>(G + "Data/Area3_Vault.asset", out bool newVault);
            if (newVault)
            {
                vault.displayName = "The Sunken Vault"; vault.areaNumber = 3; vault.musicId = "vault";
                vault.cameraBackground = new Color(0.05f, 0.05f, 0.08f);
                vault.groundEnemies = new[] { new WeightedId("snake", 1f), new WeightedId("toad", 1f) };
                vault.ceilingEnemies = new[] { new WeightedId("bat", 1f) };
                vault.ambientColor = new Color(0.6f, 0.68f, 1f); vault.ambientIntensity = 0.52f;
                vault.torchColor = new Color(0.6f, 0.85f, 1f); vault.torchChance = 0.08f;
                vault.ambientParticles = AmbientParticles.Spirits; vault.ambientParticleCount = 30;
                vault.backdropTint = new Color(0.3f, 0.34f, 0.55f);
                vault.tiles = ts["Vault"];
                EditorUtility.SetDirty(vault);
            }

            var cfg = LoadOrCreate<GameConfig>(G + "Data/GameConfig.asset", out bool newCfg);
            // the changes made to data that already existed, each once (the economy, the level shapes...)
            DataMigrations.Run(cfg);
            // room-template symbols for the climbing traps (the list is the asset's from then on)
            if (newCfg)
            {
                void CustomMarker(string sym, string label, string spawn, float chance, MarkerPlacement place, TileType tile, Color col) =>
                    cfg.customMarkers.Add(new MarkerDef { symbol = sym, label = label, spawnId = spawn, chance = chance, placement = place, tile = tile, color = col });
                CustomMarker("P", "Caged villager", "captive", 1f, MarkerPlacement.OnFloor, TileType.Empty, new Color(1f, 0.85f, 0.5f));
                CustomMarker("r", "Rock dropper", "rockdropper", 0.8f, MarkerPlacement.UnderCeiling, TileType.Empty, new Color(0.7f, 0.65f, 0.6f));
                CustomMarker("<", "Conveyor running left", "conveyor", 1f, MarkerPlacement.OnFloor, TileType.Empty, new Color(0.6f, 0.6f, 0.7f));
                CustomMarker(">", "Conveyor running right", "conveyor_r", 1f, MarkerPlacement.OnFloor, TileType.Empty, new Color(0.7f, 0.7f, 0.6f));
                CustomMarker("m", "Bounce mushroom", "bouncecap", 1f, MarkerPlacement.OnFloor, TileType.Empty, new Color(0.4f, 1f, 0.9f));
                CustomMarker("l", "Glowing mushroom", "glowshroom", 1f, MarkerPlacement.OnFloor, TileType.Empty, new Color(0.3f, 0.8f, 0.7f));
                CustomMarker("c", "Crumbling platform", "crumble", 1f, MarkerPlacement.Anywhere, TileType.Platform, new Color(0.7f, 0.5f, 0.3f));
            }
            cfg.player = player;
            cfg.quests = BuildQuests();       // every quest asset in Data/Quests
            cfg.shop = shop;
            cfg.sfx = sfx;
            // Input names inside gear texts become tokens, drawn as button pictures of the device in use.
            void Tokens(EquipmentDef d) { d.description = InputTokens(d.description); d.gateBanner = InputTokens(d.gateBanner); EditorUtility.SetDirty(d); }
            var gBomb = LoadOrCreate<EquipmentDef>(G + "Data/Gear_Bomb.asset", out bool newBomb);
            if (newBomb)
            {
                gBomb.id = "bomb"; gBomb.displayName = "Bombs";
                gBomb.description = "Use: throw a lit bomb.  DOWN + use: place it.  UP + use: throw high.";
                gBomb.terrainHint = "Blasts dirt and cracked rubble (never bedrock).";
                gBomb.gateBanner = "Rubble blocks the tunnels ({0}) - you will need your BOMBS.  Hold R1 / D to change gear.";
                gBomb.supplyPickupId = "bombbag"; gBomb.ammoLabel = "bomb(s)";
                gBomb.icon = ArtGenerator.S("UI/icon_bomb");
                Tokens(gBomb);
            }
            var gRope = LoadOrCreate<EquipmentDef>(G + "Data/Gear_Rope.asset", out bool newRope);
            if (newRope)
            {
                gRope.id = "rope"; gRope.displayName = "Rope";
                gRope.description = "Use: throw a rope up - it hooks onto a ceiling or a wall beside it.  DOWN + use at a ledge: drop it down.";
                gRope.terrainHint = "Climbs sheer cliffs.  Stays where it hooks.";
                gRope.gateBanner = "Sheer cliffs ahead ({0}) - you will need your ROPE.  Hold R1 / D to change gear.";
                gRope.supplyPickupId = "ropepile"; gRope.ammoLabel = "rope(s)";
                gRope.icon = ArtGenerator.S("UI/icon_rope");
                Tokens(gRope);
            }
            var gGlide = LoadOrCreate<EquipmentDef>(G + "Data/Gear_Glider.asset", out bool newGlide);
            if (newGlide)
            {
                gGlide.id = "glider"; gGlide.displayName = "Glider";
                gGlide.description = "Equip it, jump, then HOLD JUMP while falling to glide slowly and far.  Never used up.";
                gGlide.terrainHint = "Crosses wide chasms in the open air.  No fall damage while gliding.";
                gGlide.gateBanner = "Wide thorn chasms ahead ({0}) - equip your GLIDER and hold JUMP while falling.";
                gGlide.icon = ArtGenerator.S("Sprites/Player/glider");
                Tokens(gGlide);
            }
            // The Recall Charm: every explorer carries one from the start.
            var gRecall = LoadOrCreate<EquipmentDef>(G + "Data/Gear_Recall.asset", out bool newRecall);
            if (newRecall)
            {
                gRecall.id = "recall"; gRecall.displayName = "Recall Charm";
                gRecall.description = InputTokens("Use: return to where this level began.  Never used up - it needs a few moments between uses.");
                gRecall.terrainHint = "The way back out of a drop you cannot climb.";
                gRecall.icon = ArtGenerator.S("UI/icon_recall");
                EditorUtility.SetDirty(gRecall);
            }
            // The slingshot: every explorer carries one too. Its shot is pebbles, out of pots and crates.
            var gSling = LoadOrCreate<EquipmentDef>(G + "Data/Gear_Slingshot.asset", out bool newSling);
            if (newSling)
            {
                gSling.id = "slingshot"; gSling.displayName = "Slingshot";
                gSling.description = InputTokens("Use: shoot a pebble straight ahead.  UP + use: straight up.  Break pots and crates for pebbles.");
                gSling.terrainHint = "Strikes from afar: a creature across a gap, a pot on a ledge, an arrow trap to spend.";
                gSling.ammoLabel = "pebble(s)";
                gSling.icon = ArtGenerator.S("UI/icon_slingshot");
                EditorUtility.SetDirty(gSling);
            }
            // the hammer of the old signs (Story): whole once its three parts are found; never part of the starting gear
            var gHammer = LoadOrCreate<EquipmentDef>(G + "Data/Gear_Hammer.asset", out bool newHammer);
            if (newHammer)
            {
                gHammer.id = Story.HammerGear; gHammer.displayName = Story.HammerName;
                gHammer.terrainHint = "Heavy and slow, and it hits hard. The old signs say what else it is for.";
                gHammer.ammoLabel = "";
                gHammer.description = InputTokens("Use: bring it down in front of you - 3 damage, and the rock in front breaks. Never used up. Nothing else breaks the Sunstone.");
                gHammer.icon = ArtGenerator.S("Sprites/Items/hammer");
                gHammer.inHand = ArtGenerator.S("Sprites/Items/hammer_long");
                EditorUtility.SetDirty(gHammer);
            }
            // Bera's flares: bought in the village, three at a time (never part of the starting gear)
            var gFlare = LoadOrCreate<EquipmentDef>(G + "Data/Gear_Flare.asset", out bool newFlare);
            if (newFlare)
            {
                gFlare.id = FlareGear.Id; gFlare.displayName = "Flare";
                gFlare.description = InputTokens("Use: throw a lit flare.  DOWN + use: set it at your feet.  UP + use: throw it high.  It burns red for half a minute.");
                gFlare.terrainHint = "Light in the dark: throw one down a shaft before you drop.";
                gFlare.ammoLabel = "flare(s)";
                gFlare.icon = ArtGenerator.S("Sprites/Items/flarepack");       // (the bundle: the lying flare is too small a picture for the HUD)
                EditorUtility.SetDirty(gFlare);
            }
            // the Caldera's frost flasks: bought there, two at a time (never part of the starting gear)
            var gFrost = LoadOrCreate<EquipmentDef>(G + "Data/Gear_FrostFlask.asset", out bool newFrostFlask);
            if (newFrostFlask)
            {
                gFrost.id = FrostFlaskGear.Id; gFrost.displayName = "Frost Flask";
                gFrost.description = InputTokens("Use: throw a frost flask.  UP + use: throw it high.  Into lava, it freezes a bridge three cells wide for 8 seconds.");
                gFrost.terrainHint = "Lava too wide to jump: freeze a bridge over it.";
                gFrost.ammoLabel = "flask(s)";
                gFrost.icon = ArtGenerator.S("Sprites/Items/frostflask");
                EditorUtility.SetDirty(gFrost);
            }
            // the Miner's Pick: a blueprint at Hilde's, bought for a climb (ShopOffer.gear puts it in the wheel)
            var gPick = LoadOrCreate<EquipmentDef>(G + "Data/Gear_MinersPick.asset", out bool newPick);
            if (newPick)
            {
                gPick.id = PickGear.Id; gPick.displayName = "Miner's Pick";
                gPick.description = InputTokens("Use: swing it at the rock in front - one cell of any rock breaks, 1 damage to a creature.  UP + use: the cell above.  DOWN + use: the cell under your feet.  Never used up.");
                gPick.terrainHint = "Rubble, dirt, brick, a vein of gold: one blow a cell. Only bedrock and iron hold.";
                gPick.ammoLabel = "";
                gPick.icon = ArtGenerator.S("Sprites/Items/minerspick");
                gPick.inHand = ArtGenerator.S("Sprites/Items/minerspick_long");     // (upright, like the hammer's: HammerSwing turns it from the foot of its haft)
                EditorUtility.SetDirty(gPick);
            }
            cfg.roomTemplates = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/RoomTemplates.txt");
            var final = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/FinalVault.txt");
            var tut = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Tutorial.txt");
            // The equipment list and the stage catalogue are written when GameConfig is made; from then on they are the
            // asset's (gear, stages and areas added, moved or taken out by hand stay so; a hall is moved to another stage
            // by dragging its file there). The catalogue is written as it grew: the first four areas with their bosses,
            // then each area that joined later as its own block, then the late bosses at the end.
            if (newCfg)
            {
                cfg.emberPouchIcon = ArtGenerator.S("UI/icon_pouch");
                cfg.equipment = new[] { gBomb, gRope, gGlide, gRecall, gSling, gHammer, gFlare, gPick, gFrost };
                // Run structure: every area is three levels and a boss arena; after the last area a camp (chest + shop),
                // then the final vault with its guardian.
                {
                    TextAsset Lv(string n) => AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/" + n + ".txt");
                    var runList = new List<StageDef>();
                    var order = new (AreaConfig area, string arena)[] { (moss, "Boss_Mossroot"), (ember, "Boss_Emberdeep"), (frost, "Boss_Rimecaller"), (sunfall, "Boss_Sunfall") };
                    for (int a = 0; a < order.Length; a++)
                    {
                        for (int lv = 1; lv <= 3; lv++)
                            runList.Add(new StageDef { displayName = $"{a + 1}-{lv}", kind = LevelKind.Area, area = order[a].area, levelNumber = lv });
                        runList.Add(new StageDef { displayName = $"{a + 1}-4", kind = LevelKind.Boss, area = order[a].area, levelNumber = 4, handcrafted = Lv(order[a].arena) });
                    }
                    runList.Add(new StageDef { displayName = "THE LAST CAMP", kind = LevelKind.Rest, area = vault, levelNumber = 1, handcrafted = Lv("Camp") });
                    runList.Add(new StageDef { displayName = "THE SUNKEN VAULT", kind = LevelKind.Final, area = vault, levelNumber = 1, handcrafted = final });
                    cfg.stages = runList.ToArray();
                }
                // Sporegloom joins an existing run right after the first area and its boss: three levels (it has no
                // boss of its own yet). Areas and bosses are renumbered along the run.
                {
                    var list = new List<StageDef>(cfg.stages);
                    int at = list.FindLastIndex(st => st.area == moss) + 1;
                    if (at == 0) { at = list.FindIndex(st => st.kind == LevelKind.Rest || st.kind == LevelKind.Final); if (at < 0) at = list.Count; }
                    for (int lv = 3; lv >= 1; lv--)
                        list.Insert(at, new StageDef { displayName = "", kind = LevelKind.Area, area = spore, levelNumber = lv });
                    int areaNo = 0; AreaConfig prev = null;
                    foreach (var st in list)
                    {
                        if (st.kind != LevelKind.Area && st.kind != LevelKind.Boss) continue;
                        if (st.area != prev) { areaNo++; prev = st.area; }
                        st.displayName = $"{areaNo}-{(st.kind == LevelKind.Boss ? 4 : st.levelNumber)}";
                    }
                    cfg.stages = list.ToArray();
                }
                // ...and its boss arena follows its three levels (also added to a run saved before the Rot Heart existed)
                {
                    var list = new List<StageDef>(cfg.stages);
                    int at = list.FindLastIndex(st => st.area == spore) + 1;
                    if (at > 0)
                    {
                        list.Insert(at, new StageDef { displayName = "", kind = LevelKind.Boss, area = spore, levelNumber = 4,
                            handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Boss_Mycelord.txt") });
                        int areaNo = 0; AreaConfig prev = null;
                        foreach (var st in list)
                        {
                            if (st.kind != LevelKind.Area && st.kind != LevelKind.Boss) continue;
                            if (st.area != prev) { areaNo++; prev = st.area; }
                            st.displayName = $"{areaNo}-{(st.kind == LevelKind.Boss ? 4 : st.levelNumber)}";
                        }
                        cfg.stages = list.ToArray();
                    }
                }
                // Gearworks joins the catalogue as its own block (three levels + boss arena) before the ending stages.
                // Which areas a run actually visits is drawn per run (RunPlan), so its place in this list does not matter.
                {
                    var list = new List<StageDef>(cfg.stages);
                    int at = list.FindIndex(st => st.kind == LevelKind.Rest || st.kind == LevelKind.Final);
                    if (at < 0) at = list.Count;
                    int blocks = 1; AreaConfig prevA = null;
                    foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && st.area != prevA) { blocks++; prevA = st.area; }
                    var add = new List<StageDef>();
                    for (int lv = 1; lv <= 3; lv++) add.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = gear, levelNumber = lv });
                    add.Add(new StageDef { displayName = $"{blocks}-4", kind = LevelKind.Boss, area = gear, levelNumber = 4,
                        handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Boss_Gearworks.txt") });
                    list.InsertRange(at, add);
                    cfg.stages = list.ToArray();
                }
                // Sandsunk Tombs joins the catalogue the same way: three levels and the Dune Queen's chamber.
                {
                    var list = new List<StageDef>(cfg.stages);
                    int at = list.FindIndex(st => st.kind == LevelKind.Rest || st.kind == LevelKind.Final);
                    if (at < 0) at = list.Count;
                    int blocks = 1; AreaConfig prevA = null;
                    foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && st.area != prevA) { blocks++; prevA = st.area; }
                    var add = new List<StageDef>();
                    for (int lv = 1; lv <= 3; lv++) add.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = sand, levelNumber = lv });
                    add.Add(new StageDef { displayName = $"{blocks}-4", kind = LevelKind.Boss, area = sand, levelNumber = 4,
                        handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Boss_Sandsunk.txt") });
                    list.InsertRange(at, add);
                    cfg.stages = list.ToArray();
                }
                // Shardlight Geode joins the catalogue the same way: three levels and the Facet's hall.
                {
                    var list = new List<StageDef>(cfg.stages);
                    int at = list.FindIndex(st => st.kind == LevelKind.Rest || st.kind == LevelKind.Final);
                    if (at < 0) at = list.Count;
                    int blocks = 1; AreaConfig prevA = null;
                    foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && st.area != prevA) { blocks++; prevA = st.area; }
                    var add = new List<StageDef>();
                    for (int lv = 1; lv <= 3; lv++) add.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = geode, levelNumber = lv });
                    add.Add(new StageDef { displayName = $"{blocks}-4", kind = LevelKind.Boss, area = geode, levelNumber = 4,
                        handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Boss_Geode.txt") });
                    list.InsertRange(at, add);
                    cfg.stages = list.ToArray();
                }
                // Drowned Grotto joins the catalogue the same way: three levels and the Deepjaw's hall.
                {
                    var list = new List<StageDef>(cfg.stages);
                    int at = list.FindIndex(st => st.kind == LevelKind.Rest || st.kind == LevelKind.Final);
                    if (at < 0) at = list.Count;
                    int blocks = 1; AreaConfig prevA = null;
                    foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && st.area != prevA) { blocks++; prevA = st.area; }
                    var add = new List<StageDef>();
                    for (int lv = 1; lv <= 3; lv++) add.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = grotto, levelNumber = lv });
                    add.Add(new StageDef { displayName = $"{blocks}-4", kind = LevelKind.Boss, area = grotto, levelNumber = 4,
                        handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Boss_Grotto.txt") });
                    list.InsertRange(at, add);
                    cfg.stages = list.ToArray();
                }
                // Briarwood Canopy joins the catalogue the same way: three levels and the Monkey King's hall.
                {
                    var list = new List<StageDef>(cfg.stages);
                    int at = list.FindIndex(st => st.kind == LevelKind.Rest || st.kind == LevelKind.Final);
                    if (at < 0) at = list.Count;
                    int blocks = 1; AreaConfig prevA = null;
                    foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && !st.lateBoss && st.area != prevA) { blocks++; prevA = st.area; }
                    var add = new List<StageDef>();
                    for (int lv = 1; lv <= 3; lv++) add.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = briar, levelNumber = lv });
                    add.Add(new StageDef { displayName = $"{blocks}-4", kind = LevelKind.Boss, area = briar, levelNumber = 4,
                        handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Boss_Briarwood.txt") });
                    // after every stage there is (the late bosses at the end of the catalogue included): runs saved before keep their numbers
                    list.AddRange(add);
                    cfg.stages = list.ToArray();
                }
                // ... and the Waxhive: three levels and the Hive Queen's hall.
                {
                    var list = new List<StageDef>(cfg.stages);
                    int blocks = 1; AreaConfig prevA = null;
                    foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && !st.lateBoss && st.area != prevA) { blocks++; prevA = st.area; }
                    var add = new List<StageDef>();
                    for (int lv = 1; lv <= 3; lv++) add.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = hive, levelNumber = lv });
                    add.Add(new StageDef { displayName = $"{blocks}-4", kind = LevelKind.Boss, area = hive, levelNumber = 4,
                        handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Boss_Waxhive.txt") });
                    list.AddRange(add);
                    cfg.stages = list.ToArray();
                }
                // ... and the Cinderfall Caldera: three levels and the Cinder Tortoise's crater.
                {
                    var list = new List<StageDef>(cfg.stages);
                    int blocks = 1; AreaConfig prevA = null;
                    foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && !st.lateBoss && st.area != prevA) { blocks++; prevA = st.area; }
                    var add = new List<StageDef>();
                    for (int lv = 1; lv <= 3; lv++) add.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = caldera, levelNumber = lv });
                    add.Add(new StageDef { displayName = $"{blocks}-4", kind = LevelKind.Boss, area = caldera, levelNumber = 4,
                        handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Boss_Caldera.txt") });
                    list.AddRange(add);
                    cfg.stages = list.ToArray();
                }
                // ... and the Mirrormere: three levels and Mirth and Mourn's lake.
                {
                    var list = new List<StageDef>(cfg.stages);
                    int blocks = 1; AreaConfig prevA = null;
                    foreach (var st in list) if ((st.kind == LevelKind.Area || st.kind == LevelKind.Boss) && !st.lateBoss && st.area != prevA) { blocks++; prevA = st.area; }
                    for (int lv = 1; lv <= 3; lv++) list.Add(new StageDef { displayName = $"{blocks}-{lv}", kind = LevelKind.Area, area = mirror, levelNumber = lv });
                    cfg.stages = list.ToArray();
                }
                // (Mirth and Mourn's lake follows the Mirrormere's third level - added on its own, for a catalogue that has the
                // three levels already)
                {
                    var list = new List<StageDef>(cfg.stages);
                    int last = list.FindLastIndex(st => st.area == mirror && st.kind == LevelKind.Area);
                    string block = last >= 0 ? list[last].displayName.Split('-')[0] : "?";
                    list.Insert(last + 1, new StageDef { displayName = $"{block}-4", kind = LevelKind.Boss, area = mirror, levelNumber = 4,
                        handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Boss_Mirrormere.txt") });
                    cfg.stages = list.ToArray();
                }
                // ... and the Stilled Hours: its three levels, the Hourless's hall, Aeon's hall at the end (not drawn for runs until it is finished)
                DataMigrations.AddHoursLevels(cfg, hours);
                // ... and Wyrmgut's three levels and the Scolex's hall (its late boss is not there yet)
                DataMigrations.AddWyrmgutLevels(cfg, gut);
                // The areas' second, harder bosses: fought when the area comes third or fourth in a run (RunPlan.Fight).
                // Written at the end of the catalogue, so the stages of runs saved before them keep their numbers.
                foreach (var (area, arena) in new[] { (moss, "Boss_Mossfang"), (ember, "Boss_Cindermaw"), (frost, "Boss_Frost"), (sunfall, "Boss_Thunderhorn"), (spore, "Boss_Sporegloom"), (gear, "Boss_Foreman"), (sand, "Boss_TombKing"), (geode, "Boss_Cantor"), (grotto, "Boss_Kraken"), (briar, "Boss_Elderbark"), (hive, "Boss_Waxmoth"), (caldera, "Boss_Ashwing"), (mirror, "Boss_Reflection") })
                {
                    var list = new List<StageDef>(cfg.stages);
                    list.Add(new StageDef { displayName = "", kind = LevelKind.Boss, area = area, levelNumber = 4, lateBoss = true,
                        handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/" + arena + ".txt") });
                    cfg.stages = list.ToArray();
                }
                cfg.tutorial = new StageDef { displayName = "TUTORIAL", kind = LevelKind.Tutorial, area = moss, levelNumber = 1, handcrafted = tut };
                cfg.village = new StageDef { displayName = "BRINDLEMOOR", kind = LevelKind.Rest, area = villageArea, levelNumber = 1,
                    handcrafted = AssetDatabase.LoadAssetAtPath<TextAsset>(G + "Data/Levels/Village.txt") };
            }
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return cfg;
        }

        static string InputTokens(string t)
        {
            if (string.IsNullOrEmpty(t)) return t;
            return t.Replace("Hold R1 / D", "Hold [gear]").Replace("hold R1 / D", "hold [gear]")
                    .Replace("HOLD JUMP", "HOLD [jump]").Replace("hold JUMP", "hold [jump]")
                    .Replace("DOWN + use", "[down] + [use]").Replace("UP + use", "[up] + [use]").Replace("Use:", "[use] :");
        }

        // ------------------------------------------------------------------ prefabs

        static GameObject NewEntityGO(string name, Sprite sprite, SpriteAnim anim, int order, out SpriteRenderer sr)
        {
            var root = new GameObject(name);
            var sp = new GameObject("Sprite");
            sp.transform.SetParent(root.transform, false);
            sr = sp.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = spriteMat;
            sr.sortingOrder = order;
            if (anim != null) { var a = sp.AddComponent<SpriteAnimator>(); a.initial = anim; }
            return root;
        }

        static T SavePrefab<T>(GameObject root, string folder) where T : Component
        {
            string path = $"{G}Prefabs/{folder}/{root.name}.prefab";
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (old != null) KeepTuning(old, root);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved.GetComponent<T>();
        }

        /// <summary>
        /// A prefab is built here from its pictures and animations, but its numbers are the prefab's own: when it exists
        /// already, every value a designer sees in the Inspector on its scripts (health, damage, speeds, timings, gold,
        /// colours, names, sound ids, lists of such values) is taken from the prefab as it is, and only the pictures,
        /// animations and links (anything that points at an asset) come from here. The values written here are a new
        /// prefab's first values; a change to an existing prefab's numbers is made in the Inspector or in a DataMigrations step.
        /// </summary>
        static void KeepTuning(GameObject from, GameObject to)
        {
            foreach (var mb in to.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                var src = Counterpart(from, to, mb);
                if (src == null) continue;
                var dst = new SerializedObject(mb);
                var it = new SerializedObject(src).GetIterator();
                bool enter = true;
                while (it.NextVisible(enter))
                {
                    enter = false;
                    if (it.propertyPath == "m_Script") continue;
                    var d = dst.FindProperty(it.propertyPath);
                    if (d == null || d.propertyType != it.propertyType) continue;
                    var t = it.propertyType;
                    if (t == SerializedPropertyType.ObjectReference || t == SerializedPropertyType.ExposedReference || t == SerializedPropertyType.ManagedReference) continue;
                    if (it.isArray && t != SerializedPropertyType.String)
                    {
                        // a list of values is copied whole; a list that holds pictures, clips or prefabs is the builder's
                        if (!HoldsReferences(it) && !HoldsReferences(d)) dst.CopyFromSerializedProperty(it);
                        continue;
                    }
                    if (t == SerializedPropertyType.Generic) { enter = true; continue; }       // a struct: its fields one by one
                    dst.CopyFromSerializedProperty(it);
                }
                dst.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>The same script on the same child (by path, and by its place among scripts of its type there) in the old prefab.</summary>
        static MonoBehaviour Counterpart(GameObject fromRoot, GameObject toRoot, MonoBehaviour mb)
        {
            var path = new List<string>();
            for (var t = mb.transform; t != toRoot.transform; t = t.parent) path.Insert(0, t.name);
            var there = path.Count == 0 ? fromRoot.transform : fromRoot.transform.Find(string.Join("/", path));
            if (there == null) return null;
            int index = 0;
            foreach (var c in mb.GetComponents<MonoBehaviour>()) { if (c == mb) break; if (c != null && c.GetType() == mb.GetType()) index++; }
            foreach (var c in there.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType() == mb.GetType() && index-- == 0) return c;
            return null;
        }

        /// <summary>Whether an array's elements are, or contain, links to assets.</summary>
        static bool HoldsReferences(SerializedProperty array)
        {
            if (array.arrayElementType.StartsWith("PPtr")) return true;
            if (array.arraySize == 0) return false;
            var e = array.GetArrayElementAtIndex(0);
            if (e.propertyType == SerializedPropertyType.ObjectReference || e.propertyType == SerializedPropertyType.ExposedReference) return true;
            var end = e.GetEndProperty();
            var c = e.Copy();
            while (c.Next(true) && !SerializedProperty.EqualContents(c, end))
                if (c.propertyType == SerializedPropertyType.ObjectReference || c.propertyType == SerializedPropertyType.ExposedReference || c.propertyType == SerializedPropertyType.ManagedReference) return true;
            return false;
        }

        // Collectible highlighting: glow colour, bob (auto-collected pickups), hint arrow (DOWN + X items).
        static readonly Dictionary<string, (Color color, bool bob, bool hint)> highlights = new Dictionary<string, (Color, bool, bool)>
        {
            ["Rock"] = (new Color(1f, 1f, 1f, 0.6f), false, true),
            ["Pot"] = (new Color(1f, 1f, 1f, 0.6f), false, true),
            ["Crate"] = (new Color(1f, 1f, 1f, 0.6f), false, true),
            ["Arrow"] = (new Color(1f, 1f, 1f, 0.55f), false, true),
            ["Bomb"] = (new Color(1f, 0.6f, 0.4f, 0.65f), false, true),
            ["Idol"] = (new Color(1f, 0.85f, 0.3f, 0.7f), false, true),
            ["GearChest"] = (new Color(1f, 0.85f, 0.3f, 0.8f), false, true),
            ["RunePillar"] = (new Color(0.5f, 0.9f, 1f, 0.7f), false, true),          // the story's things (Story): none of them must be walked past
            ["Stranger"] = (new Color(0.8f, 0.6f, 1f, 0.7f), false, true),
            ["Ghost"] = (new Color(0.7f, 0.92f, 1f, 0.7f), false, true),
            ["LootChest"] = (new Color(1f, 0.82f, 0.55f, 0.55f), false, true),       // a plain chest in a side room: a soft glow, found by looking
            ["CodexChest"] = (new Color(1f, 0.85f, 0.3f, 0.8f), false, true),       // the chest by an area's gate: it must not be walked past
            ["Heartstone"] = (new Color(1f, 0.82f, 0.35f, 0.85f), false, true),        // the Sunstone (the prefab keeps its old name)
            ["GoldNugget"] = (new Color(1f, 0.85f, 0.3f, 0.85f), true, false),
            ["Pebbles"] = (new Color(1f, 1f, 1f, 0.7f), true, false),
            ["GoldChunk"] = (new Color(1f, 0.85f, 0.3f, 0.9f), true, false),
            ["Gem"] = (new Color(0.4f, 1f, 0.6f, 0.9f), true, false),
            ["BombBag"] = (new Color(1f, 1f, 1f, 0.75f), true, false),
            ["RopePile"] = (new Color(1f, 1f, 1f, 0.75f), true, false),
            ["Heart"] = (new Color(1f, 0.35f, 0.45f, 0.95f), true, false),
        };

        // Light carried by a prefab (GlowLight): colour, radius, intensity, flicker, slow pulse, lit from the start, offset.
        static readonly Dictionary<string, (Color color, float radius, float intensity, float flicker, bool pulse, bool on, Vector2 offset)> glows =
            new Dictionary<string, (Color, float, float, float, bool, bool, Vector2)>
        {
            ["Bomb"] = (new Color(1f, 0.6f, 0.25f), 3.2f, 1.3f, 0.45f, false, false, new Vector2(0f, 0.4f)),
            ["RunePillar"] = (new Color(0.5f, 0.9f, 1f), 3f, 0.7f, 0.1f, true, true, new Vector2(0f, 1f)),
            ["Ghost"] = (new Color(0.7f, 0.92f, 1f), 3.2f, 0.9f, 0.15f, true, true, new Vector2(0f, 0.5f)),
            ["SunStake"] = (new Color(1f, 0.82f, 0.35f), 3f, 1.1f, 0.25f, true, true, new Vector2(0f, 1f)),
            ["FlameVent"] = (new Color(1f, 0.5f, 0.15f), 5.5f, 1.9f, 0.3f, false, false, new Vector2(0f, 1f)),
            ["Ashwing"] = (new Color(1f, 0.6f, 0.25f), 6f, 1.3f, 0.3f, false, true, new Vector2(0f, 0.8f)),
            ["CinderTortoise"] = (new Color(1f, 0.5f, 0.2f), 4.5f, 0.8f, 0.25f, true, true, new Vector2(0f, 3.5f)),
            // the Stilled Hours' bosses: the Hourless's halo, the serpent of light and the blades of sand shine
            ["Hourless"] = (new Color(1f, 0.82f, 0.5f), 5f, 0.9f, 0.1f, true, true, new Vector2(0f, 4.5f)),
            ["HourlessKnife"] = (new Color(0.7f, 0.85f, 1f), 1.6f, 0.6f, 0.2f, false, true, Vector2.zero),
            ["TimeBomb"] = (new Color(1f, 0.8f, 0.45f), 2.2f, 0.7f, 0.2f, true, true, new Vector2(0f, 0.5f)),
            ["AeonStar"] = (new Color(0.85f, 0.92f, 1f), 1.8f, 0.8f, 0.2f, false, true, Vector2.zero),
            ["AeonOrb"] = (new Color(1f, 0.9f, 0.95f), 2.6f, 1f, 0.2f, false, true, Vector2.zero),
            ["AeonMote"] = (new Color(1f, 0.95f, 0.8f), 1.8f, 0.9f, 0.2f, false, true, Vector2.zero),
            ["AeonRift"] = (new Color(0.75f, 0.92f, 1f), 3.5f, 1.2f, 0.3f, false, true, new Vector2(0f, 3f)),
            ["LavaBomb"] = (new Color(1f, 0.5f, 0.15f), 2.4f, 1f, 0.3f, false, true, Vector2.zero),
            ["MagmaWave"] = (new Color(1f, 0.5f, 0.15f), 2.6f, 1f, 0.3f, false, true, new Vector2(0f, 0.5f)),
            ["LavaMark"] = (new Color(1f, 0.5f, 0.15f), 2f, 0.9f, 0.35f, false, true, new Vector2(0f, 0.3f)),
            ["LavaVent"] = (new Color(1f, 0.45f, 0.12f), 4.5f, 1.6f, 0.3f, false, false, new Vector2(0f, 1.2f)),
            ["Salamander"] = (new Color(1f, 0.55f, 0.2f), 2.2f, 0.6f, 0.2f, false, true, new Vector2(0f, 0.4f)),
            ["MagmaScorpion"] = (new Color(1f, 0.5f, 0.15f), 2f, 0.5f, 0.2f, false, true, new Vector2(0f, 0.6f)),
            // The Mirrormere: the lamp lights the marsh; the beam under the lake burns cold; the glass and the koi shine
            ["MoonLamp"] = (new Color(0.75f, 0.85f, 1f), 5f, 1.1f, 0.08f, false, true, new Vector2(0f, 1.3f)),
            ["MoonBeam"] = (new Color(0.6f, 1f, 0.95f), 2.4f, 0.6f, 0.1f, true, true, new Vector2(0f, 1.3f)),
            ["MoonGlass"] = (new Color(0.8f, 0.9f, 1f), 2f, 0.5f, 0.1f, false, true, new Vector2(0f, 0.5f)),
            ["MoonGlassBolt"] = (new Color(0.8f, 0.95f, 1f), 2f, 0.9f, 0.2f, false, true, Vector2.zero),
            ["MagmaGlob"] = (new Color(1f, 0.55f, 0.15f), 2f, 0.8f, 0.3f, false, true, Vector2.zero),
            ["Gem"] = (new Color(0.4f, 1f, 0.6f), 2.2f, 0.75f, 0.2f, true, true, new Vector2(0f, 0.2f)),
            // Shardlight Geode: the crystals are its lamps
            ["ResonantCrystal"] = (new Color(0.5f, 0.95f, 1f), 3.6f, 0.85f, 0.15f, true, true, new Vector2(0f, 0.5f)),
            ["LightLens"] = (new Color(0.6f, 0.95f, 1f), 2.4f, 0.6f, 0.1f, true, true, new Vector2(0f, 0.2f)),
            ["Glint"] = (new Color(0.85f, 0.6f, 1f), 2.8f, 0.8f, 0.25f, false, true, new Vector2(0f, 0.3f)),
            ["Facet"] = (new Color(0.5f, 0.95f, 1f), 9f, 1.1f, 0.15f, true, true, new Vector2(0f, -1.5f)),             // its face, high on the back wall
            ["FacetFist"] = (new Color(0.5f, 0.95f, 1f), 4.4f, 0.8f, 0.15f, false, true, new Vector2(0f, 1f)),
            ["Idol"] = (new Color(1f, 0.82f, 0.3f), 3.2f, 0.95f, 0.15f, true, true, new Vector2(0f, 0.35f)),
            ["Heartstone"] = (new Color(1f, 0.8f, 0.4f), 5.6f, 1.6f, 0.2f, true, true, new Vector2(0f, 0.35f)),
            ["Heart"] = (new Color(1f, 0.35f, 0.4f), 2f, 0.6f, 0.2f, true, true, new Vector2(0f, 0.2f)),
            ["EmberBat"] = (new Color(1f, 0.5f, 0.2f), 2.6f, 0.8f, 0.3f, false, true, new Vector2(0f, 0.3f)),
            ["Wraith"] = (new Color(1f, 0.25f, 0.2f), 5f, 1.2f, 0.2f, true, true, new Vector2(0f, 0.5f)),
            ["EclipseKing"] = (new Color(1f, 0.8f, 0.4f), 4.5f, 0.4f, 0.2f, true, true, new Vector2(0.4f, 1.9f)),
            ["SunEmber"] = (new Color(1f, 0.75f, 0.35f), 2.4f, 1f, 0.2f, false, true, new Vector2(0f, 0.2f)),
            ["SunWave"] = (new Color(1f, 0.75f, 0.35f), 4.5f, 1.1f, 0.2f, false, true, new Vector2(0f, 1.8f)),
            ["Shopkeeper"] = (new Color(1f, 0.8f, 0.5f), 7f, 0.9f, 0.08f, false, true, new Vector2(0f, 1.5f)),
            ["DoorExit"] = (new Color(0.6f, 0.9f, 1f), 3.6f, 0.8f, 0.15f, true, true, new Vector2(0f, 0.7f)),
            // Sporegloom: the plants are the lamps of the dark; a sleeping lurecap glows exactly like one
            ["Glowshroom"] = (new Color(0.35f, 1f, 0.82f), 4.2f, 0.95f, 0.2f, true, true, new Vector2(0f, 0.4f)),
            ["Lurecap"] = (new Color(0.35f, 1f, 0.82f), 4.2f, 0.95f, 0.2f, true, true, new Vector2(0f, 0.4f)),
            ["BounceCap"] = (new Color(0.4f, 1f, 0.9f), 5f, 1.1f, 0.25f, true, true, new Vector2(0f, 0.5f)),
            ["SporeHeart"] = (new Color(0.95f, 0.45f, 1f), 7f, 1.25f, 0.35f, true, true, new Vector2(0f, 0.8f)),
            ["FirePatch"] = (new Color(1f, 0.5f, 0.15f), 3.6f, 1.3f, 0.35f, false, true, new Vector2(0f, 0.4f)),
            ["Flare"] = (new Color(1f, 0.42f, 0.3f), 7.5f, 1.5f, 0.35f, false, true, new Vector2(0f, 0.3f)),
            // Drowned Grotto: the jellyfish are its lamps under the water
            ["Jelly"] = (new Color(0.75f, 0.55f, 1f), 3.4f, 0.9f, 0.15f, true, true, new Vector2(0f, 0.5f)),
            ["Rimecaller"] = (new Color(0.6f, 0.9f, 1f), 4f, 0.7f, 0.2f, true, true, new Vector2(0f, 1.4f)),          // the cold light about her
            ["Cindermaw"] = (new Color(1f, 0.55f, 0.25f), 4.5f, 0.8f, 0.25f, true, true, new Vector2(0f, 1f)),          // the coals in its belly
            ["Mycelord"] = (new Color(0.45f, 1f, 0.85f), 5f, 0.8f, 0.2f, true, true, new Vector2(0f, 2.2f)),          // the glowing spots of its cap
            ["Cantor"] = (new Color(0.95f, 0.45f, 1f), 2.6f, 0.4f, 0.2f, true, true, new Vector2(0.25f, 1.9f)),          // the geode in its chest (dim: it must not wash its colours out)
            ["Foreman"] = (new Color(1f, 0.6f, 0.25f), 3.6f, 0.8f, 0.25f, true, true, new Vector2(0f, 1.5f)),          // the furnace in its chest
            ["SporeMote"] = (new Color(0.45f, 1f, 0.85f), 1.8f, 0.9f, 0.2f, false, true, new Vector2(0f, 0.2f)),
            ["SporePod"] = (new Color(0.45f, 1f, 0.85f), 1.6f, 0.6f, 0.3f, true, true, new Vector2(0f, 0.35f)),
            ["Glowcoral"] = (new Color(0.45f, 0.95f, 0.9f), 4.4f, 1f, 0.15f, true, true, new Vector2(0f, 0.4f)),
            ["Deepjaw"] = (new Color(0.7f, 1f, 0.85f), 5f, 1.1f, 0.15f, true, true, new Vector2(0f, 2.4f)),           // its lantern
        };

        /// <summary>The outline round a thing in a house while the player can use it (InReach): a child just in front of it.</summary>
        static SpriteRenderer InReachGlow(GameObject g, Material mat)
        {
            var go = new GameObject("InReach");
            go.transform.SetParent(g.transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = mat; r.sortingOrder = 7; r.enabled = false;
            return r;
        }

        /// <summary>A creature's numbered pictures: Sprites/Enemies/{prefix}0 .. {prefix}(n-1).</summary>
        static Sprite[] Frames(string prefix, int n)
        {
            var a = new Sprite[n];
            for (int i = 0; i < n; i++) a[i] = ArtGenerator.S("Sprites/Enemies/" + prefix + i);
            return a;
        }

        static T Make<T>(string id, string folder, string display, Vector2 size, Sprite sprite, SpriteAnim anim, int order, Action<T, GameObject, SpriteRenderer> setup = null)
            where T : Entity
        {
            var root = NewEntityGO(id, sprite, anim, order, out var sr);
            var e = root.AddComponent<T>();
            e.displayName = display;
            e.size = size;
            setup?.Invoke(e, root, sr);
            if (highlights.TryGetValue(id, out var hl))
            {
                var h = root.AddComponent<Highlight>();
                h.glowColor = hl.color; h.bob = hl.bob; h.showHint = hl.hint;
                h.glowSprite = ArtGenerator.S("Center/glow");
                h.hintSprite = ArtGenerator.S("Center/hint_arrow");
                h.material = unlitMat;
                h.glowScale = hl.bob ? 3.2f : 2.4f;
            }
            if (glows.TryGetValue(id, out var gl))
            {
                var glow = root.AddComponent<GlowLight>();
                glow.color = gl.color; glow.radius = gl.radius; glow.intensity = gl.intensity; glow.flicker = gl.flicker;
                glow.pulse = gl.pulse; glow.startOn = gl.on; glow.offset = gl.offset;
            }
            return SavePrefab<T>(root, folder);
        }

        /// <summary>
        /// The quests. Every QuestDef asset in Data/Quests is part of the game: this gathers them into the catalogue.
        /// The ones the game ships with are written here the first time only - once an asset exists it is left as
        /// it is, so a quest is changed (or a new one added) in its asset, not here.
        /// </summary>
        static QuestCatalog BuildQuests()
        {
            string folder = G + "Data/Quests";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(G + "Data", "Quests");
            var first = LoadOrCreate<QuestDef>(folder + "/Quest_ElderWord.asset", out bool fresh);
            if (fresh)
            {
                first.id = "elder_word";
                first.title = "A Word with the Elder";
                first.summary = "Elder Aldous wants to see you before you go up the mountain.";
                first.autoStart = true;
                first.doneIfKeyItem = Villagers.KeyPouch;
                first.holdsVillageGate = true;
                first.gateMessage = "Elder Aldous wants a word before you go. He is in the Village Hall.";
                first.steps = new[]
                {
                    new QuestStep { text = "Go to the Village Hall", trigger = QuestTrigger.Enter, target = "hall", waypoint = "hall" },
                    new QuestStep
                    {
                        text = "Speak with Elder Aldous", trigger = QuestTrigger.Talk, target = "elder", waypoint = "elder;hall",
                        lines = "So you mean to go up. Good. Somebody must. The cold came the winter the Sunstone was taken from us, and it sits deeper every year. " +
                                "Some of ours went up after it and did not come back. Look for them off the beaten path. " +
                                "Take this pouch. The great beasts of the mountain carry sparks, which our people take for what they sell - and one ember each. Bring the embers to me.",
                    },
                };
                first.rewards = new[]
                {
                    new QuestReward
                    {
                        kind = RewardKind.KeyItem, id = Villagers.KeyPouch, amount = 1, displayName = "Ember Pouch", icon = ArtGenerator.S("UI/icon_pouch"),
                        description = "The great beasts of the mountain carry embers. The pouch holds them; they are what Brindlemoor trades in. It is never lost: find it in your bag ([inventory]).",
                    },
                };
                EditorUtility.SetDirty(first);
            }
            // the old signs (Story): begun by looking at a pillar; ends with the elder reading the copy
            var signs = LoadOrCreate<QuestDef>(folder + "/Quest_OldSigns.asset", out bool freshSigns);
            if (freshSigns)
            {
                signs.id = Story.QuestSigns;
                signs.title = "The Old Signs";
                signs.summary = "Stone pillars on the mountain are carved with signs nobody can read.";
                signs.autoStart = false;
                signs.steps = new[]
                {
                    new QuestStep { text = "Find something to copy the signs onto (Pip the Peddler sells paper)", trigger = QuestTrigger.Obtain, target = Story.Paper },
                    new QuestStep { text = "Copy the signs off a stone pillar on the mountain", trigger = QuestTrigger.Obtain, target = Story.KeyRubbing, waypoint = "pillar" },
                    new QuestStep
                    {
                        text = "Take the copy to Elder Aldous", trigger = QuestTrigger.Talk, target = "elder", waypoint = "elder;hall",
                        lines = "Let me see that. These are older than Brindlemoor. My grandmother could read them, and she taught me in this hall. Listen. " +
                                "What you took for a sun is a stopped day. While the stone is whole, no morning comes. No hand breaks it. " +
                                "The hammer lies in three: the haft with one who sells nothing, the head under a lid, the heart with the dead who cannot leave. " +
                                "So it is no sun we sent you for, Brann. Three parts of one hammer, somewhere up there. " +
                                "Strange. I feel I have told you all this before.",
                    },
                };
                signs.rewards = new[]
                {
                    new QuestReward
                    {
                        kind = RewardKind.KeyItem, id = Story.KeyDecoded, amount = 1, displayName = "The Elder's Reading", icon = ArtGenerator.S("Sprites/Items/rubbing"),
                        description = "The Sunstone holds Brindlemoor in one day, and only a hammer breaks it. Its three parts are on the mountain from now on: " +
                                      "a haft with a stranger in the second place you come to, a head in a chest in the third, a heart with three bound spirits in the fourth.",
                    },
                };
                EditorUtility.SetDirty(signs);
            }
            var cat = LoadOrCreate<QuestCatalog>(G + "Data/QuestCatalog.asset");
            cat.quests.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:QuestDef", new[] { folder }))
            {
                var q = AssetDatabase.LoadAssetAtPath<QuestDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (q != null) cat.quests.Add(q);
            }
            EditorUtility.SetDirty(cat);
            return cat;
        }

        /// <summary>A soft shadow on the ground under a thing ('width' in tiles): what makes it stand on the snow and not float in front of it.</summary>
        static void GroundShadow(GameObject root, Vector2 at, float width, int order)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(at.x, at.y + 1f / 16f, 0f);
            go.transform.localScale = new Vector3(width / 1.5f, 1f, 1f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = ArtGenerator.S("Sprites/Village/shadow"); r.sharedMaterial = spriteMat; r.sortingOrder = order;
        }

        static void CreatePrefabs(GameConfig cfg, PixelFont font)
        {
            var reg = LoadOrCreate<PrefabRegistry>(G + "Data/PrefabRegistry.asset");
            // Entries added by hand (new enemies / items made as prefabs in the editor) are kept across rebuilds.
            var manualEntries = new List<PrefabRegistry.Entry>(reg.entries);
            reg.entries.Clear();
            void Reg(string id, Entity e) => reg.entries.Add(new PrefabRegistry.Entry { id = id, prefab = e });
            Sprite BS2(string n) => ArtGenerator.S("Sprites/Bosses/" + n);
            string I(string n) => "Sprites/Items/" + n;

            // player
            {
                var root = NewEntityGO("Player", ArtGenerator.S("Sprites/Player/idle_0"), anims["player_idle"], 20, out _);
                var whip = new GameObject("Whip");
                whip.transform.SetParent(root.transform, false);
                var wsr = whip.AddComponent<SpriteRenderer>();
                wsr.sharedMaterial = spriteMat; wsr.sortingOrder = 21; wsr.enabled = false;
                var p = root.AddComponent<PlayerController>();
                p.displayName = GameConst.HeroName;
                p.cfg = cfg.player;
                p.animIdle = anims["player_idle"]; p.animRun = anims["player_run"]; p.animJump = anims["player_jump"]; p.animFall = anims["player_fall"];
                p.animCrouch = anims["player_crouch"]; p.animCrawl = anims["player_crawl"]; p.animClimb = anims["player_climb"]; p.animHang = anims["player_hang"]; p.animVine = anims["player_vine"];
                p.animWhip = anims["player_whip"]; p.animThrow = anims["player_throw"]; p.animStunned = anims["player_stunned"]; p.animDead = anims["player_dead"];
                p.animLookUp = anims["player_lookup"];
                p.whipRenderer = wsr;
                var glider = new GameObject("Glider");
                glider.transform.SetParent(root.transform, false);
                var gsr = glider.AddComponent<SpriteRenderer>();
                gsr.sprite = ArtGenerator.S("Sprites/Player/glider"); gsr.sharedMaterial = spriteMat; gsr.sortingOrder = 21; gsr.enabled = false;
                p.gliderRenderer = gsr;
                // the Hearth Wisp: a little light at the shoulder while one is worn (PlayerController.UpdateWisp)
                var wisp = new GameObject("Wisp");
                wisp.transform.SetParent(root.transform, false);
                var wspr = wisp.AddComponent<SpriteRenderer>();
                wspr.sprite = ArtGenerator.S("Sprites/Items/wisp"); wspr.sharedMaterial = unlitMat; wspr.sortingOrder = 22; wspr.enabled = false;
                wisp.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
                var wgl = wisp.AddComponent<GlowLight>();
                wgl.color = new Color(1f, 0.75f, 0.45f); wgl.radius = 3.2f; wgl.intensity = 0.9f; wgl.flicker = 0.25f; wgl.pulse = true; wgl.startOn = false; wgl.offset = Vector2.zero;
                p.wispRenderer = wspr;
                p.wispFrames = new[] { ArtGenerator.S("Sprites/Items/wisp_0"), ArtGenerator.S("Sprites/Items/wisp_1"), ArtGenerator.S("Sprites/Items/wisp_2"),
                                       ArtGenerator.S("Sprites/Items/wisp_3"), ArtGenerator.S("Sprites/Items/wisp_4") };
                p.bubbleSprite = ArtGenerator.S("Sprites/Props/bubble"); p.bubbleEmptySprite = ArtGenerator.S("Sprites/Props/bubble_empty");
                p.frozenIcon = ArtGenerator.S("Sprites/Props/state_frozen"); p.slowedIcon = ArtGenerator.S("Sprites/Props/state_slowed"); p.dizzyIcon = ArtGenerator.S("Sprites/Props/state_dizzy");
                p.sinkingIcon = ArtGenerator.S("Sprites/Props/state_sinking");
                p.whipBackSprite = ArtGenerator.S("Sprites/Player/whip_back");
                p.whipFrontSprite = ArtGenerator.S("Sprites/Player/whip_front");
                reg.player = SavePrefab<PlayerController>(root, "");
            }

            // enemies
            Reg("snake", Make<Snake>("Snake", "Enemies", "snake", new Vector2(0.75f, 0.45f), ArtGenerator.S("Sprites/Enemies/snake_0"), anims["snake_walk"], 14,
                (e, go, sr) => { e.animWalk = anims["snake_walk"]; e.bloodColor = new Color(0.3f, 0.6f, 0.2f); }));
            Reg("bat", Make<Bat>("Bat", "Enemies", "bat", new Vector2(0.6f, 0.5f), ArtGenerator.S("Sprites/Enemies/bat_2"), anims["bat_hang"], 14,
                (e, go, sr) => { e.animHang = anims["bat_hang"]; e.animFly = anims["bat_fly"]; }));
            Reg("emberbat", Make<Bat>("EmberBat", "Enemies", "ember bat", new Vector2(0.6f, 0.5f), ArtGenerator.S("Sprites/Enemies/emberbat_2"), anims["emberbat_hang"], 14,
                (e, go, sr) => { e.contactDamage = 2; e.goldDrop = 100; e.animHang = anims["emberbat_hang"]; e.animFly = anims["emberbat_fly"]; e.speed = 4.6f; e.accel = 12f; e.wakeRange = 7f; e.bloodColor = new Color(1f, 0.5f, 0.2f); }));
            Reg("spider", Make<Spider>("Spider", "Enemies", "spider", new Vector2(0.6f, 0.5f), ArtGenerator.S("Sprites/Enemies/spider_2"), anims["spider_hang"], 14,
                (e, go, sr) => { e.animHang = anims["spider_hang"]; e.animIdle = anims["spider_idle"]; e.animJump = anims["spider_jump"]; e.bloodColor = new Color(0.3f, 0.6f, 0.3f); }));
            Reg("toad", Make<Toad>("Toad", "Enemies", "cinder toad", new Vector2(0.7f, 0.55f), ArtGenerator.S("Sprites/Enemies/toad_0"), anims["toad_idle"], 14,
                (e, go, sr) => { e.animIdle = anims["toad_idle"]; e.animJump = anims["toad_jump"]; e.bloodColor = new Color(0.9f, 0.5f, 0.2f); }));
            Reg("brute", Make<Brute>("Brute", "Enemies", "mole brute", new Vector2(0.85f, 0.9f), ArtGenerator.S("Sprites/Enemies/brute_0"), anims["brute_walk"], 14,
                (e, go, sr) => { e.maxHealth = 3; e.contactDamage = 2; e.knockbackScale = 1.6f; e.goldDrop = 150; e.animWalk = anims["brute_walk"]; e.animCharge = anims["brute_charge"]; e.animDazed = anims["brute_dazed"]; }));
            // frozen caves
            Reg("penguin", Make<Penguin>("Penguin", "Enemies", "penguin", new Vector2(0.65f, 0.6f), ArtGenerator.S("Sprites/Enemies/penguin_0"), anims["penguin_idle"], 14,
                (e, go, sr) => { e.contactDamage = 2; e.animIdle = anims["penguin_idle"]; e.animWindup = anims["penguin_windup"]; e.animSlide = anims["penguin_slide"]; e.bloodColor = new Color(0.8f, 0.9f, 1f); }));
            Reg("walrus", Make<Walrus>("Walrus", "Enemies", "walrus hunter", new Vector2(0.85f, 1.0f), ArtGenerator.S("Sprites/Enemies/walrus_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 120; e.frames = Frames("walrus_", 4); e.bloodColor = new Color(0.7f, 0.2f, 0.2f); }));
            Reg("icedart", Make<BossShot>("IceDart", "Enemies", "an ice dart", new Vector2(0.4f, 0.15f), ArtGenerator.S("Sprites/Enemies/icedart"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.lifetime = 1.5f; e.burstColor = new Color(0.8f, 0.95f, 1f); }));
            Reg("yeti", Make<Yeti>("Yeti", "Enemies", "yeti", new Vector2(0.8f, 1.0f), ArtGenerator.S("Sprites/Enemies/yeti_0"), anims["yeti_idle"], 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.animIdle = anims["yeti_idle"]; e.animThrow = anims["yeti_throw"]; e.bloodColor = new Color(0.85f, 0.92f, 1f); }));
            Reg("snowfox", Make<SnowFox>("SnowFox", "Enemies", "snow fox", new Vector2(0.7f, 0.55f), ArtGenerator.S("Sprites/Enemies/snowfox_1"), null, 14,
                (e, go, sr) =>
                {
                    e.maxHealth = 2; e.contactDamage = 1; e.goldDrop = 50; e.bloodColor = new Color(0.85f, 0.92f, 1f);
                    e.frames = new Sprite[5]; for (int i = 0; i < 5; i++) e.frames[i] = ArtGenerator.S("Sprites/Enemies/snowfox_" + i);
                }));
            // Frostdeep's ground: thin ice (its cell's sheet, cracking), ice blocks, snowdrifts, gust vents in the walls
            Reg("thinice", Make<ThinIce>("ThinIce", "Traps", "thin ice", new Vector2(1f, 0.9f), ArtGenerator.S("Sprites/Traps/thinice_0"), null, 1,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new Sprite[3]; for (int i = 0; i < 3; i++) e.frames[i] = ArtGenerator.S("Sprites/Traps/thinice_" + i); }));
            Reg("iceblock", Make<IceBlock>("IceBlock", "Traps", "a block of ice", new Vector2(0.92f, 0.92f), ArtGenerator.S("Sprites/Traps/iceblock"), null, 4,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("snowdrift", Make<Snowdrift>("Snowdrift", "Traps", "a snowdrift", new Vector2(1.3f, 0.55f), ArtGenerator.S("Sprites/Traps/snowdrift"), null, 13,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("gustvent", Make<GustVent>("GustVent", "Traps", "a gust vent", new Vector2(1f, 1f), ArtGenerator.S("Sprites/Traps/gustvent_0"), null, 2,
                (e, go, sr) => { e.frames = new[] { ArtGenerator.S("Sprites/Traps/gustvent_0"), ArtGenerator.S("Sprites/Traps/gustvent_1") }; }));
            // Gearworks' machines: the iron door (drawn behind the rock: it rises into it), its switch, the rail cart, the
            // arc coil, and the Tinker that sets them back
            // Wyrmgut: the breathing wall (drawn over the gap it fills, in front of the back wall) and the villi carpet
            Reg(Gut.WallId, Make<BreathWall>("BreathWall", "Traps", "a breathing wall", new Vector2(1f, 3f), ArtGenerator.S("Sprites/Traps/breathwall_0"), null, 2,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Traps/breathwall_" + i); }));
            Reg(Gut.VilliId, Make<Villi>("Villi", "Traps", "villi", new Vector2(1f, 0.8f), ArtGenerator.S("Sprites/Traps/villi_0"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Traps/villi_" + i); }));
            // Wyrmgut's creatures: the tapeworm in its hole, the egg fly, its egg and the maggot out of it, the white blood cell
            {
                Sprite[] WF(string n, int count) { var a = new Sprite[count]; for (int i = 0; i < count; i++) a[i] = ArtGenerator.S($"Sprites/Enemies/{n}_{i}"); return a; }
                Reg(Gut.TapewormId, Make<Tapeworm>("Tapeworm", "Enemies", "tapeworm", new Vector2(0.8f, 0.8f), ArtGenerator.S("Sprites/Enemies/tapeworm_0"), null, 14,
                    (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 60; e.bloodColor = new Color(0.9f, 0.85f, 0.65f); e.frames = WF("tapeworm", 4); }));
                Reg(Gut.FlyId, Make<EggFly>("EggFly", "Enemies", "egg fly", new Vector2(0.7f, 0.5f), ArtGenerator.S("Sprites/Enemies/eggfly_0"), null, 14,
                    (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 60; e.gravity = 0f; e.contactDamage = 0; e.bloodColor = new Color(0.45f, 0.6f, 0.35f); e.frames = WF("eggfly", 3); }));
                Reg(Gut.EggId, Make<FlyEgg>("FlyEgg", "Enemies", "fly egg", new Vector2(0.4f, 0.5f), ArtGenerator.S("Sprites/Enemies/flyegg_0"), null, 13,
                    (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 0; e.heartDropChance = 0f; e.contactDamage = 0; e.flipWithFacing = false; e.bloodColor = new Color(0.95f, 0.9f, 0.6f); e.frames = WF("flyegg", 2); }));
                Reg(Gut.MaggotId, Make<Maggot>("Maggot", "Enemies", "maggot", new Vector2(0.7f, 0.4f), ArtGenerator.S("Sprites/Enemies/maggot_0"), null, 14,
                    (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 0; e.heartDropChance = 0f; e.bloodColor = new Color(0.9f, 0.85f, 0.65f); e.frames = WF("maggot", 3); }));
                Reg(Gut.CellId, Make<BloodCell>("BloodCell", "Enemies", "white blood cell", new Vector2(0.9f, 0.9f), ArtGenerator.S("Sprites/Enemies/bloodcell_0"), null, 14,
                    (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 80; e.gravity = 0f; e.flipWithFacing = false; e.bloodColor = new Color(0.85f, 0.82f, 0.95f); e.frames = WF("bloodcell", 4); e.swellSprite = ArtGenerator.S("Sprites/Enemies/bloodcellswell"); }));
                Reg(Gut.MacrophageId, Make<Macrophage>("Macrophage", "Enemies", "macrophage", new Vector2(1.2f, 0.75f), ArtGenerator.S("Sprites/Enemies/macrophage_0"), null, 14,
                    (e, go, sr) => { e.maxHealth = 3; e.goldDrop = 100; e.bloodColor = new Color(0.9f, 0.82f, 0.55f); e.frames = WF("macrophage", 6); }));
                Reg(Gut.VeinId, Make<SpurtVein>("SpurtVein", "Enemies", "spurting vein", new Vector2(0.75f, 1.6f), ArtGenerator.S("Sprites/Enemies/vein_0"), null, 13,
                    (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 60; e.gravity = 0f; e.bloodColor = new Color(0.75f, 0.1f, 0.15f); e.frames = WF("vein", 5);
                        e.jetFrames = WF("veinjet", 2); e.splashSprite = ArtGenerator.S("Sprites/Enemies/veinsplash"); }));
                // its boss: the Scolex under the floor of her hall, her tail and the segments she sheds
                Sprite[] BF(string n, int count) { var a = new Sprite[count]; for (int i = 0; i < count; i++) a[i] = ArtGenerator.S($"Sprites/Bosses/{n}_{i}"); return a; }
                Reg("scolextail", Make<ScolexTail>("ScolexTail", "Enemies", "the Scolex's tail", new Vector2(1.2f, 2.6f), ArtGenerator.S("Sprites/Bosses/scolextail_0"), null, 14,
                    (e, go, sr) => { e.frames = BF("scolextail", 3); }));
                Reg("proglottid", Make<Proglottid>("Proglottid", "Enemies", "a shed segment", new Vector2(0.8f, 0.4f), ArtGenerator.S("Sprites/Bosses/proglottid_0"), null, 16,
                    (e, go, sr) => { e.maxHealth = 2; e.contactDamage = 1; e.goldDrop = 0; e.heartDropChance = 0f; e.bloodColor = new Color(0.9f, 0.85f, 0.65f); e.frames = BF("proglottid", 2); }));
                // its late boss: the Wyrmheart, its valves, its clots and the flesh wave of its beat
                Reg("heartvalve", Make<HeartValve>("HeartValve", "Enemies", "a valve", new Vector2(0.8f, 0.8f), ArtGenerator.S("Sprites/Bosses/heartvalve_0"), null, 16,
                    (e, go, sr) => { e.flipWithFacing = false; e.frames = BF("heartvalve", 3); }));
                Reg("clot", Make<Clot>("Clot", "Enemies", "a clot", new Vector2(0.6f, 0.6f), ArtGenerator.S("Sprites/Bosses/clot_0"), null, 32,
                    (e, go, sr) => { e.flipWithFacing = false; e.fall = 30f; e.damage = 1; e.lifetime = 4f; e.burstColor = new Color(0.5f, 0.05f, 0.1f); e.frames = BF("clot", 2); e.framesPerSecond = 8f; e.burstAnim = anims["clotburst"]; }));
                Reg("fleshwave", Make<BossShot>("FleshWave", "Enemies", "shockwave", new Vector2(0.7f, 1.2f), ArtGenerator.S("Sprites/Bosses/fleshwave_0"), null, 32,
                    (e, go, sr) => { e.flipWithFacing = false; e.flipByVelocity = true; e.damage = 2; e.lifetime = 4f; e.burstColor = new Color(0.8f, 0.3f, 0.35f); e.floorTrail = true; e.frames = BF("fleshwave", 2); e.framesPerSecond = 10f; }));
                Reg("wyrmheart", Make<Wyrmheart>("Wyrmheart", "Enemies", "The Wyrmheart", new Vector2(4f, 1f), ArtGenerator.S("Sprites/Bosses/wyrmheart_0"), null, 12,
                    (e, go, sr) =>
                    {
                        e.maxHealth = 20; e.contactDamage = 0; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = false; e.shockId = "fleshwave";
                        e.frames = BF("wyrmheart", 4); e.veinFrames = WF("vein", 4); e.jetFrames = WF("veinjet", 2);
                        e.animCounter = null; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Burst;
                        e.bloodColor = new Color(0.6f, 0.05f, 0.1f);
                    }));
                Reg("scolex", Make<Scolex>("Scolex", "Enemies", "The Scolex", new Vector2(1.6f, 3.4f), ArtGenerator.S("Sprites/Bosses/scolex_0"), null, 15,
                    (e, go, sr) =>
                    {
                        e.maxHealth = 20; e.contactDamage = 0; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                        e.frames = BF("scolex", 5); e.holeSprite = ArtGenerator.S("Sprites/Bosses/scolexhole");
                        e.animCounter = null; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Buck; e.counterFxScale = 2f;
                        e.bloodColor = new Color(0.9f, 0.85f, 0.65f);
                    }));
            }
            Reg("powerdoor", Make<PowerDoor>("PowerDoor", "Traps", "an iron door", new Vector2(1f, 3f), ArtGenerator.S("Sprites/Traps/powerdoor"), null, -5,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("powerswitch", Make<PowerSwitch>("PowerSwitch", "Traps", "a switch", new Vector2(0.7f, 0.9f), ArtGenerator.S("Sprites/Traps/switch_0"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Traps/switch_0"), ArtGenerator.S("Sprites/Traps/switch_1") }; }));
            Reg("railcart", Make<RailCart>("RailCart", "Traps", "a rail cart", new Vector2(3f, 1f), ArtGenerator.S("Sprites/Traps/railcart"), null, 3,
                (e, go, sr) => { e.flipWithFacing = false; e.railSprite = ArtGenerator.S("Sprites/Traps/cartrail"); }));
            Reg("arccoil", Make<ArcCoil>("ArcCoil", "Traps", "an arc coil", new Vector2(0.6f, 1.2f), ArtGenerator.S("Sprites/Traps/coilpost_0"), null, 5,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    e.postFrames = new[] { ArtGenerator.S("Sprites/Traps/coilpost_0"), ArtGenerator.S("Sprites/Traps/coilpost_1") };
                    e.arcFrames = new Sprite[3]; for (int i = 0; i < 3; i++) e.arcFrames[i] = ArtGenerator.S("Sprites/Traps/coilarc_" + i);
                }));
            // Emberdeep's workings: the timber prop and the rock it lets fall, the gas pocket, the ore cart on its rail, the
            // winch lift, the tripwire charge, the mine torch; the Miner and the mine rat
            Reg("timberprop", Make<TimberProp>("TimberProp", "Traps", "a timber prop", new Vector2(0.5f, 2f), ArtGenerator.S("Sprites/Traps/timberpost_0"), null, 2,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    e.postFrames = new[] { ArtGenerator.S("Sprites/Traps/timberpost_0"), ArtGenerator.S("Sprites/Traps/timberpost_1") };
                    e.capSprite = ArtGenerator.S("Sprites/Traps/timbercap");
                    e.looseFrames = new[] { ArtGenerator.S("Sprites/Traps/looserock_0"), ArtGenerator.S("Sprites/Traps/looserock_1") };
                }));
            Reg("fallrock", Make<FallingRock>("FallingRock", "Traps", "falling rock", new Vector2(0.7f, 0.7f), ArtGenerator.S("Sprites/Traps/fallrock_0"), null, 15,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Traps/fallrock_" + i); }));
            Reg("gaspocket", Make<GasPocket>("GasPocket", "Traps", "a gas pocket", new Vector2(1f, 1f), ArtGenerator.S("Sprites/Traps/gaspocket_0"), null, 2,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Traps/gaspocket_" + i); }));
            Reg("orecart", Make<OreCart>("OreCart", "Traps", "an ore cart", new Vector2(1.5f, 0.9f), ArtGenerator.S("Sprites/Traps/orecart"), null, 5,
                (e, go, sr) => { e.flipWithFacing = false; e.railSprite = ArtGenerator.S("Sprites/Traps/minerail"); e.bufferSprite = ArtGenerator.S("Sprites/Traps/railbuffer"); }));
            Reg("winchlift", Make<WinchLift>("WinchLift", "Traps", "a winch lift", new Vector2(3f, 1.6f), ArtGenerator.S("Sprites/Traps/liftdeck"), null, 3,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    e.deckSprite = ArtGenerator.S("Sprites/Traps/liftdeck"); e.ropeSprite = ArtGenerator.S("Sprites/Traps/liftrope");
                    e.winchFrames = new[] { ArtGenerator.S("Sprites/Traps/winch_0"), ArtGenerator.S("Sprites/Traps/winch_1") };
                }));
            Reg("tripcharge", Make<TripCharge>("TripCharge", "Traps", "a tripwire charge", new Vector2(4f, 0.3f), ArtGenerator.S("Sprites/Traps/tripcharge_0"), null, 4,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false; e.wireSprite = ArtGenerator.S("Sprites/Traps/tripwire");
                    e.frames = new[] { ArtGenerator.S("Sprites/Traps/tripcharge_0"), ArtGenerator.S("Sprites/Traps/tripcharge_1") };
                }));
            Reg("minetorch", Make<MineTorch>("MineTorch", "Items", "mine torch", new Vector2(0.3f, 0.6f), ArtGenerator.S("Sprites/Items/minetorch"), null, 12,
                (e, go, sr) => { e.flipWithFacing = false; e.impactSfx = "thud"; e.throwDamage = 0; }));
            Reg("miner", Make<Miner>("Miner", "Enemies", "miner", new Vector2(0.6f, 0.95f), ArtGenerator.S("Sprites/Enemies/miner_0"), null, 14,
                (e, go, sr) =>
                {
                    e.maxHealth = 3; e.contactDamage = 1; e.goldDrop = 100; e.bloodColor = new Color(0.6f, 0.12f, 0.12f);
                    e.frames = new Sprite[5]; for (int i = 0; i < 5; i++) e.frames[i] = ArtGenerator.S("Sprites/Enemies/miner_" + i);
                }));
            // ---- the creatures that took the plain bat's, spider's and snake's places (04/12, Docs/NEW_CREATURES.md)
            Reg("leech", Make<Leech>("Leech", "Enemies", "leech", new Vector2(0.45f, 0.5f), ArtGenerator.S("Sprites/Enemies/leech_hang_0"), null, 14,
                (e, go, sr) =>
                {
                    e.maxHealth = 1; e.goldDrop = 0; e.goldChance = 0f; e.bloodColor = new Color(0.45f, 0.1f, 0.1f);
                    e.hangFrames = Frames("leech_hang_", 2); e.crawlFrames = Frames("leech_crawl_", 3); e.ballFrames = Frames("leech_ball_", 2);
                }));
            Reg("flyingsquirrel", Make<FlyingSquirrel>("FlyingSquirrel", "Enemies", "flying squirrel", new Vector2(0.6f, 0.55f), ArtGenerator.S("Sprites/Enemies/squirrel_hang"), null, 14,
                (e, go, sr) =>
                {
                    e.maxHealth = 1; e.goldDrop = 50; e.bloodColor = new Color(0.6f, 0.15f, 0.12f);
                    e.hangSprite = ArtGenerator.S("Sprites/Enemies/squirrel_hang"); e.glideSprite = ArtGenerator.S("Sprites/Enemies/squirrel_glide"); e.groundFrames = Frames("squirrel_", 4);
                }));
            Reg("hedgehog", Make<Hedgehog>("Hedgehog", "Enemies", "hedgehog", new Vector2(0.8f, 0.55f), ArtGenerator.S("Sprites/Enemies/hedgehog_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.bloodColor = new Color(0.6f, 0.15f, 0.12f); e.frames = Frames("hedgehog_", 4); }));
            Reg("quill", Make<BossShot>("Quill", "Enemies", "a spine", new Vector2(0.3f, 0.2f), ArtGenerator.S("Sprites/Enemies/quill"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.lifetime = 0.6f; e.burstColor = new Color(0.85f, 0.78f, 0.6f); }));
            Reg("stingerbee", Make<StingerBee>("StingerBee", "Enemies", "stinger bee", new Vector2(0.7f, 0.6f), ArtGenerator.S("Sprites/Enemies/stingerbee_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 50; e.bloodColor = new Color(0.95f, 0.75f, 0.3f); e.frames = Frames("stingerbee_", 4); }));
            Reg("sting", Make<BossShot>("Sting", "Enemies", "a sting", new Vector2(0.3f, 0.2f), ArtGenerator.S("Sprites/Enemies/sting"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.lifetime = 0.9f; e.burstColor = new Color(1f, 0.85f, 0.4f); }));
            Reg("hivebeetle", Make<HiveBeetle>("HiveBeetle", "Enemies", "hive beetle", new Vector2(0.8f, 0.62f), ArtGenerator.S("Sprites/Enemies/hivebeetle_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 50; e.bloodColor = new Color(0.55f, 0.4f, 0.2f); e.frames = Frames("hivebeetle_", 4); }));
            Reg("kobold", Make<Kobold>("Kobold", "Enemies", "kobold", new Vector2(0.6f, 0.9f), ArtGenerator.S("Sprites/Enemies/kobold_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 100; e.bloodColor = new Color(0.5f, 0.5f, 0.45f); e.frames = Frames("kobold_", 5); }));
            Reg("oreshot", Make<BossShot>("OreShot", "Enemies", "a lump of ore", new Vector2(0.4f, 0.35f), ArtGenerator.S("Sprites/Items/orelump"), null, 16,
                (e, go, sr) => { e.flipWithFacing = false; e.fall = 30f; e.lifetime = 3f; e.burstColor = new Color(0.6f, 0.58f, 0.62f); }));
            Reg("minerat", Make<MineRat>("MineRat", "Enemies", "mine rat", new Vector2(0.6f, 0.4f), ArtGenerator.S("Sprites/Enemies/minerat_0"), null, 14,
                (e, go, sr) =>
                {
                    e.maxHealth = 1; e.contactDamage = 1; e.goldDrop = 0; e.goldChance = 0f; e.bloodColor = new Color(0.55f, 0.1f, 0.12f);
                    e.frames = new Sprite[3]; for (int i = 0; i < 3; i++) e.frames[i] = ArtGenerator.S("Sprites/Enemies/minerat_" + i);
                }));
            Reg("tinker", Make<Tinker>("Tinker", "Enemies", "tinker", new Vector2(0.6f, 0.65f), ArtGenerator.S("Sprites/Enemies/tinker_0"), null, 14,
                (e, go, sr) =>
                {
                    e.maxHealth = 1; e.contactDamage = 1; e.goldDrop = 50; e.bloodColor = new Color(0.75f, 0.7f, 0.55f);
                    e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Enemies/tinker_" + i);
                }));
            Reg("gearbat", Make<GearBat>("GearBat", "Enemies", "clockwork bat", new Vector2(0.6f, 0.5f), ArtGenerator.S("Sprites/Enemies/gearbat_2"), anims["gearbat_hang"], 14,
                (e, go, sr) => { e.animHang = anims["gearbat_hang"]; e.animFly = anims["gearbat_fly"]; e.bloodColor = new Color(0.75f, 0.6f, 0.3f); }));
            Reg("gearwreck", Make<Bomb>("GearWreck", "Items", "a clockwork bat's wreck", new Vector2(0.5f, 0.4f), ArtGenerator.S("Sprites/Items/gearwreck_0"), anims["gearwreck_idle"], 12,
                (e, g, s) => { e.animLit = anims["gearwreck_lit"]; e.fuse = 2f; e.radius = 1.6f; e.bounce = 0.3f; e.damageSpeed = 8f; e.flipWithFacing = false; }));
            Reg("frostbat", Make<FrostBat>("FrostBat", "Enemies", "frost bat", new Vector2(0.6f, 0.5f), ArtGenerator.S("Sprites/Enemies/frostbat_2"), anims["frostbat_hang"], 14,
                (e, go, sr) => { e.animHang = anims["frostbat_hang"]; e.animFly = anims["frostbat_fly"]; e.speed = 3.9f; e.bloodColor = new Color(0.7f, 0.88f, 1f); }));
            Reg("snowball", Make<Snowball>("Snowball", "Enemies", "snowball", new Vector2(0.3f, 0.3f), ArtGenerator.S(I("snowball")), null, 16,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("icechunk", Make<IceChunk>("IceChunk", "Items", "ice chunk", new Vector2(0.45f, 0.4f), ArtGenerator.S(I("icechunk")), null, 12,
                (e, g, s) => { e.flipWithFacing = false; e.impactSfx = "thud"; }));
            // Shardlight Geode: the resonant crystal and its shards, the light lens, its creatures, the Facet and its volley
            Reg("crystal", Make<ResonantCrystal>("ResonantCrystal", "Traps", "resonant crystal", new Vector2(0.8f, 0.95f), ArtGenerator.S("Sprites/Traps/crystal_0"), null, 7,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Traps/crystal_0"), ArtGenerator.S("Sprites/Traps/crystal_1"), ArtGenerator.S("Sprites/Traps/crystal_2") }; }));
            Reg("crystalshard", Make<CrystalShard>("CrystalShard", "Traps", "crystal shard", new Vector2(0.35f, 0.25f), ArtGenerator.S("Sprites/Traps/crystalshard"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; sr.sharedMaterial = unlitMat; }));
            Reg("lightlens", Make<LightLens>("LightLens", "Traps", "light lens", new Vector2(0.9f, 0.6f), ArtGenerator.S("Sprites/Traps/lens"), null, 7,
                (e, go, sr) => { e.flipWithFacing = false; e.beamMaterial = unlitMat; }));
            Reg("shardling", Make<Shardling>("Shardling", "Enemies", "shardling", new Vector2(0.9f, 0.6f), ArtGenerator.S("Sprites/Enemies/shardling_0"), anims["shardling_walk"], 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.stompable = false; e.animWalk = anims["shardling_walk"]; e.animRush = anims["shardling_rush"]; e.bloodColor = new Color(0.6f, 0.9f, 1f); }));
            Reg("shardlet", Make<Shardling>("Shardlet", "Enemies", "shardlet", new Vector2(0.5f, 0.38f), ArtGenerator.S("Sprites/Enemies/shardlet_0"), anims["shardlet_walk"], 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 0; e.heartDropChance = 0f; e.stompable = false; e.splitId = ""; e.speed = 2.2f; e.rushSpeed = 9f; e.rushWindup = 0.3f; e.rushRange = 3.5f; e.animWalk = anims["shardlet_walk"]; e.animRush = anims["shardlet_walk"]; e.bloodColor = new Color(0.6f, 0.9f, 1f); }));
            Reg("bellsnail", Make<BellSnail>("BellSnail", "Enemies", "bell snail", new Vector2(0.7f, 0.6f), ArtGenerator.S("Sprites/Enemies/bellsnail_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 60; e.ringMaterial = unlitMat; e.warnSprite = ArtGenerator.S("Center/soundwarn"); e.waveSprite = ArtGenerator.S("Center/soundwave"); e.frames = Frames("bellsnail_", 4); e.bloodColor = new Color(0.8f, 0.75f, 0.9f); }));
            Reg("glint", Make<Glint>("Glint", "Enemies", "glint", new Vector2(0.6f, 0.55f), ArtGenerator.S("Sprites/Enemies/glint_2"), anims["glint_hang"], 14,
                (e, go, sr) => { e.goldDrop = 100; e.beamMaterial = unlitMat; e.animHang = anims["glint_hang"]; e.animFly = anims["glint_fly"]; e.bloodColor = new Color(0.85f, 0.7f, 1f); }));
            // the mimic, once for every thing it can pose as: the picture, the size, the glow and the place in the draw order of the real thing
            var mimicLike = new Dictionary<string, (string like, Vector2 size, int order)>
            {
                ["gem"] = ("Gem", new Vector2(0.4f, 0.4f), 11), ["pot"] = ("Pot", new Vector2(0.55f, 0.6f), 12), ["crate"] = ("Crate", new Vector2(0.7f, 0.65f), 12),
            };
            foreach (var mk in ArtGenerator.MimicDisguises)
            {
                var ml = mimicLike[mk.key];
                string pid = "Mimic_" + mk.key;
                if (highlights.TryGetValue(ml.like, out var mh)) highlights[pid] = mh;
                if (glows.TryGetValue(ml.like, out var mg)) glows[pid] = mg;
                SpriteAnim dormant = anims["mimic_" + mk.key + "_dormant"], awake = anims["mimic_" + mk.key + "_awake"];
                var mp = Make<Mimic>(pid, "Enemies", "mimic", ml.size, ArtGenerator.S(mk.sprite), dormant, ml.order,
                    (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 150; e.goldChance = 1f; e.heartDropChance = 0f; e.flipWithFacing = false; e.animDormant = dormant; e.animAwake = awake; e.bloodColor = new Color(0.4f, 0.9f, 0.6f); e.lensMark = ArtGenerator.S("Center/truthmark"); e.markMaterial = unlitMat; });
                Reg("mimic_" + mk.key, mp);
                if (mk.key == "gem") Reg("mimic", mp);
            }
            // the Facet: the body is a picture on the back wall (drawn behind the rock, hung from its forehead); the fists are the fight
            Reg("facet", Make<FacetGolem>("Facet", "Enemies", "The Facet", new Vector2(1f, 0.6f), ArtGenerator.S("Sprites/Bosses/facet_0"), anims["facet_idle"], -9,
                (e, go, sr) => { e.maxHealth = 40; e.contactDamage = 0; e.stompable = false; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.flipWithFacing = false; e.beamMaterial = unlitMat; e.animIdle = anims["facet_idle"]; e.animStrike = anims["facet_strike"]; e.animCracked = anims["facet_cracked"]; e.bloodColor = new Color(0.6f, 0.9f, 1f); }));
            Reg("facetfist", Make<FacetFist>("FacetFist", "Enemies", "the Facet's fist", new Vector2(2.5f, 1.6f), ArtGenerator.S("Sprites/Bosses/facetfist_0"), null, 15,
                (e, go, sr) => { e.maxHealth = 1; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Bosses/facetfist_0"), ArtGenerator.S("Sprites/Bosses/facetfist_1") }; e.bloodColor = new Color(0.6f, 0.9f, 1f); }));
            // Drowned Grotto: the water itself, the whirlpool, its creatures, the Deepjaw and its spout
            Reg(WaterPools.ViewId, Make<WaterView>("Water", "Traps", "water", new Vector2(1f, 1f), ArtGenerator.S("Center/unit_square_foot"), null, 30,
                (e, go, sr) => { e.flipWithFacing = false; e.square = ArtGenerator.S("Center/unit_square_foot"); }));
            Reg("whirlpool", Make<Whirlpool>("Whirlpool", "Traps", "a whirlpool", new Vector2(2f, 2f), ArtGenerator.S("Sprites/Traps/whirlpool_0"), null, 29,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Traps/whirlpool_0"), ArtGenerator.S("Sprites/Traps/whirlpool_1"), ArtGenerator.S("Sprites/Traps/whirlpool_2"), ArtGenerator.S("Sprites/Traps/whirlpool_3") }; }));
            Reg("piranha", Make<Piranha>("Piranha", "Enemies", "piranha", new Vector2(1.25f, 0.5f), ArtGenerator.S("Sprites/Enemies/piranha_0"), anims["piranha_swim"], 14,
                (e, go, sr) => { e.goldDrop = 50; e.goldChance = 0.4f; e.heartDropChance = 0.03f; e.animSwim = anims["piranha_swim"]; e.animBite = anims["piranha_bite"]; e.bloodColor = new Color(0.75f, 0.15f, 0.15f); }));
            Reg("jelly", Make<Jelly>("Jelly", "Enemies", "jellyfish", new Vector2(1f, 0.8f), ArtGenerator.S("Sprites/Enemies/jelly_0"), anims["jelly_pulse"], 14,
                (e, go, sr) => { e.goldDrop = 50; e.goldChance = 0.3f; e.heartDropChance = 0.04f; e.stompable = false; e.flipWithFacing = false; e.animPulse = anims["jelly_pulse"]; e.bloodColor = new Color(0.8f, 0.65f, 1f); }));
            Reg("crab", Make<Crab>("Crab", "Enemies", "crab", new Vector2(1.5f, 0.6f), ArtGenerator.S("Sprites/Enemies/crab_0"), anims["crab_walk"], 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.animWalk = anims["crab_walk"]; e.animClaws = anims["crab_claws"]; e.bloodColor = new Color(0.95f, 0.6f, 0.45f); }));
            Reg("watershot", Make<BossShot>("WaterShot", "Enemies", "water", new Vector2(0.4f, 0.4f), ArtGenerator.S("Sprites/Bosses/watershot"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.burstColor = new Color(0.6f, 0.85f, 1f); }));
            Reg("deepjaw", Make<Deepjaw>("Deepjaw", "Enemies", "Deepjaw", new Vector2(3f, 2.2f), ArtGenerator.S("Sprites/Bosses/deepjaw_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 30; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    e.headFrames = new[] { ArtGenerator.S("Sprites/Bosses/deepjaw_0"), ArtGenerator.S("Sprites/Bosses/deepjaw_1"), ArtGenerator.S("Sprites/Bosses/deepjaw_2") };
                    e.segments = 0; e.bodySprite = null; e.tailSprite = null; e.finSprite = null;      // (an anglerfish: one body; its own lantern shows where it will leap)
                    e.animCounter = null; e.counterFx = anims["cfx_bite"]; e.counterMotion = Boss.CounterMotion.Buck; e.counterFxScale = 1.4f;
                    e.bloodColor = new Color(0.5f, 0.8f, 0.75f);
                }));
            // Mossroot's second boss (fought when the caverns come third or fourth): Mossfang, its venom glob and puddle
            Reg("venompuddle", Make<VenomPuddle>("VenomPuddle", "Traps", "venom", new Vector2(1.5f, 0.3f), ArtGenerator.S("Sprites/Traps/venompuddle"), null, 9,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("venomglob", Make<BossShot>("VenomGlob", "Enemies", "venom", new Vector2(0.4f, 0.4f), ArtGenerator.S("Sprites/Bosses/venomglob"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.fall = 30f; e.leaveOnLand = "venompuddle"; e.lifetime = 3f; e.burstColor = new Color(0.55f, 0.95f, 0.35f); }));
            Reg("snakeegg", Make<EggSac>("SnakeEgg", "Enemies", "snake eggs", new Vector2(0.75f, 0.55f), ArtGenerator.S("Sprites/Enemies/snakeegg_0"), anims["snakeegg_pulse"], 13,
                (e, go, sr) => { e.goldDrop = 0; e.heartDropChance = 0f; e.hatchId = "snake"; e.hatchTime = 4f; e.animPulse = anims["snakeegg_pulse"]; e.flipWithFacing = false; e.bloodColor = new Color(0.92f, 0.9f, 0.78f); }));
            // Sporegloom's second boss: the Mycelord, its spore pods (a puffshroom grows out of each) and its drifting spores
            Reg("sporepod", Make<EggSac>("SporePod", "Enemies", "a spore pod", new Vector2(0.75f, 0.7f), ArtGenerator.S("Sprites/Enemies/sporepod_0"), anims["sporepod_pulse"], 13,
                (e, go, sr) => { e.goldDrop = 0; e.heartDropChance = 0f; e.hatchId = "puffshroom"; e.hatchTime = 3.5f; e.animPulse = anims["sporepod_pulse"]; e.flipWithFacing = false; e.bloodColor = new Color(0.62f, 1f, 0.5f); }));
            Reg("sporemote", Make<BossShot>("SporeMote", "Enemies", "spores", new Vector2(0.4f, 0.4f), ArtGenerator.S("Sprites/Bosses/sporemote"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.homing = 4.5f; e.homeSpeed = 2.8f; e.homeDelay = 0.45f; e.lifetime = 4.5f; e.burstColor = new Color(0.55f, 1f, 0.8f); }));
            Reg("mycelord", Make<Mycelord>("Mycelord", "Enemies", "Mycelord", new Vector2(2.4f, 2.6f), ArtGenerator.S("Sprites/Bosses/mycelord_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 34; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    var fr = new Sprite[6];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/mycelord_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Burst; e.counterFxScale = 1.4f;
                    e.bloodColor = new Color(0.62f, 1f, 0.5f);
                }));
            // Sunfall's second boss: Thunderhorn and its bolts
            Reg("lightning", Make<LightningBolt>("LightningBolt", "Traps", "lightning", new Vector2(0.9f, 1f), ArtGenerator.S("Sprites/Traps/lightning"), null, 31,
                (e, go, sr) => { e.flipWithFacing = false; e.markSprite = ArtGenerator.S("Sprites/Traps/lightning_mark"); }));
            Reg("thunderhorn", Make<Thunderhorn>("Thunderhorn", "Enemies", "Thunderhorn", new Vector2(2.4f, 1.8f), ArtGenerator.S("Sprites/Bosses/thunderhorn_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 36; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    var fr = new Sprite[7];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/thunderhorn_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Buck; e.counterFxScale = 1.3f;
                    e.bloodColor = new Color(0.85f, 0.8f, 0.7f);
                }));
            // Frostdeep's second boss: the Rimecaller, her ice spikes, her orb and its shards
            Reg("icespike", Make<IceSpike>("IceSpike", "Traps", "an ice spike", new Vector2(0.8f, 1.6f), ArtGenerator.S("Sprites/Traps/icespike"), null, 9,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("iceshard", Make<BossShot>("IceShard", "Enemies", "ice", new Vector2(0.3f, 0.3f), ArtGenerator.S("Sprites/Bosses/iceshard"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.lifetime = 1.6f; e.chill = 0.5f; e.burstColor = new Color(0.8f, 0.95f, 1f); }));
            Reg("iceorb", Make<BossShot>("IceOrb", "Enemies", "ice", new Vector2(0.7f, 0.7f), ArtGenerator.S("Sprites/Bosses/iceorb"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.fall = 26f; e.lifetime = 3f; e.chill = 0.8f; e.shatterCount = 6; e.shatterInto = "iceshard"; e.shatterSpeed = 7.5f; e.burstColor = new Color(0.8f, 0.95f, 1f); }));
            Reg("rimecaller", Make<Rimecaller>("Rimecaller", "Enemies", "Rimecaller", new Vector2(1.5f, 2.4f), ArtGenerator.S("Sprites/Bosses/rimecaller_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 34; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true; e.gravity = 0f;
                    var fr = new Sprite[6];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/rimecaller_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_frost"]; e.counterMotion = Boss.CounterMotion.Burst; e.counterFxScale = 1.3f;
                    e.bloodColor = new Color(0.75f, 0.9f, 1f);
                }));
            // Emberdeep's second boss: Cindermaw and its tongue
            Reg("cindermawtongue", Make<CindermawTongue>("CindermawTongue", "Enemies", "Cindermaw's tongue", new Vector2(1f, 0.4f), ArtGenerator.S("Sprites/Bosses/cindermaw_tongue"), null, 16,
                (e, go, sr) => { e.flipWithFacing = false; e.stompable = false; e.goldDrop = 0; e.heartDropChance = 0f; e.contactDamage = 0; e.tipSprite = ArtGenerator.S("Sprites/Bosses/cindermaw_tip"); e.bloodColor = new Color(0.9f, 0.4f, 0.45f); }));
            Reg("cindermaw", Make<Cindermaw>("Cindermaw", "Enemies", "Cindermaw", new Vector2(2.8f, 2f), ArtGenerator.S("Sprites/Bosses/cindermaw_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 38; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    var fr = new Sprite[6];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/cindermaw_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Burst; e.counterFxScale = 1.4f;
                    e.bloodColor = new Color(1f, 0.55f, 0.25f);
                }));
            Reg("mossfang", Make<Mossfang>("Mossfang", "Enemies", "Mossfang", new Vector2(2.6f, 2.3f), ArtGenerator.S("Sprites/Bosses/mossfang_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 36; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    var fr = new Sprite[7];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/mossfang_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_bite"]; e.counterMotion = Boss.CounterMotion.Buck; e.counterFxScale = 1.3f;
                    e.bloodColor = new Color(0.45f, 0.6f, 0.3f);
                }));
            // Sandsunk Tombs: quicksand, the spear plate, its creatures, the Dune Queen and her spit
            Reg("quicksand", Make<Quicksand>("Quicksand", "Traps", "quicksand", new Vector2(1f, 0.3f), ArtGenerator.S("Sprites/Props/quicksand_0"), anims["quicksand_flow"], 3,
                (e, go, sr) => { e.flipWithFacing = false; e.animFlow = anims["quicksand_flow"]; }));
            Reg("sandpillar", Make<SandPillar>("SandPillar", "Traps", "stone slab", new Vector2(2f, 1f), ArtGenerator.S("Sprites/Props/sandpillar"), null, 5,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    e.riseFrames = new Sprite[8];
                    for (int n = 1; n <= 8; n++) e.riseFrames[n - 1] = ArtGenerator.S($"Sprites/Props/sandpillar_r{n}");
                }));
            Reg("speartrap", Make<SpearTrap>("SpearTrap", "Traps", "spear trap", new Vector2(0.8f, 1.15f), ArtGenerator.S("Sprites/Traps/spear_0"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Traps/spear_0"), ArtGenerator.S("Sprites/Traps/spear_1"), ArtGenerator.S("Sprites/Traps/spear_2") }; }));
            Reg("scarab", Make<Scarab>("Scarab", "Enemies", "scarab", new Vector2(0.55f, 0.35f), ArtGenerator.S("Sprites/Enemies/scarab_0"), anims["scarab_walk"], 14,
                (e, go, sr) => { e.goldDrop = 50; e.goldChance = 0.35f; e.heartDropChance = 0.02f; e.animWalk = anims["scarab_walk"]; e.bloodColor = new Color(0.3f, 0.7f, 0.75f); }));
            Reg("templecat", Make<TempleCat>("TempleCat", "Enemies", "temple cat", new Vector2(0.8f, 0.7f), ArtGenerator.S("Sprites/Enemies/templecat_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.frames = Frames("templecat_", 5); e.bloodColor = new Color(0.45f, 0.47f, 0.55f); }));
            Reg("mummy", Make<Mummy>("Mummy", "Enemies", "mummy", new Vector2(0.65f, 1.15f), ArtGenerator.S("Sprites/Enemies/mummy_0"), anims["mummy_walk"], 14,
                (e, go, sr) => { e.maxHealth = 3; e.goldDrop = 100; e.animWalk = anims["mummy_walk"]; e.animGrab = anims["mummy_grab"]; e.bloodColor = new Color(0.85f, 0.8f, 0.65f); }));
            Reg("mummywrap", Make<MummyWrap>("MummyWrap", "Enemies", "wrapping", new Vector2(0.7f, 0.3f), ArtGenerator.S("Sprites/Enemies/mummywrap"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("sandworm", Make<SandWorm>("SandWorm", "Enemies", "sand worm", new Vector2(0.6f, 1.4f), ArtGenerator.S("Sprites/Enemies/sandworm_0"), anims["sandworm_mound"], 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.animMound = anims["sandworm_mound"]; e.animOut = anims["sandworm_out"]; e.bloodColor = new Color(0.8f, 0.5f, 0.3f); }));
            Reg("sandshot", Make<BossShot>("SandShot", "Enemies", "sand", new Vector2(0.35f, 0.35f), ArtGenerator.S("Sprites/Bosses/sandshot"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.burstColor = new Color(0.95f, 0.8f, 0.5f); }));
            Reg("dunequeen", Make<DuneQueen>("DuneQueen", "Enemies", "Dune Queen", new Vector2(2.1f, 2.9f), ArtGenerator.S("Sprites/Bosses/dunequeen_0"), anims["dunequeen_idle"], 15,
                (e, go, sr) => { e.maxHealth = 28; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.animIdle = anims["dunequeen_idle"]; e.animRear = anims["dunequeen_rear"]; e.animMound = anims["dunequeen_mound"]; e.animCounter = anims["dunequeen_rear"]; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Buck; e.counterFxScale = 1.6f; e.bloodColor = new Color(0.85f, 0.6f, 0.35f); }));
            // Gearworks: its machines, their bolt, the conveyor belt
            Reg("sentry", Make<Sentry>("Sentry", "Enemies", "sentry", new Vector2(0.75f, 0.95f), ArtGenerator.S("Sprites/Enemies/sentry_0"), anims["sentry_walk"], 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.animWalk = anims["sentry_walk"]; e.animJab = anims["sentry_jab"]; e.bloodColor = new Color(0.85f, 0.75f, 0.45f); }));
            Reg("drone", Make<Drone>("Drone", "Enemies", "drone", new Vector2(0.6f, 0.55f), ArtGenerator.S("Sprites/Enemies/drone_0"), anims["drone_hover"], 14,
                (e, go, sr) => { e.goldDrop = 100; e.animHover = anims["drone_hover"]; e.animAim = anims["drone_aim"]; e.bloodColor = new Color(0.7f, 0.75f, 0.85f); }));
            Reg("beetle", Make<ScrapBeetle>("ScrapBeetle", "Enemies", "scrap beetle", new Vector2(0.7f, 0.4f), ArtGenerator.S("Sprites/Enemies/beetle_0"), anims["beetle_walk"], 14,
                (e, go, sr) => { e.speed = 2f; e.animWalk = anims["beetle_walk"]; e.animPrimed = anims["beetle_primed"]; e.bloodColor = new Color(0.7f, 0.65f, 0.55f); }));
            Reg("bolt", Make<BossShot>("Bolt", "Enemies", "bolt", new Vector2(0.3f, 0.3f), ArtGenerator.S("Sprites/Bosses/bolt"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.lifetime = 5f; e.burstColor = new Color(1f, 0.6f, 0.3f); }));
            Reg("gearshot", Make<BossShot>("GearShot", "Enemies", "gear", new Vector2(0.45f, 0.45f), ArtGenerator.S("Sprites/Bosses/gear"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.burstColor = new Color(0.9f, 0.75f, 0.4f); e.fall = 30f; e.lifetime = 3f; }));
            // the Grotto's second boss: the Kraken, its bubble, its arm and its ink
            Reg("krakenbubble", Make<KrakenBubble>("KrakenBubble", "Enemies", "a bubble", new Vector2(1.2f, 1.2f), ArtGenerator.S("Sprites/Bosses/krakenbubble"), null, 31,
                (e, go, sr) => { e.flipWithFacing = false; e.speed = 3f; e.turn = 4f; e.lifetime = 4f; sr.transform.localPosition = new Vector3(0f, 0.6f, 0f); }));
            Reg("krakententacle", Make<KrakenTentacle>("KrakenTentacle", "Enemies", "the Kraken's arm", new Vector2(5.5f, 0.8f), ArtGenerator.S("Sprites/Bosses/krakenarm"), null, 14,
                (e, go, sr) => { e.flipWithFacing = false; e.spriteLength = 5.5f; }));
            Reg("inkcloud", Make<InkCloud>("InkCloud", "Enemies", "ink", new Vector2(3f, 2.2f), ArtGenerator.S("Sprites/Bosses/inkcloud"), null, 27,
                (e, go, sr) => { e.flipWithFacing = false; sr.transform.localPosition = new Vector3(0f, 1.1f, 0f); }));
            Reg("kraken", Make<Kraken>("Kraken", "Enemies", "The Kraken", new Vector2(2.6f, 2.4f), ArtGenerator.S("Sprites/Bosses/kraken_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 34; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    var fr = new Sprite[8];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/kraken_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Burst; e.counterFxScale = 1.3f;
                    e.bloodColor = new Color(0.9f, 0.35f, 0.45f);
                }));
            // Briarwood Canopy: the vine, the bramble and the snapjaw (and the ones the bosses sow), its creatures, the
            // Monkey King with his big fruit, the Elderbark with its roots and pods
            Reg("vine", Make<Vine>("Vine", "Traps", "a vine", new Vector2(1f, 0.4f), ArtGenerator.S("Sprites/Traps/vinerope"), null, 4,
                (e, go, sr) => { e.flipWithFacing = false; e.stakeSprite = ArtGenerator.S("Sprites/Traps/vinestake"); }));
            Sprite[] BrambleFrames() => new[] { ArtGenerator.S("Sprites/Traps/bramble_0"), ArtGenerator.S("Sprites/Traps/bramble_1"), ArtGenerator.S("Sprites/Traps/bramble_2") };
            Sprite[] JawFrames() => new[] { ArtGenerator.S("Sprites/Traps/snapjaw_0"), ArtGenerator.S("Sprites/Traps/snapjaw_1"), ArtGenerator.S("Sprites/Traps/snapjaw_2") };
            Reg("bramble", Make<Bramble>("Bramble", "Traps", "a bramble", new Vector2(0.9f, 0.75f), ArtGenerator.S("Sprites/Traps/bramble_0"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = BrambleFrames(); }));
            Reg("sownbramble", Make<Bramble>("SownBramble", "Traps", "a bramble", new Vector2(0.9f, 0.75f), ArtGenerator.S("Sprites/Traps/bramble_2"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = BrambleFrames(); e.sownWarn = 0.6f; e.sownLife = 5f; }));
            Reg("snapjaw", Make<Snapjaw>("Snapjaw", "Traps", "a snapjaw", new Vector2(1f, 0.5f), ArtGenerator.S("Sprites/Traps/snapjaw_0"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = JawFrames(); }));
            Reg("monkey", Make<Monkey>("Monkey", "Enemies", "canopy monkey", new Vector2(0.6f, 0.8f), ArtGenerator.S("Sprites/Enemies/monkey_0"), anims["monkey_walk"], 14,
                (e, go, sr) => { e.goldDrop = 50; e.goldChance = 0.5f; e.heartDropChance = 0.03f; e.animWalk = anims["monkey_walk"]; e.animThrow = anims["monkey_throw"]; e.bloodColor = new Color(0.65f, 0.2f, 0.15f); }));
            Reg("nut", Make<BossShot>("Nut", "Enemies", "nut", new Vector2(0.35f, 0.35f), ArtGenerator.S("Sprites/Bosses/nut"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.fall = 30f; e.lifetime = 3f; e.burstColor = new Color(0.6f, 0.42f, 0.22f); }));
            Reg("shrike", Make<Shrike>("Shrike", "Enemies", "briar shrike", new Vector2(0.6f, 0.5f), ArtGenerator.S("Sprites/Enemies/shrike_0"), anims["shrike_fly"], 14,
                (e, go, sr) => { e.goldDrop = 50; e.goldChance = 0.3f; e.heartDropChance = 0.02f; e.animFly = anims["shrike_fly"]; e.animDart = anims["shrike_dart"]; e.bloodColor = new Color(0.75f, 0.2f, 0.2f); }));
            Reg("leaflurk", Make<Leaflurk>("Leaflurk", "Enemies", "leaflurk", new Vector2(1.1f, 0.55f), ArtGenerator.S("Sprites/Enemies/leaflurk_0"), anims["leaflurk_walk"], 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.animWalk = anims["leaflurk_walk"]; e.animLash = anims["leaflurk_lash"]; e.tongueSprite = ArtGenerator.S("Sprites/Enemies/leaflurk_tongue"); e.bloodColor = new Color(0.4f, 0.7f, 0.3f); }));
            Reg("bigfruit", Make<BossShot>("BigFruit", "Enemies", "a big fruit", new Vector2(0.6f, 0.6f), ArtGenerator.S("Sprites/Bosses/bigfruit"), null, 16,
                (e, go, sr) => { e.flipWithFacing = false; e.fall = 30f; e.lifetime = 3f; e.burstColor = new Color(0.95f, 0.75f, 0.3f); }));
            Reg("seedpod", Make<BossShot>("SeedPod", "Enemies", "a seed pod", new Vector2(0.5f, 0.6f), ArtGenerator.S("Sprites/Bosses/seedpod"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.fall = 30f; e.lifetime = 4f; e.leaveOnLand = "sownbramble"; e.burstColor = new Color(0.6f, 0.45f, 0.25f); }));
            Reg("rootspike", Make<RootSpike>("RootSpike", "Enemies", "a root", new Vector2(0.9f, 2.7f), ArtGenerator.S("Sprites/Bosses/rootspike_0"), null, 9,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Bosses/rootspike_0"), ArtGenerator.S("Sprites/Bosses/rootspike_1") }; }));
            Reg("rootlash", Make<RootLash>("RootLash", "Enemies", "a root", new Vector2(0.9f, 0.9f), ArtGenerator.S("Sprites/Bosses/rootlash_1"), null, 9,
                (e, go, sr) => { e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Bosses/rootlash_" + i); }));
            Reg("kingbough", Make<Prop>("KingBough", "Enemies", "a bough", new Vector2(8f, 0.4f), ArtGenerator.S("Sprites/Bosses/kingbough"), null, -8,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("monkeyking", Make<MonkeyKing>("MonkeyKing", "Enemies", "The Monkey King", new Vector2(2.2f, 2.1f), ArtGenerator.S("Sprites/Bosses/monkeyking_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 28; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    var fr = new Sprite[10];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/monkeyking_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Buck; e.counterFxScale = 1.7f;
                    e.bloodColor = new Color(0.65f, 0.15f, 0.15f);
                }));
            // the Elderbark: the tree is a picture on the back wall (behind the rock, its roots on the floor line); what
            // can be struck is the heartwood knot low on its trunk
            Reg("elderbark", Make<Elderbark>("Elderbark", "Enemies", "The Elderbark", new Vector2(1.8f, 2.6f), ArtGenerator.S("Sprites/Bosses/elderbark_0"), null, -9,
                (e, go, sr) =>
                {
                    e.maxHealth = 36; e.contactDamage = 0; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = false; e.flipWithFacing = false;
                    e.frames = new[] { ArtGenerator.S("Sprites/Bosses/elderbark_0"), ArtGenerator.S("Sprites/Bosses/elderbark_1"), ArtGenerator.S("Sprites/Bosses/elderbark_2") };
                    e.bloodColor = new Color(0.6f, 0.45f, 0.25f);
                }));
            // Cinderfall Caldera: the lava, its crust and the frost bridge, the vents, the pumice raft, the fire
            // salamander and its magma, the magma scorpion
            Reg(Caldera.ViewId, Make<LavaView>("Lava", "Traps", "lava", new Vector2(1f, 1f), ArtGenerator.S("Center/unit_square_foot"), null, 30,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    // four columns (the pattern runs over four cells) of four frames
                    e.topFrames = new Sprite[16]; e.bodyFrames = new Sprite[16];
                    for (int i = 0; i < 16; i++) { e.topFrames[i] = ArtGenerator.S("Sprites/Traps/lavatop_" + i); e.bodyFrames[i] = ArtGenerator.S("Sprites/Traps/lava_" + i); }
                }));
            Reg("lavacrust", Make<LavaCrust>("LavaCrust", "Traps", "a crust on the lava", new Vector2(1f, 1f), ArtGenerator.S("Sprites/Traps/lavacrust_0"), null, 32,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    e.crustFrames = new[] { ArtGenerator.S("Sprites/Traps/lavacrust_0"), ArtGenerator.S("Sprites/Traps/lavacrust_1"), ArtGenerator.S("Sprites/Traps/lavacrust_2") };
                    e.frostFrames = new[] { ArtGenerator.S("Sprites/Traps/frostbridge_0"), ArtGenerator.S("Sprites/Traps/frostbridge_1") };
                }));
            Reg("lavavent", Make<LavaVent>("LavaVent", "Traps", "a lava vent", new Vector2(0.8f, 0.3f), ArtGenerator.S("Sprites/Traps/lavavent_0"), null, 8,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    e.crackFrames = new[] { ArtGenerator.S("Sprites/Traps/lavavent_0"), ArtGenerator.S("Sprites/Traps/lavavent_1") };
                    e.bubbles = ArtGenerator.S("Sprites/Traps/lavabubbles");
                    e.columnFrames = new[] { ArtGenerator.S("Sprites/Traps/lavacolumn_0"), ArtGenerator.S("Sprites/Traps/lavacolumn_1") };
                }));
            Reg("raft", Make<RailCart>("Raft", "Traps", "a pumice raft", new Vector2(3f, 1f), ArtGenerator.S("Sprites/Traps/raft"), null, 29,   // (under the lava, top and body: it rides sunk to its middle)
                (e, go, sr) => { e.flipWithFacing = false; e.railSprite = null; e.bob = 0.06f; e.rollSfx = "lava_hiss"; e.stopSfx = "thud"; e.startSfx = "lava_hiss"; }));
            Reg("magmaglob", Make<BossShot>("MagmaGlob", "Enemies", "a lump of magma", new Vector2(0.4f, 0.4f), ArtGenerator.S("Sprites/Enemies/magmaglob"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.lifetime = 3f; e.burstColor = new Color(1f, 0.5f, 0.15f); }));
            Reg("salamander", Make<Salamander>("Salamander", "Enemies", "fire salamander", new Vector2(0.9f, 0.6f), ArtGenerator.S("Sprites/Enemies/salamander_0"), null, 33,
                (e, go, sr) =>
                {
                    e.maxHealth = 1; e.contactDamage = 0; e.goldDrop = 80; e.bloodColor = new Color(1f, 0.55f, 0.2f);
                    e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Enemies/salamander_" + i);
                }));
            Reg("scorpion", Make<MagmaScorpion>("MagmaScorpion", "Enemies", "magma scorpion", new Vector2(1.1f, 0.7f), ArtGenerator.S("Sprites/Enemies/scorpion_0"), null, 14,
                (e, go, sr) =>
                {
                    e.maxHealth = 2; e.goldDrop = 100; e.speed = 1.1f; e.biteRange = 1.7f; e.biteWindup = 0.5f; e.biteTime = 0.2f; e.biteLunge = 3f; e.biteRecover = 1f;
                    e.bloodColor = new Color(1f, 0.5f, 0.2f);
                    e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Enemies/scorpion_" + i);
                }));
            // The Mirrormere: the heron and its shadow, the mirror swallow, the hanging glass and its bolt, the moon
            // koi, the moon rabbit (each with its look under the lake where it has one), the moon lamp and its beam
            Sprite[] Fr(string n, int count) { var a = new Sprite[count]; for (int i = 0; i < count; i++) a[i] = ArtGenerator.S($"Sprites/Enemies/{n}_{i}"); return a; }
            Sprite[] TrFr(string n, int count) { var a = new Sprite[count]; for (int i = 0; i < count; i++) a[i] = ArtGenerator.S($"Sprites/Traps/{n}_{i}"); return a; }
            Reg("heron", Make<Heron>("Heron", "Enemies", "silver heron", new Vector2(0.7f, 1.4f), ArtGenerator.S("Sprites/Enemies/heron_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.contactDamage = 0; e.goldDrop = 80; e.stompable = true; e.bloodColor = new Color(0.85f, 0.9f, 1f); e.frames = Fr("heron", 2); }));
            Reg("shadowheron", Make<ShadowHeron>("ShadowHeron", "Enemies", "shadow heron", new Vector2(0.7f, 1.4f), ArtGenerator.S("Sprites/Enemies/shadowheron_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 80; e.bloodColor = new Color(0.45f, 0.35f, 0.85f); e.frames = Fr("shadowheron", 3); }));
            Reg("swallow", Make<MirrorSwallow>("MirrorSwallow", "Enemies", "mirror swallow", new Vector2(0.6f, 0.45f), ArtGenerator.S("Sprites/Enemies/swallow_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 60; e.bloodColor = new Color(0.4f, 0.45f, 0.7f); e.frames = Fr("swallow", 2); }));
            Reg("moonglass", Make<MoonGlass>("MoonGlass", "Enemies", "hanging glass", new Vector2(0.7f, 1.1f), ArtGenerator.S("Sprites/Enemies/moonglass_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 60; e.stompable = false; e.gravity = 0f; e.flipWithFacing = false; e.bloodColor = new Color(0.85f, 0.95f, 1f); e.frames = Fr("moonglass", 3); }));
            Reg("moonglassbolt", Make<BossShot>("MoonGlassBolt", "Enemies", "a bolt of moonlight", new Vector2(0.35f, 0.35f), ArtGenerator.S("Sprites/Enemies/moonglass_bolt"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.lifetime = 2.5f; e.burstColor = new Color(0.8f, 0.95f, 1f); }));
            Reg("koi", Make<MoonKoi>("MoonKoi", "Enemies", "moon koi", new Vector2(0.9f, 0.55f), ArtGenerator.S("Sprites/Enemies/koi_0"), null, 30003,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.stompable = false; e.bloodColor = new Color(0.95f, 0.85f, 0.6f); e.frames = Fr("koi", 3); e.framesBelow = Fr("koibelow", 3); e.flopFrames = Fr("koiflop", 2); e.flopFramesBelow = Fr("koibelowflop", 2); e.ripple = ArtGenerator.S("Sprites/Enemies/koi_ripple"); }));
            Reg("moonrabbit", Make<MoonRabbit>("MoonRabbit", "Enemies", "moon rabbit", new Vector2(0.75f, 0.85f), ArtGenerator.S("Sprites/Enemies/moonrabbit_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 80; e.bloodColor = new Color(0.95f, 0.9f, 1f); e.frames = Fr("moonrabbit", 4); e.framesBelow = Fr("moonrabbitbelow", 4); }));
            // The Stilled Hours: the moment moth, the sand wraith, the minute spider, the star orb and its light, the
            // still zone, the pendulum, the echo
            Reg("hoursmoth", Make<MomentMoth>("MomentMoth", "Enemies", "moment moth", new Vector2(0.6f, 0.5f), ArtGenerator.S("Sprites/Enemies/hoursmoth_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 60; e.gravity = 0f; e.stompable = true; e.flipWithFacing = false; e.bloodColor = new Color(1f, 0.85f, 0.5f); e.frames = Fr("hoursmoth", 4); }));
            Reg("sandwraith", Make<SandWraith>("SandWraith", "Enemies", "sand wraith", new Vector2(0.75f, 1.0f), ArtGenerator.S("Sprites/Enemies/sandwraith_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 80; e.bloodColor = new Color(0.95f, 0.78f, 0.45f); e.biteRange = 1.4f; e.biteWindup = 0.45f; e.frames = Fr("sandwraith", 4); }));
            Reg("minutespider", Make<MinuteSpider>("MinuteSpider", "Enemies", "minute spider", new Vector2(0.55f, 0.45f), ArtGenerator.S("Sprites/Enemies/minutespider_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 60; e.gravity = 0f; e.flipWithFacing = false; e.bloodColor = new Color(0.45f, 0.5f, 0.9f); e.frames = Fr("minutespider", 2); e.threadSprite = ArtGenerator.S("Sprites/Traps/pendulumchain"); }));
            Reg("starorb", Make<StarOrb>("StarOrb", "Enemies", "star orb", new Vector2(0.65f, 0.55f), ArtGenerator.S("Sprites/Enemies/starorb_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 80; e.gravity = 0f; e.stompable = true; e.flipWithFacing = false; e.bloodColor = new Color(0.55f, 0.65f, 1f); e.frames = Fr("starorb", 2); }));
            Reg("startrail", Make<StarTrail>("StarTrail", "Traps", "a star orb's light", new Vector2(0.6f, 0.25f), ArtGenerator.S("Sprites/Traps/startrail"), null, 12,
                (e, go, sr) => { e.flipWithFacing = false; sr.sharedMaterial = unlitMat; }));
            Reg(Hours.TickId, Make<TickBlock>("TickBlock", "Traps", "a tick block", new Vector2(1f, 1f), ArtGenerator.S("Sprites/Traps/tickblock_0"), null, 2,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Traps/tickblock_0"), ArtGenerator.S("Sprites/Traps/tickblock_1"), ArtGenerator.S("Sprites/Traps/tickblock_2"), ArtGenerator.S("Sprites/Traps/tickblock_3") }; }));
            Reg(Hours.PendulumId, Make<Pendulum>("Pendulum", "Traps", "a pendulum", new Vector2(0.2f, 0.2f), ArtGenerator.S("Sprites/Traps/pendulumblade"), null, 8,
                (e, go, sr) => { e.flipWithFacing = false; e.bladeSprite = ArtGenerator.S("Sprites/Traps/pendulumblade"); e.chainSprite = ArtGenerator.S("Sprites/Traps/pendulumchain"); }));
            Reg(Hours.EchoId, Make<Echo>("Echo", "Enemies", "an echo", new Vector2(0.6f, 0.85f), ArtGenerator.S("Sprites/Player/idle_0"), null, 19,
                (e, go, sr) => { e.flipWithFacing = false; }));
            // The Stilled Hours' bosses: the Hourless (its still blades, its wall of sand, its hourglasses; its clock is its own)
            // and Aeon (its stars, its wave of time, its rifts)
            Reg("hourless", Make<Hourless>("Hourless", "Enemies", "The Hourless", new Vector2(1.8f, 5f), ArtGenerator.S("Sprites/Bosses/hourless_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 30; e.contactDamage = 0; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true; e.flipWithFacing = true;
                    e.bombs = 1; e.bombsRaging = 3;
                    e.dialSprite = ArtGenerator.S("Sprites/Bosses/hourlessdial");
                    e.longHandSprite = ArtGenerator.S("Sprites/Bosses/hourlesshandlong");
                    e.shortHandSprite = ArtGenerator.S("Sprites/Bosses/hourlesshandshort");
                    e.shockId = "hourlesswave";
                    e.frames = new Sprite[5]; for (int i = 0; i < 5; i++) e.frames[i] = ArtGenerator.S("Sprites/Bosses/hourless_" + i);
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Burst; e.counterFxScale = 2.2f;
                    e.bloodColor = new Color(0.95f, 0.78f, 0.45f);
                }));
            // (its body as wide and as high as the wave's picture over its middle, the low tail behind left out)
            Reg("hourlesswave", Make<BossShot>("HourlessWave", "Enemies", "a wall of sand", new Vector2(2.4f, 2.6f), ArtGenerator.S("Sprites/Bosses/hourlesswave_0"), null, 32,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false; e.flipByVelocity = true; e.damage = 1; e.lifetime = 4f; e.unbreakable = true; e.floorTrail = true; e.burstColor = new Color(1f, 0.8f, 0.4f);
                    e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Bosses/hourlesswave_" + i);
                    e.framesPerSecond = 8f;
                }));
            Reg("timebomb", Make<TimeBomb>("TimeBomb", "Enemies", "a time bomb", new Vector2(0.8f, 0.8f), ArtGenerator.S("Sprites/Bosses/timebomb_0"), null, 30,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    e.frames = new Sprite[4]; for (int i = 0; i < 4; i++) e.frames[i] = ArtGenerator.S("Sprites/Bosses/timebomb_" + i);
                    e.warnSprite = ArtGenerator.S("Sprites/Bosses/timebombwarn");
                    e.ringSprite = ArtGenerator.S("Sprites/Bosses/timering");
                }));
            Reg("hourglassdrop", Make<HourglassDrop>("HourglassDrop", "Enemies", "an hourglass", new Vector2(0.7f, 1.1f), ArtGenerator.S("Sprites/Bosses/sandglass"), null, 30,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    e.trailSprite = ArtGenerator.S("Sprites/Bosses/sandglasstrail");
                    e.glintFrames = new[] { ArtGenerator.S("Sprites/Bosses/sandglassglint_0"), ArtGenerator.S("Sprites/Bosses/sandglassglint_1") };
                    e.burstFrames = new Sprite[3]; for (int i = 0; i < 3; i++) e.burstFrames[i] = ArtGenerator.S("Sprites/Bosses/sandglassburst_" + i);
                }));
            Reg("hourlessknife", Make<BossShot>("HourlessKnife", "Enemies", "a cold knife", new Vector2(0.4f, 0.3f), ArtGenerator.S("Sprites/Bosses/hourlessknife"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.damage = 1; e.lifetime = 2f; e.unbreakable = true; e.burstColor = new Color(0.7f, 0.85f, 1f); sr.sharedMaterial = unlitMat; }));
            Reg("aeon", Make<Aeon>("Aeon", "Enemies", "Aeon", new Vector2(5f, 5f), ArtGenerator.S("Sprites/Bosses/aeonring"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 38; e.contactDamage = 0; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true; e.flipWithFacing = false;
                    e.shockId = "aeonwave";
                    e.ringSprite = ArtGenerator.S("Sprites/Bosses/aeonring");
                    e.starSprite = ArtGenerator.S("Sprites/Bosses/aeonstar");
                    e.wellSprites = new Sprite[4];
                    for (int i = 0; i < 4; i++) e.wellSprites[i] = ArtGenerator.S("Sprites/Bosses/aeonwell_" + i);
                    e.eclipseSprites = new Sprite[4];
                    for (int i = 0; i < 4; i++) e.eclipseSprites[i] = ArtGenerator.S("Sprites/Bosses/aeoneclipse_" + i);
                    e.whiteWellSprites = new Sprite[4]; e.smallHoleSprites = new Sprite[4]; e.moteSprites = new Sprite[2];
                    for (int i = 0; i < 4; i++) { e.whiteWellSprites[i] = ArtGenerator.S("Sprites/Bosses/aeonwhitewell_" + i); e.smallHoleSprites[i] = ArtGenerator.S("Sprites/Bosses/aeonsmallhole_" + i); }
                    for (int i = 0; i < 2; i++) e.moteSprites[i] = ArtGenerator.S("Sprites/Bosses/aeonmote_" + i);
                    e.jetSprites = new Sprite[4]; e.jetFlare = new Sprite[2]; e.jetLight = new Sprite[3];
                    for (int i = 0; i < 4; i++) e.jetSprites[i] = ArtGenerator.S("Sprites/Bosses/aeonjet_" + i);
                    for (int i = 0; i < 2; i++) e.jetFlare[i] = ArtGenerator.S("Sprites/Bosses/aeonjetflare_" + i);
                    string[] lens = { "short", "mid", "long" };
                    for (int i = 0; i < 3; i++) e.jetLight[i] = ArtGenerator.S("Sprites/Bosses/aeonjetlight" + lens[i]);
                    e.glowMaterial = unlitMat;
                    e.orbSprites = new Sprite[9]; e.orbBurst = new Sprite[12];
                    string[] orbs = { "gold", "blue", "rose" };
                    for (int i = 0; i < 9; i++) e.orbSprites[i] = ArtGenerator.S("Sprites/Bosses/aeonorb" + orbs[i / 3] + "_" + i % 3);
                    for (int i = 0; i < 12; i++) e.orbBurst[i] = ArtGenerator.S("Sprites/Bosses/aeonorbburst" + orbs[i / 4] + "_" + i % 4);
                    e.animCounter = null; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Burst; e.counterFxScale = 2.4f;
                    e.bloodColor = new Color(0.45f, 0.5f, 0.9f);
                }));
            Reg("aeonmote", Make<BossShot>("AeonMote", "Enemies", "a mote of light", new Vector2(0.55f, 0.55f), ArtGenerator.S("Sprites/Bosses/aeonmote_0"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.damage = 1; e.lifetime = 5f; e.unbreakable = true; e.burstColor = new Color(1f, 0.96f, 0.85f); sr.sharedMaterial = unlitMat; }));
            Reg("aeonorb", Make<BossShot>("AeonOrb", "Enemies", "a great star", new Vector2(0.8f, 0.8f), ArtGenerator.S("Sprites/Bosses/aeonorbgold_0"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.damage = 1; e.lifetime = 6f; e.unbreakable = true; e.framesPerSecond = 6f; e.burstColor = new Color(1f, 0.9f, 0.95f); sr.sharedMaterial = unlitMat; }));
            Reg("aeonstar", Make<BossShot>("AeonStar", "Enemies", "a star", new Vector2(0.45f, 0.45f), ArtGenerator.S("Sprites/Bosses/aeonstar"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.damage = 1; e.lifetime = 5f; e.burstColor = new Color(0.8f, 0.92f, 1f); sr.sharedMaterial = unlitMat; }));
            Reg("aeonwave", Make<BossShot>("AeonWave", "Enemies", "a wave of time", new Vector2(0.8f, 1.2f), ArtGenerator.S("Sprites/Bosses/aeonwave"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.flipByVelocity = true; e.damage = 1; e.lifetime = 4f; e.unbreakable = true; e.burstColor = new Color(0.7f, 0.9f, 1f); sr.sharedMaterial = unlitMat; }));
            Reg("aeonrift", Make<AeonRift>("AeonRift", "Enemies", "a rift in time", new Vector2(0.7f, 8f), ArtGenerator.S("Sprites/Bosses/aeonrift"), null, 31,
                (e, go, sr) => { e.flipWithFacing = false; sr.sharedMaterial = unlitMat; }));
            Reg(Mirrormere.LampId, Make<MoonLamp>("MoonLamp", "Traps", "a moon lamp", new Vector2(0.6f, 1.5f), ArtGenerator.S("Sprites/Traps/moonlamp_0"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = TrFr("moonlamp", 3); }));
            Reg(Mirrormere.BeamId, Make<MoonBeam>("MoonBeam", "Traps", "a moon lamp's light", new Vector2(0.6f, 1.5f), ArtGenerator.S("Sprites/Traps/moonlampbelow_0"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = TrFr("moonlampbelow", 3); e.ringMaterial = unlitMat; e.warnSprite = ArtGenerator.S("Center/soundwarn"); e.waveSprite = ArtGenerator.S("Center/soundwave"); }));
            // Waxhive: the honey glaze, puddles and the full comb, its creatures, the Hive Queen with her honey and
            // stingers, the Waxmoth with its silk and its wing dust
            Reg("honeycoat", Make<HoneyCoat>("HoneyCoat", "Traps", "honey", new Vector2(1f, 1f), ArtGenerator.S("Sprites/Traps/honeycoat_0"), null, 3,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Traps/honeycoat_0"), ArtGenerator.S("Sprites/Traps/honeycoat_1"), ArtGenerator.S("Sprites/Traps/honeycoat_2") }; }));
            Reg("honeypuddle", Make<HoneyPuddle>("HoneyPuddle", "Traps", "a puddle of honey", new Vector2(0.95f, 0.3f), ArtGenerator.S("Sprites/Traps/honeypuddle"), null, 5,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("honeypuddle_sown", Make<HoneyPuddle>("SownHoneyPuddle", "Traps", "a puddle of honey", new Vector2(0.95f, 0.3f), ArtGenerator.S("Sprites/Traps/honeypuddle"), null, 5,
                (e, go, sr) => { e.flipWithFacing = false; e.life = 8f; }));
            Reg("dripcomb", Make<Dripcomb>("Dripcomb", "Traps", "a full comb", new Vector2(0.7f, 0.7f), ArtGenerator.S("Sprites/Traps/dripcomb_0"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Traps/dripcomb_0"), ArtGenerator.S("Sprites/Traps/dripcomb_1"), ArtGenerator.S("Sprites/Traps/dripcomb_2") }; }));
            Reg("honeyglob", Make<BossShot>("HoneyGlob", "Enemies", "honey", new Vector2(0.4f, 0.4f), ArtGenerator.S("Sprites/Bosses/honeyglob"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.fall = 30f; e.lifetime = 3f; e.honey = true; e.slowOnHit = 1f; e.leaveOnLand = "honeypuddle_sown"; e.burstColor = new Color(0.95f, 0.66f, 0.18f); }));
            Reg("stinger", Make<BossShot>("Stinger", "Enemies", "a stinger", new Vector2(0.4f, 0.25f), ArtGenerator.S("Sprites/Bosses/stinger"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.lifetime = 3f; e.burstColor = new Color(0.3f, 0.2f, 0.1f); }));
            Reg("silkshot", Make<BossShot>("SilkShot", "Enemies", "silk", new Vector2(0.4f, 0.4f), ArtGenerator.S("Sprites/Bosses/silkshot"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.lifetime = 3f; e.slowOnHit = 1.5f; e.silk = true; e.burstColor = new Color(0.95f, 0.93f, 0.85f); }));
            Reg("mothdust", Make<SporeCloud>("MothDust", "Enemies", "wing dust", new Vector2(2.2f, 1.8f), ArtGenerator.S("Center/mothdust"), null, 25,
                (e, go, sr) => { e.flipWithFacing = false; e.riseSpeed = -0.45f; e.lifetime = 4f; e.dizzyTime = 1.6f; e.color = new Color(0.92f, 0.88f, 0.76f); e.spriteScale = 1.2f; sr.transform.localPosition = new Vector3(0f, 0.9f, 0f); }));
            Reg("bee", Make<Shrike>("Bee", "Enemies", "worker bee", new Vector2(0.5f, 0.45f), ArtGenerator.S("Sprites/Enemies/bee_0"), anims["bee_fly"], 14,
                (e, go, sr) => { e.goldDrop = 50; e.goldChance = 0.3f; e.heartDropChance = 0.02f; e.animFly = anims["bee_fly"]; e.animDart = anims["bee_dart"]; e.callSfx = "bee_buzz"; e.dartSfx = "bee_dart"; e.bloodColor = new Color(0.95f, 0.75f, 0.3f); }));
            Reg("honeygrub", Make<HoneyGrub>("HoneyGrub", "Enemies", "honey grub", new Vector2(0.9f, 0.55f), ArtGenerator.S("Sprites/Enemies/honeygrub_0"), anims["honeygrub_crawl"], 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.heartDropChance = 0.03f; e.animCrawl = anims["honeygrub_crawl"]; e.animRoll = anims["honeygrub_roll"]; e.bloodColor = new Color(0.95f, 0.75f, 0.3f); }));
            Reg("soldierbee", Make<SoldierBee>("SoldierBee", "Enemies", "soldier bee", new Vector2(0.75f, 0.7f), ArtGenerator.S("Sprites/Enemies/soldierbee_0"), anims["soldierbee_fly"], 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.heartDropChance = 0.03f; e.animFly = anims["soldierbee_fly"]; e.animPlunge = anims["soldierbee_plunge"]; e.bloodColor = new Color(0.95f, 0.75f, 0.3f); }));
            // Cinderfall Caldera: the Cinder Tortoise with its lava bombs and their marks; Ashwing and its embers
            Reg("lavabomb", Make<BossShot>("LavaBomb", "Enemies", "a lava bomb", new Vector2(0.7f, 0.7f), ArtGenerator.S("Sprites/Bosses/lavabomb"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.fall = 30f; e.lifetime = 3f; e.damage = 2; e.burstColor = new Color(1f, 0.5f, 0.15f); }));
            Reg("lavamark", Make<FirePatch>("LavaMark", "Traps", "lava", new Vector2(0.9f, 0.75f), null, null, 8,
                (e, g, s) =>
                {
                    e.flipWithFacing = false; e.damage = 1; e.lifetime = 1.1f;
                    e.warnSprite = ArtGenerator.S("Sprites/Bosses/lavamark");
                    s.sprite = ArtGenerator.S("Sprites/Traps/flame_0");
                    var fa = s.gameObject.AddComponent<SpriteAnimator>();
                    fa.initial = anims["flame"];
                }));
            Reg("cindertortoise", Make<CinderTortoise>("CinderTortoise", "Enemies", "The Cinder Tortoise", new Vector2(5.4f, 3.6f), ArtGenerator.S("Sprites/Bosses/cindertortoise_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 16; e.contactDamage = 0; e.shockId = "magmawave"; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    e.frames = new Sprite[8]; for (int i = 0; i < 8; i++) e.frames[i] = ArtGenerator.S("Sprites/Bosses/cindertortoise_" + i);
                    e.animCounter = null; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Buck; e.counterFxScale = 2.4f;
                    e.bloodColor = new Color(1f, 0.55f, 0.2f);
                }));
            Reg("magmawave", Make<MagmaWave>("MagmaWave", "Enemies", "shockwave", new Vector2(0.6f, 1.2f), ArtGenerator.S("Sprites/Bosses/magmawave_0"), anims["magmawave_run"], 32,
                (e, go, sr) => { e.flipWithFacing = false; e.flipByVelocity = true; e.damage = 2; e.lifetime = 3f; e.burstColor = new Color(1f, 0.5f, 0.15f); sr.sharedMaterial = unlitMat; }));
            Reg("ashember", Make<BossShot>("AshEmber", "Enemies", "an ember", new Vector2(0.3f, 0.3f), ArtGenerator.S("Sprites/Bosses/ashember"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.lifetime = 2.5f; e.burstColor = new Color(1f, 0.6f, 0.2f); sr.sharedMaterial = unlitMat; }));
            // reborn Ashwing: the stars of its starfall, and the shade of blue fire that splits off it (its own diving picture, half seen)
            Reg("starbolt", Make<BossShot>("Starbolt", "Enemies", "a falling star", new Vector2(0.6f, 0.8f), ArtGenerator.S("Sprites/Bosses/starbolt"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.damage = 2; e.lifetime = 2f; e.burstColor = new Color(0.55f, 0.8f, 1f); sr.sharedMaterial = unlitMat; }));
            Reg("ashshade", Make<AshShade>("AshShade", "Enemies", "a shade of blue fire", new Vector2(1.6f, 1.2f), ArtGenerator.S("Sprites/Bosses/ashwingreborn_2"), null, 14,
                (e, go, sr) => { e.flipWithFacing = false; e.damage = 2; e.lifetime = 4f; e.unbreakable = true; e.burstColor = new Color(0.55f, 0.8f, 1f); sr.color = new Color(0.7f, 0.85f, 1f, 0.55f); sr.sharedMaterial = unlitMat; }));
            Reg("ashwing", Make<Ashwing>("Ashwing", "Enemies", "Ashwing", new Vector2(2.4f, 1.6f), ArtGenerator.S("Sprites/Bosses/ashwing_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 18; e.contactDamage = 2; e.shockId = "magmawave"; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;      // (18 a life, two lives)
                    e.frames = new Sprite[6]; for (int i = 0; i < 6; i++) e.frames[i] = ArtGenerator.S("Sprites/Bosses/ashwing_" + i);
                    e.rebornFrames = new Sprite[6]; for (int i = 0; i < 6; i++) e.rebornFrames[i] = ArtGenerator.S("Sprites/Bosses/ashwingreborn_" + i);
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Flap; e.counterFxScale = 2.2f;
                    e.bloodColor = new Color(1f, 0.6f, 0.2f);
                }));
            // the Mirrormere's bosses: Mirth and Mourn (the laughing white spirit above the lake, the sorrowful dark one
            // under it, phase 2 the two as one) and the pieces of their moves; the Reflection, a dark copy of the
            // player, and its sling stone
            Sprite[] Spirit(string n) { var f = new Sprite[3]; for (int i = 0; i < 3; i++) f[i] = ArtGenerator.S($"Sprites/Bosses/{n}_{i}"); return f; }
            Reg("moonspirit", Make<MoonSpirit>("MoonSpirit", "Enemies", "Mirth and Mourn", new Vector2(2.6f, 4.2f), ArtGenerator.S("Sprites/Bosses/moonspirit_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 20; e.phaseOneHealth = 20; e.whiteShare = 10; e.mergedHealth = 24;
                    e.contactDamage = 0; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = false; e.gravity = 0f;
                    e.flipWithFacing = false;
                    e.frames = Spirit("moonspirit"); e.mergedFrames = Spirit("eclipsespirit");
                    e.pillarSprite = ArtGenerator.S("Sprites/Bosses/lightpillar");
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Flap; e.counterFxScale = 2f;
                    e.bloodColor = new Color(0.95f, 0.95f, 1f);
                }));
            Reg("nightspirit", Make<NightSpirit>("NightSpirit", "Enemies", "Mirth and Mourn", new Vector2(2.6f, 4.2f), ArtGenerator.S("Sprites/Bosses/nightspirit_0"), null, 15,
                (e, go, sr) => { e.frames = Spirit("nightspirit"); e.contactDamage = 0; e.gravity = 0f; e.flipWithFacing = false; e.goldDrop = 0; e.heartDropChance = 0f; e.bloodColor = new Color(0.6f, 0.45f, 0.95f); }));
            Reg("lightorb", Make<BossShot>("LightOrb", "Enemies", "an orb of light", new Vector2(0.55f, 0.55f), ArtGenerator.S("Sprites/Bosses/lightorb"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.burstColor = new Color(1f, 0.9f, 0.55f); sr.sharedMaterial = unlitMat; }));
            Reg("darkorb", Make<SpiritShot>("DarkOrb", "Enemies", "an orb of darkness", new Vector2(0.55f, 0.55f), ArtGenerator.S("Sprites/Bosses/darkorb"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.burstColor = new Color(0.45f, 0.95f, 0.9f); }));
            Reg("nightblade", Make<SpiritShot>("NightBlade", "Enemies", "a blade of night", new Vector2(0.6f, 0.6f), ArtGenerator.S("Sprites/Bosses/nightblade"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.unbreakable = true; e.burstColor = new Color(0.45f, 0.95f, 0.9f); sr.sharedMaterial = unlitMat; }));
            var handRise = Anim("shadowhand_rise", F("Sprites/Bosses/shadowhand_0", "Sprites/Bosses/shadowhand_1", "Sprites/Bosses/shadowhand_2"), 16f, false);
            Reg("shadowhand", Make<BossShot>("ShadowHand", "Enemies", "a hand of shadow", new Vector2(0.8f, 0.9f), ArtGenerator.S("Sprites/Bosses/shadowhand_2"), handRise, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.unbreakable = true; e.burstColor = new Color(0.45f, 0.3f, 0.8f); }));
            Reg("moonhorn", Make<MoonHorn>("MoonHorn", "Enemies", "a horn of the moon", new Vector2(0.8f, 0.8f), ArtGenerator.S("Sprites/Bosses/moonhorn"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.unbreakable = true; e.burstColor = new Color(1f, 0.9f, 0.55f); }));
            Reg("nighthorn", Make<MoonHorn>("NightHorn", "Enemies", "a horn of the moon", new Vector2(0.8f, 0.8f), ArtGenerator.S("Sprites/Bosses/nighthorn"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.unbreakable = true; e.burstColor = new Color(0.45f, 0.95f, 0.9f); }));
            Reg("reflection", Make<Reflection>("Reflection", "Enemies", "Nnarb", new Vector2(0.6f, 0.85f), ArtGenerator.S("Sprites/Bosses/reflection_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 40; e.contactDamage = 0; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    e.frames = new Sprite[5]; for (int i = 0; i < 5; i++) e.frames[i] = ArtGenerator.S("Sprites/Bosses/reflection_" + i);
                    e.runFrames = new Sprite[4]; for (int i = 0; i < 4; i++) e.runFrames[i] = ArtGenerator.S("Sprites/Bosses/reflection_run_" + i);
                    e.animCounter = null; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Buck; e.counterFxScale = 1.4f;
                    e.beamMaterial = unlitMat; e.hammerSprite = ArtGenerator.S("Sprites/Items/hammer_long");
                    e.bladeSprite = ArtGenerator.S("Sprites/Bosses/reflection_blade"); e.slingSprite = ArtGenerator.S("Sprites/Bosses/reflection_sling");
                    e.heldBombSprite = ArtGenerator.S("Sprites/Items/bomb_0");
                    e.bloodColor = new Color(0.45f, 0.35f, 0.7f);
                }));
            Reg("reflectionstone", Make<BossShot>("ReflectionStone", "Enemies", "a sling stone", new Vector2(0.3f, 0.3f), ArtGenerator.S("Sprites/Items/pebble"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.lifetime = 2.5f; e.burstColor = new Color(0.6f, 0.5f, 0.9f); sr.color = new Color(0.55f, 0.45f, 0.85f); }));
            Reg("hivequeen", Make<HiveQueen>("HiveQueen", "Enemies", "The Hive Queen", new Vector2(2.6f, 2.3f), ArtGenerator.S("Sprites/Bosses/hivequeen_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 28; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    e.honeyId = "honeyglob"; e.hoverHeight = 4.6f;
                    var fr = new Sprite[5];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/hivequeen_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Flap; e.counterFxScale = 1.9f;
                    e.bloodColor = new Color(0.95f, 0.75f, 0.3f);
                }));
            Reg("waxmoth", Make<Waxmoth>("Waxmoth", "Enemies", "The Waxmoth", new Vector2(3.2f, 1.5f), ArtGenerator.S("Sprites/Bosses/waxmoth_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 18; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;      // (18 a life: the grub, then the moth)
                    var fr = new Sprite[9];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/waxmoth_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Buck; e.counterFxScale = 2f;
                    e.bloodColor = new Color(0.9f, 0.86f, 0.7f);
                }));
            // the Geode's second boss: the Cantor and the amethyst it throws (the crystals it grows are the geode's own)
            Reg("cantorgem", Make<BossShot>("CantorGem", "Enemies", "amethyst", new Vector2(0.45f, 0.45f), ArtGenerator.S("Sprites/Bosses/cantorgem"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.fall = 30f; e.leaveOnLand = "crystal"; e.lifetime = 3f; e.burstColor = new Color(0.82f, 0.55f, 1f); }));
            Reg("cantor", Make<Cantor>("Cantor", "Enemies", "The Cantor", new Vector2(2.6f, 3.3f), ArtGenerator.S("Sprites/Bosses/cantor_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 36; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    var fr = new Sprite[9];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/cantor_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Burst; e.counterFxScale = 1.4f;
                    e.bloodColor = new Color(0.6f, 0.95f, 1f);
                }));
            // Sandsunk's second boss: the Tomb King, his sarcophagi and his thrown khopesh
            Reg("sarcophagus", Make<Sarcophagus>("Sarcophagus", "Traps", "sarcophagus", new Vector2(1.3f, 2.3f), ArtGenerator.S("Sprites/Props/sarcophagus_0"), null, -3,
                (e, go, sr) => { e.flipWithFacing = false; e.frames = new[] { ArtGenerator.S("Sprites/Props/sarcophagus_0"), ArtGenerator.S("Sprites/Props/sarcophagus_1"), ArtGenerator.S("Sprites/Props/sarcophagus_2") }; }));
            Reg("khopesh", Make<Khopesh>("Khopesh", "Enemies", "khopesh", new Vector2(0.6f, 0.4f), ArtGenerator.S("Sprites/Bosses/khopesh"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("tombking", Make<TombKing>("TombKing", "Enemies", "The Tomb King", new Vector2(1.5f, 2.6f), ArtGenerator.S("Sprites/Bosses/tombking_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 34; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    var fr = new Sprite[7];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/tombking_" + i);
                    e.frames = fr;
                    e.sweepBack = new Sprite[3]; e.sweepFront = new Sprite[3];
                    for (int i = 0; i < 3; i++) { e.sweepBack[i] = ArtGenerator.S("Sprites/Bosses/tombking_sweep_back_" + i); e.sweepFront[i] = ArtGenerator.S("Sprites/Bosses/tombking_sweep_front_" + i); }
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Lunge; e.counterFxScale = 1.2f;
                    e.bloodColor = new Color(0.85f, 0.75f, 0.55f);
                }));
            // Gearworks' second boss: the Foreman (its presses and gears are above and below)
            Reg("foreman", Make<Foreman>("Foreman", "Enemies", "The Foreman", new Vector2(2.2f, 2.8f), ArtGenerator.S("Sprites/Bosses/foreman_0"), null, 15,
                (e, go, sr) =>
                {
                    e.maxHealth = 36; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.stompable = true;
                    var fr = new Sprite[7];
                    for (int i = 0; i < fr.Length; i++) fr[i] = ArtGenerator.S("Sprites/Bosses/foreman_" + i);
                    e.frames = fr;
                    e.animCounter = null; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Lunge; e.counterFxScale = 1.3f;
                    e.bloodColor = new Color(0.75f, 0.72f, 0.68f);
                }));
            foreach (var (cid, cname, cdir) in new[] { ("conveyor", "Conveyor", 0), ("conveyor_r", "ConveyorRight", 1) })
                Reg(cid, Make<Conveyor>(cname, "Traps", "conveyor belt", new Vector2(1f, 0.25f), ArtGenerator.S("Sprites/Props/conveyor_0"), null, 2,
                    (e, go, sr) => { e.flipWithFacing = false; e.forceDir = cdir; e.frames = new[] { ArtGenerator.S("Sprites/Props/conveyor_0"), ArtGenerator.S("Sprites/Props/conveyor_1"), ArtGenerator.S("Sprites/Props/conveyor_2") }; }));
            Reg("sawblade", Make<SawBlade>("SawBlade", "Traps", "saw blade", new Vector2(0.7f, 0.7f), ArtGenerator.S("Sprites/Traps/saw"), null, 7,
                (e, go, sr) =>
                {
                    e.flipWithFacing = false;
                    sr.transform.localPosition = new Vector3(0f, 0.35f, 0f);        // the disc turns about its centre
                    var rg = new GameObject("Rail");
                    rg.transform.SetParent(go.transform, false);
                    var rsr = rg.AddComponent<SpriteRenderer>();
                    rsr.sprite = ArtGenerator.S("Sprites/Traps/sawrail"); rsr.sharedMaterial = spriteMat; rsr.sortingOrder = 1;
                    rsr.drawMode = SpriteDrawMode.Tiled; rsr.size = new Vector2(1f, 3f / 16f);
                    e.rail = rsr;
                }));
            Reg("press", Make<Press>("Press", "Traps", "stamping press", new Vector2(0.9f, 0.95f), ArtGenerator.S("Sprites/Traps/crusher"), null, 6,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("webpatch", Make<WebPatch>("WebPatch", "Traps", "web", new Vector2(2.4f, 0.45f), ArtGenerator.S("Sprites/Props/web"), null, 9,
                (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("cocoon", Make<Cocoon>("Cocoon", "Traps", "cocoon", new Vector2(0.8f, 1.2f), ArtGenerator.S("Sprites/Props/cocoon"), null, 8, (e, go, sr) => { e.flipWithFacing = false; }));
            Reg("eggsac", Make<EggSac>("EggSac", "Enemies", "egg sac", new Vector2(0.6f, 0.65f), ArtGenerator.S("Sprites/Enemies/eggsac_0"), anims["eggsac_pulse"], 13,
                (e, go, sr) => { e.goldDrop = 0; e.heartDropChance = 0f; e.animPulse = anims["eggsac_pulse"]; e.flipWithFacing = false; e.bloodColor = new Color(0.85f, 0.9f, 0.75f); }));
            // the Gearworks boss: only its head is a thing in the world; its body is drawn and judged by the head
            Reg("gearwyrm", Make<GearWyrm>("GearWyrm", "Enemies", "Cogwyrm", new Vector2(1.1f, 1.0f), BS2("gearwyrm_0"), anims["gearwyrm_idle"], 15,
                (e, go, sr) => { e.maxHealth = 36; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.flipWithFacing = false; e.segmentSprite = BS2("gearwyrm_seg"); e.tailSprite = BS2("gearwyrm_tail"); e.animIdle = anims["gearwyrm_idle"]; e.animOpen = anims["gearwyrm_open"]; e.animCounter = anims["gearwyrm_open"]; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Burst; e.counterFxScale = 1.5f; e.bloodColor = new Color(0.95f, 0.75f, 0.35f); }));
            // Sporegloom: its creatures, the spore cloud and the plants
            Reg("puffshroom", Make<Puffshroom>("Puffshroom", "Enemies", "puffshroom", new Vector2(0.7f, 0.75f), ArtGenerator.S("Sprites/Enemies/puffshroom_0"), anims["puffshroom_walk"], 14,
                (e, go, sr) => { e.animWalk = anims["puffshroom_walk"]; e.animSwell = anims["puffshroom_swell"]; e.animDeflated = anims["puffshroom_deflated"]; e.bloodColor = new Color(0.7f, 1f, 0.5f); }));
            Reg("moth", Make<GloomMoth>("GloomMoth", "Enemies", "gloom moth", new Vector2(0.55f, 0.5f), ArtGenerator.S("Sprites/Enemies/moth_2"), anims["moth_hang"], 14,
                (e, go, sr) => { e.animHang = anims["moth_hang"]; e.animFly = anims["moth_fly"]; e.goldDrop = 50; e.bloodColor = new Color(0.8f, 0.75f, 1f); }));
            Reg("jellycap", Make<JellyCap>("JellyCap", "Enemies", "jellycap", new Vector2(0.8f, 0.6f), ArtGenerator.S("Sprites/Enemies/jellycap_0"), null, 14,
                (e, go, sr) => { e.flipWithFacing = false; e.maxHealth = 1; e.goldDrop = 60; e.frames = Frames("jellycap_", 4); e.lashSprite = ArtGenerator.S("Center/jellylash"); e.lashMaterial = unlitMat; e.bloodColor = new Color(0.45f, 1f, 0.85f); }));
            Reg("sporeant", Make<SporeAnt>("SporeAnt", "Enemies", "spore ant", new Vector2(0.75f, 0.5f), ArtGenerator.S("Sprites/Enemies/sporeant_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 50; e.frames = Frames("sporeant_", 4); e.bloodColor = new Color(0.55f, 0.3f, 0.25f); }));
            Reg("lurecap", Make<Lurecap>("Lurecap", "Enemies", "lurecap", new Vector2(0.7f, 0.6f), ArtGenerator.S("Sprites/Enemies/lurecap_0"), anims["lurecap_dormant"], 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.animDormant = anims["lurecap_dormant"]; e.animIdle = anims["lurecap_idle"]; e.animJump = anims["lurecap_jump"]; e.jumpX = 3.8f; e.jumpY = 10f; e.bloodColor = new Color(0.4f, 1f, 0.85f); }));
            Reg("sporecloud", Make<SporeCloud>("SporeCloud", "Enemies", "spore cloud", new Vector2(3.4f, 2.6f), ArtGenerator.S("Center/sporecloud"), null, 25,
                (e, go, sr) => { e.flipWithFacing = false; sr.transform.localPosition = new Vector3(0f, 1.3f, 0f); }));
            Reg("bouncecap", Make<BounceCap>("BounceCap", "Traps", "bounce cap", new Vector2(1.3f, 0.6f), ArtGenerator.S("Sprites/Props/bouncecap_0"), null, 4,
                (e, go, sr) => { e.flipWithFacing = false; e.restSprite = ArtGenerator.S("Sprites/Props/bouncecap_0"); e.squashSprite = ArtGenerator.S("Sprites/Props/bouncecap_1"); }));
            Reg("glowcoral", Make<Scenery>("Glowcoral", "Level", "glowing coral", new Vector2(0.8f, 0.7f), ArtGenerator.S("Sprites/Props/glowcoral_0"), null, 1,
                (e, go, sr) => { e.flipWithFacing = false; e.variants = new[] { ArtGenerator.S("Sprites/Props/glowcoral_0"), ArtGenerator.S("Sprites/Props/glowcoral_1"), ArtGenerator.S("Sprites/Props/glowcoral_2") }; }));
            Reg("glowshroom", Make<Scenery>("Glowshroom", "Level", "glowing mushroom", new Vector2(0.8f, 0.6f), ArtGenerator.S("Sprites/Props/glowshroom_0"), null, 1,
                (e, go, sr) => { e.flipWithFacing = false; e.variants = new[] { ArtGenerator.S("Sprites/Props/glowshroom_0"), ArtGenerator.S("Sprites/Props/glowshroom_1"), ArtGenerator.S("Sprites/Props/glowshroom_2") }; }));
            // bosses (one per area + the final guardian), their projectile, and the treasure chest
            Sprite BS(string n) => ArtGenerator.S("Sprites/Bosses/" + n);
            Reg("broodmother", Make<Broodmother>("Broodmother", "Enemies", "Broodmother", new Vector2(2.1f, 1.4f), BS("broodmother_0"), anims["broodmother_idle"], 15,
                (e, go, sr) => { e.maxHealth = 24; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.animIdle = anims["broodmother_idle"]; e.animWalk = anims["broodmother_walk"]; e.animJump = anims["broodmother_jump"]; e.animFall = anims["broodmother_fall"]; e.animCounter = anims["broodmother_jump"]; e.counterFx = anims["cfx_bite"]; e.counterMotion = Boss.CounterMotion.Lunge; e.counterFxScale = 1.2f; e.bloodColor = new Color(0.5f, 0.3f, 0.6f); }));
            Reg("forgebrute", Make<ForgeBrute>("ForgeBrute", "Enemies", "Forge Brute", new Vector2(2.0f, 1.8f), BS("forgebrute_0"), anims["forgebrute_walk"], 15,
                (e, go, sr) => { e.maxHealth = 28; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.animWalk = anims["forgebrute_walk"]; e.animCharge = anims["forgebrute_charge"]; e.animCounter = anims["forgebrute_charge"]; e.counterFx = anims["cfx_buck"]; e.counterMotion = Boss.CounterMotion.Buck; e.animDazed = anims["forgebrute_dazed"]; e.bloodColor = new Color(0.9f, 0.4f, 0.2f); }));
            Reg("yetiking", Make<YetiKing>("YetiKing", "Enemies", "Yeti King", new Vector2(1.9f, 2.3f), BS("yetiking_0"), anims["yetiking_idle"], 15,
                (e, go, sr) => { e.maxHealth = 36; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.animIdle = anims["yetiking_idle"]; e.animThrow = anims["yetiking_throw"]; e.animCrouch = anims["yetiking_crouch"]; e.animSlide = anims["yetiking_slide"]; e.animCounter = anims["yetiking_throw"]; e.counterFx = anims["cfx_frost"]; e.counterMotion = Boss.CounterMotion.Burst; e.counterFxScale = 2.2f; e.counterFxOnBody = true; e.bloodColor = new Color(0.85f, 0.92f, 1f); }));
            Reg("stormhawk", Make<StormHawk>("StormHawk", "Enemies", "Storm Hawk", new Vector2(1.7f, 1.0f), BS("stormhawk_0"), anims["stormhawk_fly"], 15,
                (e, go, sr) => { e.maxHealth = 22; e.contactDamage = 2; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.diveSpeed = 18.5f; e.sweepSpeed = 15f; e.animFly = anims["stormhawk_fly"]; e.animDive = anims["stormhawk_dive"]; e.animCounter = anims["stormhawk_fly"]; e.counterFx = anims["cfx_gust"]; e.counterMotion = Boss.CounterMotion.Flap; e.counterFxScale = 1.5f; e.bloodColor = new Color(0.5f, 0.6f, 0.9f); }));
            Reg("sporeheart", Make<SporeHeart>("SporeHeart", "Enemies", "Rot Heart", new Vector2(2.0f, 1.9f), BS("sporeheart_0"), anims["sporeheart_beat"], 15,
                (e, go, sr) => { e.maxHealth = 24; e.contactDamage = 0; e.stompable = false; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartvessel"; e.flipWithFacing = false; e.animBeat = anims["sporeheart_beat"]; e.animSwell = anims["sporeheart_swell"]; e.bloodColor = new Color(0.62f, 1f, 0.5f); }));
            // things the reworked bosses use: fire on the floor, the snow boulder, the tendril
            Reg("firepatch", Make<FirePatch>("FirePatch", "Traps", "fire", new Vector2(0.8f, 0.75f), null, null, 8,
                (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    s.sprite = ArtGenerator.S("Sprites/Traps/flame_0");
                    var fa = s.gameObject.AddComponent<SpriteAnimator>();
                    fa.initial = anims["flame"];
                }));
            Reg("snowboulder", Make<RollingBall>("SnowBoulder", "Enemies", "snow boulder", new Vector2(0.6f, 0.6f), BS("snowboulder"), null, 16,
                (e, g, s) => { e.flipWithFacing = false; }));
            Reg("tendril", Make<BossShot>("Tendril", "Enemies", "tendril", new Vector2(1.6f, 0.45f), BS("tendril"), null, 32,
                (e, g, s) => { e.flipWithFacing = false; e.flipByVelocity = true; e.unbreakable = true; e.lifetime = 6f; e.burstColor = new Color(0.62f, 1f, 0.5f); }));
            // the last boss: the Eclipse King, and the embers off the stone in his chest (which he drops when he falls)
            // (the stakes of light its core plants when it calls the column: one blow breaks one)
            Reg("sunstake", Make<SunStake>("SunStake", "Enemies", "stake of light", new Vector2(0.7f, 1.7f), BS("sunstake_0"), anims["sunstake"], 16,
                (e, go, sr) => { e.flipWithFacing = false; e.maxHealth = 1; }));
            Reg("sunember", Make<BossShot>("SunEmber", "Enemies", "ember", new Vector2(0.4f, 0.5f), BS("sunember"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.burstColor = new Color(1f, 0.82f, 0.35f); }));
            // (the wave off his landings: as tall as he is - no jump clears it, and the blade does nothing to it: dash through)
            Reg("sunwave", Make<BossShot>("SunWave", "Enemies", "wave of light", new Vector2(0.8f, 4f), BS("sunwave_0"), anims["sunwave"], 32,
                (e, go, sr) => { e.flipWithFacing = false; e.flipByVelocity = true; e.unbreakable = true; e.damage = 2; e.lifetime = 4f; e.burstColor = new Color(1f, 0.82f, 0.35f); }));
            Reg("eclipseking", Make<EclipseKing>("EclipseKing", "Enemies", "Eclipse King", new Vector2(2.8f, 3.4f), BS("eclipseshell_0_0"), anims["eclipseshell_idle"], 15,
                (e, go, sr) =>
                {
                    // (maxHealth is the shell's; the core has its own: coreHealth)
                    e.maxHealth = 35; e.coreHealth = 40; e.coreSize = new Vector2(2.6f, 3.6f); e.handSize = new Vector2(1.5f, 1.3f); e.contactDamage = 2; e.stompable = false; e.goldDrop = 0; e.heartDropChance = 0f; e.rewardId = "heartstone";
                    e.animIdle = anims["eclipseshell_idle"]; e.animWalk = anims["eclipseshell_walk"]; e.animWindup = anims["eclipseshell_windup"]; e.animLunge = anims["eclipseshell_charge"];
                    e.animIdleCracked = anims["eclipseshell_idle_cracked"]; e.animWalkCracked = anims["eclipseshell_walk_cracked"]; e.animWindupCracked = anims["eclipseshell_windup_cracked"]; e.animLungeCracked = anims["eclipseshell_charge_cracked"];
                    e.animOpen = anims["eclipseshell_open"]; e.animCharge = anims["eclipseshell_fire"]; e.animIgnite = anims["eclipseshell_ignite"];
                    e.animCore = anims["eclipsecore"]; e.animCoreCast = anims["eclipsecore_cast"]; e.animCoreOpen = anims["eclipsecore_open"];
                    e.handOpen = BS("sunhand_open"); e.handFist = BS("sunhand_fist");
                    e.slashFx = anims["sunslash"]; e.beamSprite = BS("sunbeam"); e.slamFx = anims["sunburst"]; e.blastFx = anims["sunblast"];
                    e.bloodColor = new Color(1f, 0.8f, 0.35f);
                }));
            Reg("venomshot", Make<BossShot>("VenomShot", "Enemies", "venom", new Vector2(0.4f, 0.4f), BS("venom_0"), anims["venom_fly"], 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.burstColor = new Color(0.55f, 0.95f, 0.4f); }));
            Reg("feathershot", Make<BossShot>("FeatherShot", "Enemies", "feather", new Vector2(0.35f, 0.35f), BS("feather"), null, 32,
                (e, go, sr) => { e.flipWithFacing = false; e.faceVelocity = true; e.burstColor = new Color(0.8f, 0.9f, 1f); }));
            Reg("shockwave", Make<BossShot>("Shockwave", "Enemies", "shockwave", new Vector2(1.1f, 0.95f), BS("shock_0"), anims["shock_run"], 32,
                (e, go, sr) => { e.flipWithFacing = false; e.flipByVelocity = true; e.floorTrail = true; e.damage = 2; e.lifetime = 3f; e.burstColor = new Color(0.9f, 0.9f, 0.95f); }));
            // traps for climbs
            Reg("rockdropper", Make<RockDropper>("RockDropper", "Traps", "rock dropper", new Vector2(0.9f, 0.75f), ArtGenerator.S("Sprites/Traps/dropper"), null, 3,
                (e, g, s) => { e.flipWithFacing = false; }));
            Reg("crumble", Make<CrumblePlatform>("CrumblePlatform", "Traps", "rotten platform", new Vector2(1f, 0.3f), ArtGenerator.S("Sprites/Traps/crumble"), null, 2,
                (e, g, s) => { e.flipWithFacing = false; }));
            // the camp's chest (three pieces of equipment): a fine one - the plain wooden chest is the mountain's loot chest
            Reg("chest", Make<Chest>("Chest", "Level", "chest", new Vector2(1.0f, 0.8f), ArtGenerator.S("Sprites/Props/chestfine_0"), null, 4,
                (e, g, s) => { e.flipWithFacing = false; e.openSprite = ArtGenerator.S("Sprites/Props/chestfine_1"); }));
            Reg("lootchest", Make<Chest>("LootChest", "Level", "chest", new Vector2(1.0f, 0.8f), ArtGenerator.S("Sprites/Props/chest_0"), null, 4,
                (e, g, s) => { e.flipWithFacing = false; e.openSprite = ArtGenerator.S("Sprites/Props/chest_1"); e.loot = true; }));
            // the chest at the end of the tutorial: the Field Guide
            Reg("codexchest", Make<Chest>("CodexChest", "Level", "chest", new Vector2(1.0f, 0.8f), ArtGenerator.S("Sprites/Props/chestfine_0"), null, 4,
                (e, g, s) => { e.flipWithFacing = false; e.openSprite = ArtGenerator.S("Sprites/Props/chestfine_1"); e.gearId = Codex.Key; e.bookIcon = ArtGenerator.S("UI/icon_book"); }));
            // the chest by the gate of an area that asks for a piece of gear (it glows and is pointed at)
            Reg("gearchest", Make<Chest>("GearChest", "Level", "chest", new Vector2(1.0f, 0.8f), ArtGenerator.S("Sprites/Props/chestfine_0"), null, 4,
                (e, g, s) => { e.flipWithFacing = false; e.openSprite = ArtGenerator.S("Sprites/Props/chestfine_1"); e.hammerHeadIcon = ArtGenerator.S("Sprites/Items/hammer_head"); }));
            // the story's things on the mountain (Story): the pillar with the old signs, the stranger, the bound spirit
            Reg(Story.PillarId, Make<RunePillar>("RunePillar", "Level", "stone pillar", new Vector2(0.9f, 1.9f), ArtGenerator.S("Sprites/Props/runepillar"), null, 3,
                (e, g, s) => { e.flipWithFacing = false; e.rubbingIcon = ArtGenerator.S("Sprites/Items/rubbing"); }));
            // the doll shrine (DollShrine): two niches for the two little dolls, a heart for good
            Reg("dollshrine", Make<DollShrine>("DollShrine", "Level", "doll shrine", new Vector2(2.2f, 2.2f), ArtGenerator.S("Sprites/Props/doll_shrine"), null, 3,
                (e, g, s) => { e.flipWithFacing = false; s.transform.localScale = new Vector3(1.7f, 1.7f, 1f); e.filled = ArtGenerator.S("Sprites/Props/doll_shrine_filled"); e.heartIcon = ArtGenerator.S("UI/icon_heart_lasting"); }));
            // the singing crystals of the Geode (SongCrystal): eight in a row in a room of their own
            Reg("songcrystal", Make<SongCrystal>("SongCrystal", "Level", "singing crystal", new Vector2(0.7f, 1.2f), ArtGenerator.S("Sprites/Props/song_crystal"), null, 3,
                (e, g, s) => { e.flipWithFacing = false; s.sharedMaterial = unlitMat; e.lastingHeart = ArtGenerator.S("Sprites/Items/heart_lasting"); }));      // (they shine with their own light)
            // the Midnight Guest: in the village street from half past eleven at night to half past twelve (Demon)
            Reg("demon", Make<Demon>("Demon", "Level", "the midnight guest", new Vector2(0.9f, 1.6f), ArtGenerator.S("Sprites/NPC/demon"), null, 4,
                (e, g, s) => { e.flipWithFacing = false; e.mailIcon = ArtGenerator.S("Sprites/Village/mail"); }));
            Reg(Story.StrangerId, Make<Stranger>("Stranger", "Level", "stranger", new Vector2(0.8f, 1.3f), ArtGenerator.S("Sprites/NPC/stranger"), null, 4,
                (e, g, s) => { e.flipWithFacing = false; e.handleIcon = ArtGenerator.S("Sprites/Items/hammer_haft"); }));
            Reg(Story.GhostId, Make<Ghost>("Ghost", "Level", "bound spirit", new Vector2(0.8f, 1.0f), ArtGenerator.S("Sprites/NPC/ghost"), null, 14,
                (e, g, s) =>
                {
                    e.flipWithFacing = false; e.coreIcon = ArtGenerator.S("Sprites/Items/hammer_core");
                    s.sharedMaterial = unlitMat;        // (it shows in the dark: it is its own light)
                    var cg = new GameObject("Chain");
                    cg.transform.SetParent(g.transform, false);
                    cg.transform.localPosition = new Vector3(0f, -0.35f, 0f);
                    var cr = cg.AddComponent<SpriteRenderer>();
                    cr.sprite = ArtGenerator.S("Sprites/Props/ghostchain"); cr.sharedMaterial = spriteMat; cr.sortingOrder = 13;
                    e.chain = cr;
                }));
            Reg("goat", Make<MountainGoat>("MountainGoat", "Enemies", "mountain goat", new Vector2(0.9f, 0.85f), ArtGenerator.S("Sprites/Enemies/goat_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 100; e.knockbackScale = 2.4f; e.frames = Frames("goat_", 4); e.bloodColor = new Color(0.7f, 0.2f, 0.2f); }));
            Reg("walllizard", Make<WallLizard>("WallLizard", "Enemies", "wall lizard", new Vector2(0.8f, 0.4f), ArtGenerator.S("Sprites/Enemies/walllizard_0"), null, 14,
                (e, go, sr) => { e.flipWithFacing = false; e.maxHealth = 1; e.goldDrop = 50; e.frames = Frames("walllizard_", 4); e.bloodColor = new Color(0.4f, 0.6f, 0.2f); }));
            Reg("marmot", Make<Marmot>("Marmot", "Enemies", "marmot", new Vector2(0.6f, 0.8f), ArtGenerator.S("Sprites/Enemies/marmot_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 1; e.goldDrop = 50; e.frames = Frames("marmot_", 4); e.bloodColor = new Color(0.6f, 0.2f, 0.15f); }));
            Reg("mossturtle", Make<MossTurtle>("MossTurtle", "Enemies", "moss turtle", new Vector2(0.85f, 0.6f), ArtGenerator.S("Sprites/Enemies/mossturtle_0"), null, 14,
                (e, go, sr) => { e.maxHealth = 2; e.goldDrop = 50; e.frames = Frames("mossturtle_", 4); e.speed = 0.5f; e.biteRange = 1.0f; e.biteWindup = 0.45f; e.biteLunge = 3.5f; e.bloodColor = new Color(0.35f, 0.5f, 0.25f); }));
            Reg("turtleshell", Make<TurtleShell>("TurtleShell", "Items", "a moss turtle in its shell", new Vector2(0.75f, 0.45f), ArtGenerator.S("Sprites/Enemies/turtleshell_0"), null, 12,
                (e, go, sr) => { e.shutSprite = ArtGenerator.S("Sprites/Enemies/turtleshell_0"); e.peekSprite = ArtGenerator.S("Sprites/Enemies/turtleshell_1"); e.groundFriction = 3f; e.bounce = 0.2f; e.throwDamage = 1; e.leavesCrust = true; }));
            Reg("hawk", Make<Hawk>("Hawk", "Enemies", "hawk", new Vector2(0.6f, 0.5f), ArtGenerator.S("Sprites/Enemies/hawk_0"), anims["hawk_fly"], 14,
                (e, go, sr) => { e.contactDamage = 2; e.goldDrop = 100; e.animFly = anims["hawk_fly"]; e.animDive = anims["hawk_dive"]; e.bloodColor = new Color(0.6f, 0.2f, 0.15f); }));
            Reg("tree", Make<Scenery>("Tree", "Level", "tree", new Vector2(1f, 2.5f), ArtGenerator.S("Sprites/Props/tree_0"), null, -6,
                (e, go, sr) => { e.flipWithFacing = false; e.variants = new[] { ArtGenerator.S("Sprites/Props/tree_0"), ArtGenerator.S("Sprites/Props/tree_1") }; }));
            Reg("wraith", Make<Wraith>("Wraith", "Enemies", "the Reaper", new Vector2(0.8f, 1.4f), ArtGenerator.S("Sprites/Enemies/wraith_0"), anims["wraith_float"], 30,
                (e, go, sr) => { e.contactDamage = 99; e.stompable = false; e.goldDrop = 0; e.heartDropChance = 0f; e.animFloat = anims["wraith_float"]; }));
            Reg("shopkeeper", Make<Shopkeeper>("Shopkeeper", "Enemies", "shopkeeper", new Vector2(0.6f, 0.85f), ArtGenerator.S("Sprites/Shopkeeper/idle_0"), anims["keeper_idle"], 14,
                (e, go, sr) => { e.maxHealth = 6; e.contactDamage = 3; e.animIdle = anims["keeper_idle"]; e.animAngry = anims["keeper_angry"]; e.goldDrop = 300; e.stompable = true; }));

            // items
            Reg("rock", Make<Item>("Rock", "Items", "rock", new Vector2(0.45f, 0.35f), ArtGenerator.S(I("rock")), null, 12, (e, g, s) => { e.flipWithFacing = false; e.leavesCrust = true; }));
            Reg("pot", Make<Breakable>("Pot", "Items", "pot", new Vector2(0.55f, 0.6f), ArtGenerator.S(I("pot")), null, 12,
                (e, g, s) => { e.breakSpeed = 7.5f; e.flipWithFacing = false; e.leavesCrust = true; e.debrisColor = new Color(0.72f, 0.42f, 0.26f); }));
            Reg("crate", Make<Breakable>("Crate", "Items", "crate", new Vector2(0.7f, 0.65f), ArtGenerator.S(I("crate")), null, 12,
                (e, g, s) =>
                {
                    e.breakSpeed = 10f; e.flipWithFacing = false; e.leavesCrust = true; e.breakSfx = "crate_break"; e.debrisColor = new Color(0.6f, 0.42f, 0.24f);
                    e.contents = new[] { new WeightedId("bombbag", 3f), new WeightedId("ropepile", 3f), new WeightedId("gold_big", 2f), new WeightedId("gem", 1f), new WeightedId("heart", 2f), new WeightedId("pebbles", 2.5f) };
                }));
            Reg("arrow", Make<Arrow>("Arrow", "Items", "arrow", new Vector2(0.6f, 0.2f), ArtGenerator.S(I("arrow")), null, 12, (e, g, s) => { e.damageSpeed = 5f; e.bounce = 0.2f; }));
            Reg("bomb", Make<Bomb>("Bomb", "Items", "bomb", new Vector2(0.45f, 0.45f), ArtGenerator.S(I("bomb_0")), anims["bomb_idle"], 12,
                (e, g, s) => { e.animLit = anims["bomb_lit"]; e.bounce = 0.45f; e.damageSpeed = 8f; e.flipWithFacing = false; }));
            Reg("idol", Make<Treasure>("Idol", "Items", "golden idol", new Vector2(0.5f, 0.7f), ArtGenerator.S(I("idol")), null, 12,
                (e, g, s) => { e.heavy = true; e.value = 400; e.flipWithFacing = false; }));
            Reg("heartstone", Make<Treasure>("Heartstone", "Items", "Sunstone", new Vector2(0.55f, 0.7f), ArtGenerator.S(I("heartstone")), null, 12,
                (e, g, s) => { e.heavy = true; e.isHeartstone = true; e.glow = new Color(1f, 0.82f, 0.4f); e.flipWithFacing = false; }));

            // pickups
            // Pickups: 'itemId' is the id of the thing itself, the same wherever it turns up. A thing that is also
            // sold carries the shop offer's id (ShopConfig): a bomb bag is "bombs", a rope pile "ropes". A heart on the
            // ground is not the Heart Tonic of the shelf (offer "heart"), so it has an id of its own.
            Reg("gold_small", Make<Pickup>("GoldNugget", "Items", "gold nugget", new Vector2(0.3f, 0.25f), ArtGenerator.S(I("gold_small")), null, 11, (e, g, s) => { e.itemId = "gold_small"; e.value = 10; e.flipWithFacing = false; }));
            Reg("gold_big", Make<Pickup>("GoldChunk", "Items", "gold chunk", new Vector2(0.5f, 0.35f), ArtGenerator.S(I("gold_big")), null, 11, (e, g, s) => { e.itemId = "gold_big"; e.value = 30; e.flipWithFacing = false; }));
            Reg("gem", Make<Pickup>("Gem", "Items", "emerald", new Vector2(0.4f, 0.4f), ArtGenerator.S(I("gem")), null, 11, (e, g, s) => { e.itemId = "gem"; e.value = 100; e.sfx = "gem"; e.textColor = new Color(0.5f, 1f, 0.7f); e.flipWithFacing = false; }));
            Reg("spark", Make<Pickup>("Spark", "Items", "spark", new Vector2(0.3f, 0.3f), ArtGenerator.S("Sprites/Items/spark"), null, 11, (e, g, s) =>
            { e.itemId = "spark";
                e.resource = "spark"; e.value = 1; e.sfx = "coin"; e.textColor = new Color(1f, 0.92f, 0.55f); e.flipWithFacing = false;
                s.sharedMaterial = unlitMat;
                var gl = g.AddComponent<GlowLight>();
                gl.color = new Color(1f, 0.9f, 0.5f); gl.radius = 1.6f; gl.intensity = 0.5f; gl.flicker = 0.4f;
            }));
            Reg("ember", Make<Pickup>("Ember", "Items", "ember", new Vector2(0.4f, 0.4f), ArtGenerator.S("Sprites/Items/ember"), null, 11, (e, g, s) =>
            { e.itemId = "ember";
                e.resource = "ember"; e.value = 1; e.sfx = "ember_get"; e.textColor = new Color(1f, 0.62f, 0.3f); e.flipWithFacing = false;
                s.sharedMaterial = unlitMat;                                    // it burns: seen in the dark
                var gl = g.AddComponent<GlowLight>();
                gl.color = new Color(1f, 0.6f, 0.3f); gl.radius = 2.4f; gl.intensity = 0.7f; gl.flicker = 0.3f;
            }));
            Reg("bombbag", Make<Pickup>("BombBag", "Items", "bomb bag", new Vector2(0.6f, 0.55f), ArtGenerator.S(I("bombbag")), null, 11, (e, g, s) => { e.itemId = "bombs"; e.resource = Res.Bombs; e.label = "Bombs"; e.value = 3; e.sfx = "pickup"; e.textColor = Color.white; e.flipWithFacing = false; }));
            Reg("ropepile", Make<Pickup>("RopePile", "Items", "rope pile", new Vector2(0.6f, 0.45f), ArtGenerator.S(I("ropepile")), null, 11, (e, g, s) => { e.itemId = "ropes"; e.resource = Res.Ropes; e.label = "Ropes"; e.value = 3; e.sfx = "pickup"; e.textColor = Color.white; e.flipWithFacing = false; }));
            Reg("pebbles", Make<Pickup>("Pebbles", "Items", "pebbles", new Vector2(0.5f, 0.3f), ArtGenerator.S(I("pebbles")), null, 11,
                (e, g, s) => { e.itemId = "pebbles"; e.resource = Res.Pebbles; e.label = "Pebbles"; e.value = 3; e.sfx = "pickup"; e.textColor = new Color(0.86f, 0.84f, 0.8f); e.flipWithFacing = false; }));
            Reg(FlareGear.Id, Make<Flare>("Flare", "Items", "flare", new Vector2(0.35f, 0.25f), ArtGenerator.S(I("flare")), null, 12,
                (e, g, s) => { e.flipWithFacing = false; e.bounce = 0.3f; e.throwDamage = 0; e.impactSfx = "thud"; s.sharedMaterial = unlitMat; }));
            Reg(FrostFlaskGear.Id, Make<FrostFlask>("FrostFlask", "Items", "a frost flask", new Vector2(0.35f, 0.4f), ArtGenerator.S("Sprites/Items/frostflask"), null, 12,
                (e, g, s) => { e.flipWithFacing = false; e.bounce = 0f; e.throwDamage = 0; e.canPickUp = false; }));
            Reg("pebbleshot", Make<PebbleShot>("PebbleShot", "Items", "pebble", new Vector2(0.2f, 0.2f), ArtGenerator.S(I("pebble")), null, 12,
                (e, g, s) => { e.flipWithFacing = false; e.throwDamage = 1; e.damageSpeed = 4f; e.bounce = 0f; e.canPickUp = false; }));
            Reg("heart", Make<Pickup>("Heart", "Items", "heart", new Vector2(0.5f, 0.45f), ArtGenerator.S(I("heart")), null, 11,
                (e, g, s) => { e.itemId = "heart_pickup"; e.resource = Res.Health; e.label = "HP"; e.value = 1; e.sfx = "heal"; e.textColor = new Color(1f, 0.45f, 0.5f); e.flipWithFacing = false; }));
            Reg("heartvessel", Make<Pickup>("HeartVessel", "Items", "heart vessel", new Vector2(0.6f, 0.55f), ArtGenerator.S(I("heartvessel")), null, 11,
                (e, g, s) => { e.itemId = "heartvessel"; e.resource = Res.MaxHealth; e.label = "Max health"; e.value = 1; e.sfx = "heart_vessel"; e.textColor = new Color(1f, 0.85f, 0.35f); e.flipWithFacing = false; }));
            Reg("rope", Make<RopeProjectile>("Rope", "Items", "rope", new Vector2(0.4f, 0.4f), ArtGenerator.S("Center/rope_hook"), null, 5,
                (e, g, s) =>
                {
                    e.segmentSprite = ArtGenerator.S("Center/rope_seg"); e.topSprite = ArtGenerator.S("Center/rope_top"); e.bottomSprite = ArtGenerator.S("Center/rope_end");
                    e.lipSprite = ArtGenerator.S("Center/rope_lip"); e.pitonSprite = ArtGenerator.S("Center/rope_piton"); e.lipSwingSprites = new[] { ArtGenerator.S("Center/rope_lip_swing_0"), ArtGenerator.S("Center/rope_lip_swing_1") };
                    e.material = spriteMat; e.flipWithFacing = false;
                }));

            // traps
            Reg("arrowtrap", Make<ArrowTrap>("ArrowTrap", "Traps", "arrow trap", new Vector2(1f, 1f), ArtGenerator.S("Sprites/Traps/arrowtrap_armed"), null, 2,
                (e, g, s) => { e.armedSprite = ArtGenerator.S("Sprites/Traps/arrowtrap_armed"); e.emptySprite = ArtGenerator.S("Sprites/Traps/arrowtrap_empty"); }));
            Reg("stalactite", Make<Stalactite>("Stalactite", "Traps", "stalactite", new Vector2(0.5f, 0.9f), ArtGenerator.S("Sprites/Traps/stalactite"), null, 6, (e, g, s) => { e.flipWithFacing = false; }));
            Reg("crusher", Make<Crusher>("Crusher", "Traps", "crusher", new Vector2(0.9f, 0.95f), ArtGenerator.S("Sprites/Traps/crusher"), null, 6,
                (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    var ch = new GameObject("Chain");
                    ch.transform.SetParent(g.transform, false);
                    var csr = ch.AddComponent<SpriteRenderer>();
                    csr.sprite = ArtGenerator.S("Sprites/Traps/chain"); csr.sharedMaterial = spriteMat; csr.sortingOrder = 5;
                    csr.drawMode = SpriteDrawMode.Tiled; csr.size = new Vector2(1f, 0.1f);
                    e.chain = csr;
                }));
            Reg("flamevent", Make<FlameVent>("FlameVent", "Traps", "flame vent", new Vector2(1f, 0.2f), null, null, 8,
                (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    s.sprite = ArtGenerator.S("Sprites/Traps/flame_0");
                    var anim = s.gameObject.AddComponent<SpriteAnimator>();
                    anim.initial = anims["flame"];
                    e.flame = s; e.flameAnim = anim; e.flameLoop = anims["flame"];
                }));

            // level objects
            Reg("door_entrance", Make<Door>("DoorEntrance", "Level", "entrance", new Vector2(0.8f, 1.2f), ArtGenerator.S("Sprites/Props/door_entrance"), null, 3,
                (e, g, s) => { e.isExit = false; e.flipWithFacing = false; e.openSprite = ArtGenerator.S("Sprites/Props/door_entrance"); e.housingSprite = ArtGenerator.S("Sprites/Props/door_housing"); }));
            Reg("door_exit", Make<Door>("DoorExit", "Level", "exit", new Vector2(0.8f, 1.2f), ArtGenerator.S("Sprites/Props/door_exit"), null, 3,
                (e, g, s) => { e.isExit = true; e.flipWithFacing = false; e.openSprite = ArtGenerator.S("Sprites/Props/door_exit"); e.lockedSprite = ArtGenerator.S("Sprites/Props/door_locked"); e.housingSprite = ArtGenerator.S("Sprites/Props/door_housing"); }));
            {
                // the people of Brindlemoor: caged on the mountain, at home in the village
                var looks = new Sprite[Villagers.All.Length];
                for (int i = 0; i < looks.Length; i++) looks[i] = ArtGenerator.S("Sprites/NPC/villager_" + i);
                Reg("captive", Make<Captive>("Captive", "Level", "caged villager", new Vector2(1.1f, 1.3f), looks[0], null, 4, (e, g, s) =>
                {
                    e.flipWithFacing = false; e.looks = looks;
                    var cg = new GameObject("Cage");
                    cg.transform.SetParent(g.transform, false);
                    var csr = cg.AddComponent<SpriteRenderer>();
                    csr.sprite = ArtGenerator.S("Sprites/NPC/cage"); csr.sharedMaterial = spriteMat; csr.sortingOrder = 5;
                    e.cage = csr;
                }));
                // the keeper inside their shop, and the elder inside the hall
                Reg("villagerhome", Make<VillagerHome>("VillagerHome", "Level", "keeper", new Vector2(1f, 1.3f), looks[0], null, 3, (e, g, s) => { e.flipWithFacing = false; e.looks = looks; }));
                Reg("townsfolk", Make<Townsfolk>("Townsfolk", "Level", "villager", new Vector2(0.6f, 0.9f), ArtGenerator.S("Sprites/NPC/folk_0_0"), null, 5, (e, g, s) =>
                {
                    GroundShadow(g, Vector2.zero, 0.8f, 2);
                    var idle = new List<Sprite>(); var walk = new List<Sprite>(); var kidIdle = new List<Sprite>(); var kidRun = new List<Sprite>();
                    for (int i = 0; i < 4; i++) { idle.Add(ArtGenerator.S($"Sprites/NPC/folk_{i}_0")); for (int f = 1; f <= 4; f++) walk.Add(ArtGenerator.S($"Sprites/NPC/folk_{i}_{f}")); }
                    for (int i = 0; i < 3; i++) { kidIdle.Add(ArtGenerator.S($"Sprites/NPC/kid_{i}_0")); kidRun.Add(ArtGenerator.S($"Sprites/NPC/kid_{i}_1")); kidRun.Add(ArtGenerator.S($"Sprites/NPC/kid_{i}_2")); }
                    e.idle = idle.ToArray(); e.walk = walk.ToArray(); e.kidIdle = kidIdle.ToArray(); e.kidRun = kidRun.ToArray();
                }));
                Reg("elder", Make<Elder>("Elder", "Level", "elder", new Vector2(1f, 1.3f), ArtGenerator.S("Sprites/NPC/villager_6"), null, 3, (e, g, s) => { e.flipWithFacing = false; }));
                // the street: every house front, with a lantern by the door and light spilling from the windows
                var dark = new Sprite[8]; var lit = new Sprite[8]; var rooms = new Sprite[8];
                var roomsByHour = new Sprite[24];           // dawn, day, dusk (the eight rooms of each, in that order)
                for (int i = 0; i < 24; i++) roomsByHour[i] = ArtGenerator.S($"Sprites/Village/room_{i % 8}_{new[] { "dawn", "day", "dusk" }[i / 8]}");
                for (int i = 0; i < 8; i++)
                {
                    dark[i] = ArtGenerator.S($"Sprites/Village/front_{i}_0"); lit[i] = ArtGenerator.S($"Sprites/Village/front_{i}_1");
                    rooms[i] = ArtGenerator.S($"Sprites/Village/room_{i}");
                }
                GlowLight Lamp(GameObject parent, string name, Vector2 at, float radius, float intensity, float flicker)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(parent.transform, false);
                    go.transform.localPosition = at;
                    var gl = go.AddComponent<GlowLight>();
                    gl.color = new Color(1f, 0.78f, 0.45f); gl.radius = radius; gl.intensity = intensity; gl.flicker = flicker; gl.offset = Vector2.zero;
                    return gl;
                }
                Reg("building", Make<VillageBuilding>("VillageBuilding", "Level", "house", new Vector2(1.2f, 1.7f), dark[0], null, 1, (e, g, s) =>
                {
                    e.flipWithFacing = false; e.darkFronts = dark; e.litFronts = lit;
                    e.lights = new[]
                    {
                        Lamp(g, "Lantern", new Vector2(-0.85f, 1.9f), 3.4f, 0.5f, 0.2f),
                        Lamp(g, "Windows", new Vector2(0f, 3.8f), 5.5f, 0.22f, 0.05f),
                    };
                    // smoke from the chimney while the fire is lit (the building puts it over its own chimney)
                    var smokeGo = new GameObject("Smoke");
                    smokeGo.transform.SetParent(g.transform, false);
                    var smoke = smokeGo.AddComponent<ChimneySmoke>();
                    smoke.frames = ArtGenerator.Frames("Center/smoke", 4);
                    smoke.material = unlitMat;
                    e.smoke = smoke;
                }));
                // lamp posts stand where two houses meet; a string of lights runs from each to the next
                foreach (bool withString in new[] { true, false })
                    Reg(withString ? "streetlamp" : "streetlamp_end", Make<Prop>(withString ? "StreetLamp" : "StreetLampEnd", "Level", "street lamp", new Vector2(0.4f, 1f), ArtGenerator.S("Sprites/Village/lamp_post"), null, 2, (e, g, s) =>
                    {
                        e.flipWithFacing = false;
                        // The lamps stand at the near edge of the walk: their feet a few pixels lower than the houses',
                        // drawn in front of whoever passes, a shadow under them. That is what tells the eye they are
                        // in front of the houses and not stuck on their walls.
                        const float near = -5f / 16f;
                        s.transform.localPosition = new Vector3(-0.5f, near, 0f);       // the post stands on the line between two cells
                        s.sortingOrder = 24;
                        GroundShadow(g, new Vector2(-0.5f, near), 1.1f, 23);
                        Lamp(g, "Light", new Vector2(-0.5f, 4.2f + near), 3.8f, 0.42f, 0.12f);
                        if (!withString) return;
                        var wire = new GameObject("StringLights");
                        wire.transform.SetParent(g.transform, false);
                        wire.transform.localPosition = new Vector3(-0.5f, 4.55f + near, 0f);
                        var wsr = wire.AddComponent<SpriteRenderer>();
                        wsr.sprite = ArtGenerator.S("Sprites/Village/string_lights"); wsr.sharedMaterial = unlitMat; wsr.sortingOrder = 24;
                    }));
                foreach (var (pid, pname, sprite) in new[] { ("bench", "Bench", "bench"), ("firtree", "FirTree", "fir_tree"), ("snowman", "Snowman", "snowman"), ("woodpile", "WoodPile", "wood_pile"), ("cratestack", "CrateStack", "crates"),
                    ("firsmall", "FirSmall", "fir_small"), ("baretree", "BareTree", "bare_tree"), ("snowbush", "SnowBush", "bush") })
                    Reg(pid, Make<Prop>(pname, "Level", pid, new Vector2(1f, 1f), ArtGenerator.S("Sprites/Village/" + sprite), null, 3, (e, g, s) =>
                    {
                        e.flipWithFacing = false;
                        GroundShadow(g, Vector2.zero, s.sprite != null ? s.sprite.rect.width / 16f * 0.9f : 1f, 2);       // it stands on the snow: a shadow under it
                        if (pid == "firtree") Lamp(g, "Candles", new Vector2(0f, 1.8f), 3.2f, 0.4f, 0.25f);
                    }));
                Reg("curio", Make<Curio>("Curio", "Level", "something to read", new Vector2(1.1f, 1.5f), null, null, 6, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    s.sharedMaterial = unlitMat;          // painted in the light of the room, like the room itself
                    var looks = new[] { "note", "pinned", "book", "letter", "chest", "chest_open" };
                    e.looks = looks.Select(n => ArtGenerator.S("Sprites/Village/read_" + n)).ToArray();
                    e.outlines = looks.Select(n => ArtGenerator.S("Sprites/Village/read_" + n + "_hl")).ToArray();
                    e.glow = InReachGlow(g, unlitMat);
                }));
                // things in the houses that answer when touched (VillageInterior puts them out; RoomToy)
                Reg("roomtoy", Make<RoomToy>("RoomToy", "Level", "plaything", new Vector2(1f, 1.4f), null, null, 6, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    s.sharedMaterial = unlitMat;          // painted in the light of the room, like the room itself
                    e.cat = new[] { "sleep", "stretch", "sit", "walk_0", "walk_1" }.Select(n => ArtGenerator.S("Sprites/Village/toy_cat_" + n)).ToArray();
                    e.wheel = ArtGenerator.S("Sprites/Village/toy_wheel");
                    e.hammockRolled = ArtGenerator.S("Sprites/Village/toy_hammock_rolled");
                    e.hammockHung = ArtGenerator.S("Sprites/Village/toy_hammock");
                    e.catOutline = new[] { "sleep", "stretch", "sit", "walk_0", "walk_1" }.Select(n => ArtGenerator.S("Sprites/Village/toy_cat_" + n + "_hl")).ToArray();
                    e.wheelOutline = ArtGenerator.S("Sprites/Village/toy_wheel_hl");
                    e.hammockOutline = ArtGenerator.S("Sprites/Village/toy_hammock_rolled_hl");
                    // outlines of things painted into the room picture, by RoomToy.Kind
                    var kinds = Enum.GetNames(typeof(RoomToy.Kind));
                    var baked = new Dictionary<string, string> { { "Cauldron", "cauldron" }, { "Lamps", "lamp" }, { "Bellows", "bellows" }, { "Anvil", "anvil" }, { "Telescope", "telescope" },
                        { "Birdcage", "cage" }, { "LampRow", "lamprow" }, { "GreatLamp", "greatlamp" }, { "Cup", "cup" }, { "Candles", "candles" }, { "Bed", "bed" } };
                    e.kindOutline = kinds.Select(k => baked.TryGetValue(k, out var id) ? ArtGenerator.S("Sprites/Village/toy_hl_" + id) : null).ToArray();
                    // the other pictures, by name; the outlined ones have an outline
                    var names = new List<string>(); var ringed = new HashSet<string>();
                    for (int i = 0; i < 8; i++) { names.Add("globe_" + i); ringed.Add("globe_" + i); }
                    for (int i = 0; i < 3; i++) { names.Add("owl_" + i); ringed.Add("owl_" + i); names.Add("banner_" + i); ringed.Add("banner_" + i); }
                    names.AddRange(new[] { "clock", "coil" }); ringed.Add("clock"); ringed.Add("coil");
                    names.AddRange(new[] { "hand_min", "hand_hour", "bird_0", "bird_1", "lamp_off", "flame_0", "flame_1", "white", "scope_view", "scope_light", "scope_climber" });
                    e.artNames = names.ToArray();
                    e.art = names.Select(n => ArtGenerator.S("Sprites/Village/toy_" + n)).ToArray();
                    e.artOutline = names.Select(n => ringed.Contains(n) ? ArtGenerator.S("Sprites/Village/toy_" + n + "_hl") : null).ToArray();
                    e.glow = InReachGlow(g, unlitMat);
                    var xg = new GameObject("Extra");
                    xg.transform.SetParent(g.transform, false);
                    var xs = xg.AddComponent<SpriteRenderer>();
                    xs.sharedMaterial = unlitMat; xs.sortingOrder = 30; xs.enabled = false;     // the hammock is in front of whoever lies in it
                    e.extra = xs;
                }));
                // a fir of the street that can be shaken (the same picture and candles as the others), and the Blue
                // Ocarina that falls out of it
                Reg("shaketree", Make<ShakeTree>("ShakeTree", "Level", "fir", new Vector2(1.6f, 3f), ArtGenerator.S("Sprites/Village/fir_tree"), null, 3, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    GroundShadow(g, Vector2.zero, s.sprite != null ? s.sprite.rect.width / 16f * 0.9f : 1f, 2);
                    Lamp(g, "Candles", new Vector2(0f, 1.8f), 3.2f, 0.4f, 0.25f);
                    e.outline = ArtGenerator.S("Sprites/Village/fir_tree_hl");
                    e.glow = InReachGlow(g, unlitMat);
                    e.glow.sortingOrder = 4;
                }));
                Reg("ocarina", Make<OcarinaPickup>("Ocarina", "Items", "blue ocarina", new Vector2(0.6f, 0.45f), ArtGenerator.S("Sprites/Village/ocarina"), null, 22, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    e.outline = ArtGenerator.S("Sprites/Village/ocarina_hl");
                    e.glow = InReachGlow(g, unlitMat);
                    e.glow.sortingOrder = 23;
                }));
                Reg("dolls", Make<DollsPickup>("Dolls", "Items", "two little dolls", new Vector2(0.6f, 0.5f), ArtGenerator.S("Sprites/Village/dolls"), null, 22, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    e.outline = ArtGenerator.S("Sprites/Village/dolls_hl");
                    e.glow = InReachGlow(g, unlitMat);
                    e.glow.sortingOrder = 23;
                }));
                Reg("supplychest", Make<SupplyChest>("SupplyChest", "Level", "chest", new Vector2(1.4f, 1.2f), ArtGenerator.S("Sprites/Village/read_chest"), null, 6, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    s.sharedMaterial = unlitMat;          // painted in the light of the room, like the room itself
                    e.closed = ArtGenerator.S("Sprites/Village/read_chest");
                    e.open = ArtGenerator.S("Sprites/Village/read_chest_open");
                    e.outline = ArtGenerator.S("Sprites/Village/read_chest_hl");
                    e.glow = InReachGlow(g, unlitMat);
                }));
                Reg("dollschest", Make<DollsChest>("DollsChest", "Level", "little chest", new Vector2(1.4f, 1.2f), ArtGenerator.S("Sprites/Village/read_chest"), null, 6, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    s.sharedMaterial = unlitMat;          // painted in the light of the room, like the room itself
                    e.closed = ArtGenerator.S("Sprites/Village/read_chest");
                    e.open = ArtGenerator.S("Sprites/Village/read_chest_open");
                    e.outline = ArtGenerator.S("Sprites/Village/read_chest_hl");
                    e.glow = InReachGlow(g, unlitMat);
                }));
                Reg("kennel", Make<Kennel>("Kennel", "Level", "kennel", new Vector2(1.8f, 1f), ArtGenerator.S("Sprites/Village/kennel"), null, 3, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    GroundShadow(g, Vector2.zero, 2f, 2);
                }));
                Reg("villagedog", Make<VillageDog>("VillageDog", "Level", "dog", new Vector2(0.8f, 0.6f), ArtGenerator.S("Sprites/Village/dog_0"), null, 5, (e, g, s) =>
                {
                    var fr = new Sprite[5];
                    for (int i = 0; i < 5; i++) fr[i] = ArtGenerator.S("Sprites/Village/dog_" + i);
                    e.frames = fr;
                    GroundShadow(g, Vector2.zero, 1f, 2);
                }));
                Reg("kennelroom", Make<KennelRoom>("KennelRoom", "Level", "kennel door", new Vector2(1.2f, 1f), ArtGenerator.S("Sprites/Village/kennel_room"), null, 2, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    s.transform.localPosition = new Vector3(4.5f, 2.5f, 0f);      // the picture is the whole room with its walls; the entity stands in the first cell of the floor
                    s.sharedMaterial = unlitMat;                                  // its light is painted in (ArtGenerator.Kennel); the lamps here light the dog and the player
                    var darkGo = new GameObject("Surround");
                    darkGo.transform.SetParent(g.transform, false);
                    darkGo.transform.localPosition = new Vector3(4.5f, 2.5f, 1f);
                    darkGo.transform.localScale = new Vector3(544f / 4f, 304f / 4f, 1f);
                    var dsr = darkGo.AddComponent<SpriteRenderer>();
                    dsr.sprite = ArtGenerator.S("Sprites/Village/room_dark"); dsr.sharedMaterial = unlitMat;
                    dsr.sortingLayerID = s.sortingLayerID; dsr.sortingOrder = s.sortingOrder - 1;
                    Lamp(g, "Lantern", new Vector2(5.5f, 4.6f), 7f, 0.6f, 0.05f);
                    var stove = Lamp(g, "Stove", new Vector2(9.5f, 1.4f), 4.5f, 0.7f, 0.15f); stove.pulse = true;
                    stove.color = new Color(1f, 0.62f, 0.3f);
                }));
                Reg("pavement", Make<Prop>("Pavement", "Level", "street", new Vector2(1f, 0.2f), ArtGenerator.S("Sprites/Village/street_ground"), null, 1, (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    s.transform.localPosition = new Vector3(-1.5f, 0f, 0f);       // placed in the second cell of the street: the picture starts at the level's left edge
                }));
                Reg("interior", Make<VillageInterior>("VillageInterior", "Level", "door", new Vector2(1.2f, 1.7f), rooms[0], null, 2, (e, g, s) =>
                {
                    e.flipWithFacing = false; e.rooms = rooms; e.roomsByHour = roomsByHour;
                    e.homeLampsOut = new[] { "", "_dawn", "_day", "_dusk" }.Select(h => ArtGenerator.S("Sprites/Village/room_7_out" + h)).ToArray();
                    // what hangs close to the eye in a room: in front of everyone (only the rooms that have one)
                    var fgs = new Sprite[8];
                    for (int k = 0; k < 8; k++) fgs[k] = AssetDatabase.LoadAssetAtPath<Sprite>(G + "Art/Sprites/Village/room_fg_" + k + ".png");
                    e.foregrounds = fgs;
                    var fgGo = new GameObject("Foreground");
                    fgGo.transform.SetParent(g.transform, false);
                    fgGo.transform.localPosition = new Vector3(5.5f, 6.5f, -1f);
                    var fgsr = fgGo.AddComponent<SpriteRenderer>();
                    fgsr.sharedMaterial = unlitMat; fgsr.sortingOrder = 40; fgsr.enabled = false;
                    e.foreground = fgsr;
                    s.transform.localPosition = new Vector3(5.5f, 6.5f, 0f);      // the picture is the whole house, both storeys; the entity stands at its door
                    s.sharedMaterial = unlitMat;                                  // its light and shadow are painted in (ArtGenerator.Village, Room): the lamps here light only who is in it
                    // the dark round the house (the room pictures are the house alone): one plain sprite stretched to the
                    // 544 x 304 px the pictures used to be, just behind the room
                    var darkGo = new GameObject("Surround");
                    darkGo.transform.SetParent(g.transform, false);
                    darkGo.transform.localPosition = new Vector3(5.5f, 6.5f, 1f);
                    darkGo.transform.localScale = new Vector3(544f / 4f, 304f / 4f, 1f);
                    var dsr = darkGo.AddComponent<SpriteRenderer>();
                    dsr.sprite = ArtGenerator.S("Sprites/Village/room_dark"); dsr.sharedMaterial = unlitMat;
                    dsr.sortingLayerID = s.sortingLayerID; dsr.sortingOrder = s.sortingOrder - 1;
                    Lamp(g, "RoomLight", new Vector2(5.5f, 3.2f), 10f, 0.5f, 0.06f);
                    Lamp(g, "UpstairsLight", new Vector2(5.5f, 10f), 10f, 0.42f, 0.06f);
                    // the fire: flames that move and a light that flickers (the room puts it in its hearth, or away)
                    var fireGo = new GameObject("Fire");
                    fireGo.transform.SetParent(g.transform, false);
                    var fsr = fireGo.AddComponent<SpriteRenderer>();
                    fsr.sprite = ArtGenerator.S("Sprites/Village/fire_0"); fsr.sharedMaterial = unlitMat; fsr.sortingOrder = 3;
                    var flick = fireGo.AddComponent<SpriteFlicker>();
                    flick.frames = ArtGenerator.Frames("Sprites/Village/fire", 4); flick.fps = 5f;
                    var fl = Lamp(fireGo, "FireLight", new Vector2(0f, 0.6f), 6.5f, 0.9f, 0.22f); fl.pulse = true;       // a slow breathing glow, not a nervous flicker
                    fl.color = new Color(1f, 0.62f, 0.3f);
                    e.fire = fireGo.transform;
                }));
            }
            Reg("sign", Make<Sign>("Sign", "Level", "sign", new Vector2(2.6f, 1f),      // (read from a step or two to either side, not only standing right on it)
                 ArtGenerator.S("Sprites/Props/sign"), null, 3, (e, g, s) => { e.flipWithFacing = false; }));
            Reg("altar", Make<Prop>("Altar", "Level", "altar", new Vector2(1f, 0.4f), ArtGenerator.S("Sprites/Props/altar"), null, 4, (e, g, s) => { e.flipWithFacing = false; }));
            Reg("shopsign", Make<Prop>("ShopSign", "Level", "shop sign", new Vector2(1f, 1f), ArtGenerator.S("Sprites/Props/shopsign"), null, 3, (e, g, s) => { e.flipWithFacing = false; }));
            Reg("shopitem", Make<ShopItem>("ShopItem", "Level", "shop item", new Vector2(0.8f, 0.8f), null, null, 12,
                (e, g, s) =>
                {
                    e.flipWithFacing = false;
                    e.icon = s;
                    s.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                    var tag = new GameObject("Price");
                    tag.transform.SetParent(g.transform, false);
                    tag.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                    var pt = tag.AddComponent<PixelText>();
                    pt.font = font; pt.material = unlitMat; pt.sortingOrder = 60;
                    e.priceTag = pt;
                }));

            foreach (var m in manualEntries)
                if (m != null && m.prefab != null && !string.IsNullOrEmpty(m.id) && !reg.entries.Exists(x => x.id == m.id)) reg.entries.Add(m);
            cfg.prefabs = reg;
            cfg.unitSquare = ArtGenerator.S("Center/unit_square"); cfg.unitSquareFoot = ArtGenerator.S("Center/unit_square_foot"); cfg.unitDisc = ArtGenerator.S("Center/unit_disc");
            EditorUtility.SetDirty(reg);
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
        }

        static void CreateServicesPrefab(GameConfig cfg, SfxLibrary sfx)
        {
            var go = new GameObject("GameServices");
            var gs = go.AddComponent<GameServices>();
            gs.config = cfg;
            var am = go.AddComponent<AudioManager>();
            am.library = sfx;
            PrefabUtility.SaveAsPrefabAsset(go, G + "Resources/GameServices.prefab");
            Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ scenes

        static Camera MakeCamera(Color bg)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.75f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            cam.nearClipPlane = -50f; cam.farClipPlane = 50f;
            go.transform.position = new Vector3(0, 0, -10);
            go.AddComponent<AudioListener>();
            var camData = go.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            cam.allowHDR = true;
            return cam;
        }

        /// <summary>What BossListPanel has built: the panel, one button per boss with its best-time label, and Back.</summary>
        class BossListUI
        {
            public GameObject panel;
            public Button[] buttons;
            public TMPro.TMP_Text[] best;
            public string[] names;
            public int[] stages;
            public Button back;
        }

        /// <summary>
        /// The Challenge list: one button per boss stage of the catalogue (area bosses and the final guardian), six
        /// rows shown and the rest scrolled to. Built for the main menu and again for the pause screen of a
        /// Challenge fight, where another boss can be picked without leaving the game.
        /// </summary>
        /// <summary>The short name of an area for a Challenge row, and a colour that is that area's own.</summary>
        static (string, Color) ChallengeArea(AreaConfig area, bool final)
        {
            var (name, color, _) = ChallengeTheme(area, final);
            return (name, color);
        }

        /// <summary>An area's short name, its own colour and its tile set (whose back wall the Challenge row is made of).</summary>
        internal static (string, Color, string) ChallengeTheme(AreaConfig area, bool final)
        {
            if (final) return ("Sunken Vault", new Color(1f, 0.82f, 0.4f), "Vault");
            string n = area != null ? area.displayName : "";
            switch (n)
            {
                case "Mossroot Caverns": return ("Mossroot", new Color(0.55f, 0.9f, 0.45f), "Mossroot");
                case "Emberdeep Mines": return ("Emberdeep", new Color(1f, 0.55f, 0.25f), "Emberdeep");
                case "Sunfall Cliffs": return ("Sunfall", new Color(1f, 0.85f, 0.45f), "Sunfall");
                case "Frostdeep Hollows": return ("Frostdeep", new Color(0.6f, 0.9f, 1f), "Frost");
                case "Sporegloom": return ("Sporegloom", new Color(0.75f, 0.55f, 1f), "Sporegloom");
                case "Gearworks": return ("Gearworks", new Color(0.85f, 0.7f, 0.45f), "Gearworks");
                case "Sandsunk Tombs": return ("Sandsunk", new Color(0.95f, 0.8f, 0.55f), "Sandsunk");
                case "Shardlight Geode": return ("Geode", new Color(0.55f, 0.85f, 1f), "Geode");
                case "Drowned Grotto": return ("Grotto", new Color(0.4f, 0.9f, 0.85f), "Grotto");
                case "Briarwood Canopy": return ("Briarwood", new Color(0.6f, 0.9f, 0.4f), "Briarwood");
                case "Waxhive": return ("Waxhive", new Color(1f, 0.75f, 0.3f), "Waxhive");
                case "Cinderfall Caldera": return ("Caldera", new Color(1f, 0.45f, 0.18f), "Caldera");
                case "The Mirrormere": return ("Mirrormere", new Color(0.7f, 0.8f, 1f), "Mirrormere");
                case "The Stilled Hours": return ("Stilled Hours", new Color(0.95f, 0.8f, 0.45f), "Hours");
                case "Wyrmgut": return ("Wyrmgut", new Color(0.95f, 0.5f, 0.55f), "Wyrmgut");
                default: return (n, new Color(0.85f, 0.85f, 0.85f), null);
            }
        }

        /// <summary>
        /// Dresses a Challenge row in its area's banner (UI/challenge_*: the area's colours, its things at both ends)
        /// with the boss's own badge at the left, and a chevron that shows while the row is in focus. A thin edge of
        /// the row's own strip is left showing all round - it is what lights up gold when the row is in focus.
        /// </summary>
        static void ThemeChallengeRow(Button row, Vector2 size, string tileSet, string bossName)
        {
            const float edge = 3f;
            var banner = !string.IsNullOrEmpty(tileSet) ? ArtGenerator.S("UI/challenge_" + tileSet.ToLowerInvariant()) : null;
            if (banner != null)
            {
                var b = UIBuilder.Img(row.transform, "Banner", banner, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x - edge * 2f, size.y - edge * 2f));
                b.raycastTarget = false;
                b.transform.SetSiblingIndex(0);                    // behind the words
            }
            // the boss's badge (its achievement's picture)
            string id = null;
            foreach (var e in Achievements.BossList) if (e.boss == bossName) id = e.id;
            var badge = id != null ? ArtGenerator.S("UI/ach_" + id) : null;
            if (badge != null)
            {
                var frame = UIBuilder.Img(row.transform, "BadgeFrame", null, new Color(0.04f, 0.03f, 0.06f, 0.9f), new Vector2(0f, 0.5f), new Vector2(29, 0), new Vector2(46, 46));
                frame.raycastTarget = false;
                var bi = UIBuilder.Img(row.transform, "Badge", badge, Color.white, new Vector2(0f, 0.5f), new Vector2(31, 0), new Vector2(42, 42));
                bi.raycastTarget = false;
            }
            // the chevron, shown only while this row is in focus
            var chev = UIBuilder.Img(row.transform, "Chevron", ArtGenerator.S("UI/challenge_chevron"), Color.white, new Vector2(0f, 0.5f), new Vector2(10, 0), new Vector2(14, 22));
            chev.raycastTarget = false;
            chev.gameObject.SetActive(false);
            row.gameObject.AddComponent<SelectedMark>().mark = chev.gameObject;
        }

        static BossListUI BossListPanel(Transform parent, GameConfig cfg, Vector2 pos)
        {
            var ui = new BossListUI();
            var gold = new Color(1f, 0.84f, 0.38f);
            var bossReg = AssetDatabase.LoadAssetAtPath<PrefabRegistry>(G + "Data/PrefabRegistry.asset");
            var bossStages = new List<int>();
            var bossNames = new List<string>();
            var bossKeys = new List<string>();        // display name as written on the prefab: the key of its record
            var rows = new List<(int si, string name, AreaConfig area, bool late, bool final)>();
            // (the stages' areas read from the config asset itself: references held from before the scene was built
            // have been let go by then, as the prefabs' have)
            var cfgAsset = AssetDatabase.LoadAssetAtPath<GameConfig>(G + "Data/GameConfig.asset");
            if (cfgAsset != null && cfgAsset.stages != null && cfgAsset.stages.Length == cfg.stages.Length) cfg = cfgAsset;
            for (int si = 0; si < cfg.stages.Length; si++)
            {
                var st = cfg.stages[si];
                if ((st.kind != LevelKind.Boss && st.kind != LevelKind.Final) || st.handcrafted == null) continue;
                string bossId = "";
                foreach (var line in st.handcrafted.text.Split('\n'))
                {
                    string l = line.Trim();
                    if (l == "---") break;
                    if (l.StartsWith("boss:")) bossId = l.Substring(5).Trim();
                }
                // looked up in the registry asset itself (cfg.prefabs is not reliable while scenes are being rebuilt)
                var entry = bossId.Length > 0 && bossReg != null ? bossReg.entries.Find(en => en != null && en.id == bossId) : null;
                var prefab = entry != null ? entry.prefab : null;
                if (prefab == null) continue;
                rows.Add((si, prefab.displayName, st.area, st.lateBoss, st.kind == LevelKind.Final));
            }
            // In the order of the areas (each area's first boss, then its harder one), the last hall at the very end:
            // the two bosses of an area side by side, each row marked with its area.
            rows.Sort((a, b) =>
            {
                if (a.final != b.final) return a.final ? 1 : -1;
                int na = a.area != null ? a.area.areaNumber : 99, nb = b.area != null ? b.area.areaNumber : 99;
                if (na != nb) return na.CompareTo(nb);
                if (a.late != b.late) return a.late ? 1 : -1;
                return a.si.CompareTo(b.si);
            });
            foreach (var r in rows)
            {
                bossStages.Add(r.si);
                bossKeys.Add(r.name);
                bossNames.Add(r.name);       // just the name, as it is written; the area is on the row's own tag
            }
            // The list grows with every boss added, the panel does not: it shows six rows, and the rest is reached
            // with the scrollbar, the mouse wheel, or simply by moving the selection down (ScrollToSelected).
            const float rowStep = 72f, groupGap = 16f;
            int rowsShown = Mathf.Min(6, bossStages.Count);
            float listHeight = rowsShown * rowStep;
            // where each row sits: a little gap wherever the area changes
            var rowY = new float[rows.Count];
            float y = 5f;
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0 && (rows[i].area != rows[i - 1].area || rows[i].final != rows[i - 1].final)) y += groupGap;
                rowY[i] = y;
                y += rowStep;
            }
            float contentHeight = y;
            // (the heading and the list straight under it: no line of explanation between them)
            var bp = UIBuilder.Panel(parent, "BossPanel", new Vector2(0.5f, 0.5f), pos, new Vector2(820, 260 + listHeight));
            UIBuilder.Label(bp.transform, "Title", "Challenge", 46, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(700, 64));
            // the window the rows are seen through
            var view = UIBuilder.Img(bp.transform, "BossView", null, new Color(0f, 0f, 0f, 0f), new Vector2(0.5f, 1f), new Vector2(-8, -120), new Vector2(724, listHeight));       // (top anchor: the position is that of the top edge)
            view.raycastTarget = true;                                   // so the wheel works between the rows too
            view.gameObject.AddComponent<RectMask2D>();
            var content = UIBuilder.Node(view.transform, "Content");
            var crt = UIBuilder.Rect(content);
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f); crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(0f, contentHeight);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = crt; scroll.viewport = view.rectTransform;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 36f; scroll.inertia = false;
            view.gameObject.AddComponent<ScrollToSelected>();
            if (bossStages.Count > rowsShown)
            {
                var track = UIBuilder.Img(bp.transform, "BossScrollbar", null, new Color(1f, 1f, 1f, 0.1f), new Vector2(0.5f, 1f), new Vector2(374, -125), new Vector2(10, listHeight - 10));
                track.raycastTarget = true;
                var handle = UIBuilder.Img(track.transform, "Handle", null, new Color(1f, 0.84f, 0.38f, 0.85f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                handle.rectTransform.anchorMin = Vector2.zero; handle.rectTransform.anchorMax = Vector2.one;
                handle.rectTransform.offsetMin = Vector2.zero; handle.rectTransform.offsetMax = Vector2.zero;
                handle.raycastTarget = true;
                var bar = track.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
                var nav = bar.navigation; nav.mode = Navigation.Mode.None; bar.navigation = nav;      // the keys go from row to row, never onto the bar
                scroll.verticalScrollbar = bar;
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            }
            ui.buttons = new Button[bossStages.Count];
            ui.best = new TMPro.TMP_Text[bossStages.Count];
            ui.names = bossKeys.ToArray();
            for (int i = 0; i < bossStages.Count; i++)
            {
                ui.buttons[i] = UIBuilder.Button(content.transform, "Boss_" + i, bossNames[i], new Vector2(0.5f, 1f), new Vector2(0, -rowY[i]), new Vector2(700, 62));
                // the row wears the banner of the area it guards, the boss's badge at its left end
                var (_, _, tileSet) = ChallengeTheme(rows[i].area, rows[i].final);
                ThemeChallengeRow(ui.buttons[i], new Vector2(700, 62), tileSet, rows[i].name);
                // best time and the no-damage badge, at the right end of the button
                // on a dark plate of its own at the right end, so it reads over the banner's things (shown only with a record)
                var plate = UIBuilder.Img(ui.buttons[i].transform, "BestPlate", UIBuilder.softRowSprite, new Color(0.03f, 0.02f, 0.05f, 0.97f), new Vector2(1f, 0.5f), new Vector2(-12, 0), new Vector2(176, 40));
                if (UIBuilder.softRowSprite != null) { plate.type = Image.Type.Sliced; plate.pixelsPerUnitMultiplier = 2f; }
                plate.raycastTarget = false;
                ui.best[i] = UIBuilder.Label(plate.transform, "Best", "", 22, new Color(1f, 0.86f, 0.42f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 40), false);
            }
            ui.stages = bossStages.ToArray();
            ui.back = UIBuilder.Button(bp.transform, "Back", "Back", new Vector2(0.5f, 0f), new Vector2(0, 36), new Vector2(320, 66));
            ui.panel = bp.gameObject;
            PopupMotion.On(bp.gameObject, bp.rectTransform);
            return ui;
        }

        static void BuildMenuScene(GameConfig cfg)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeCamera(new Color(0.06f, 0.045f, 0.05f));
            UIBuilder.EventSystem();
            var canvas = UIBuilder.Canvas("MenuCanvas", 0);
            var t = canvas.transform;
            var gold = new Color(1f, 0.84f, 0.38f);

            // Picture of the cave mouth: always covers the screen, whatever its shape (ArtGenerator.MenuArt).
            var art = UIBuilder.Img(t, "Backdrop", ArtGenerator.S("UI/menu_bg"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UIBuilder.Stretch(art.rectTransform);
            var fit = art.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fit.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
            // the traveller's scarf, blowing in the wind: a small animation laid exactly over its place in the picture
            // (anchored by picture coordinates, so it stays put however the picture is scaled or cropped)
            {
                var r = ArtGenerator.MenuScarfRect;
                var scarf = UIBuilder.Img(art.transform, "Scarf", ArtGenerator.S("UI/menu_scarf_0"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                var srt = scarf.rectTransform;
                srt.anchorMin = new Vector2(r.xMin / (float)ArtGenerator.MenuArtW, r.yMin / (float)ArtGenerator.MenuArtH);
                srt.anchorMax = new Vector2(r.xMax / (float)ArtGenerator.MenuArtW, r.yMax / (float)ArtGenerator.MenuArtH);
                srt.offsetMin = srt.offsetMax = Vector2.zero;
                var sa = scarf.gameObject.AddComponent<MenuSpriteAnim>();
                sa.frames = new Sprite[ArtGenerator.ScarfFrames];
                for (int f = 0; f < sa.frames.Length; f++) sa.frames[f] = ArtGenerator.S("UI/menu_scarf_" + f);
            }
            // snow falling over the picture, behind everything else on the screen
            var snow = UIBuilder.Node(t, "Snow");
            UIBuilder.Stretch(UIBuilder.Rect(snow));
            snow.AddComponent<MenuSnow>();
            var vig = UIBuilder.Img(t, "Vignette", ArtGenerator.S("UI/vignette"), new Color(0f, 0f, 0f, 0.3f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UIBuilder.Stretch(vig.rectTransform);

            // The title, "Brindlemoor: The Sunstone Hunt":
            // the series name in tall gold capitals with a larger first letter, the name of this part spaced out
            // under it, then one line of story.
            var title = UIBuilder.Label(t, "Title", "<size=178>B</size>RINDLEMOOR", 128, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(1700, 200));
            title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            UIBuilder.GoldGradient(title);
            string spaced = string.Join(" ", GameConst.PartName.ToUpperInvariant().Replace(" ", "  ").ToCharArray());
            var part = UIBuilder.Label(t, "Part", spaced, 40, new Color(0.96f, 0.9f, 0.74f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -236), new Vector2(1500, 56));
            var story = UIBuilder.Label(t, "Subtitle", "Winter will not leave Brindlemoor. Bring the Sunstone home.", 28, new Color(0.84f, 0.88f, 0.98f, 0.9f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -296), new Vector2(1400, 44), true, FontStyle.Italic);

            var menu = new GameObject("MainMenu").AddComponent<MainMenuController>();
            menu.config = cfg;
            menu.studioLogo = ArtGenerator.Find("UI/studio_logo");
            menu.titleObjects = new[] { title.gameObject, part.gameObject, story.gameObject };
            // everything built from here on in this scene - the list, Settings, Controls, Challenge, Records - gets
            // the title-screen look (quiet panels, strip buttons, serif texts). Switched off again before saving.
            UIBuilder.menuStyle = true;

            // the main list: plain words, a gold marker beside the one in focus
            var main = UIBuilder.Node(t, "MainPanel");
            UIBuilder.Place(UIBuilder.Rect(main), new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(620, 420));
            var shade = UIBuilder.Img(main.transform, "Shade", ArtGenerator.S("UI/menu_shade"), new Color(0.02f, 0.03f, 0.1f, 0.78f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(900, 640));
            var mt = main.transform;
            Vector2 bs = new Vector2(560, 60);
            Button Entry(string name, string label, int row)
            {
                var b = UIBuilder.TextButton(mt, name, label, new Vector2(0.5f, 1f), new Vector2(0, -20 - row * 66), bs, 42, out var tx);
                return b;
            }
            // (no "Tutorial" here any more: a new game begins with it, and its pause screen can skip it)
            menu.startButton = Entry("Start", "Start", 0);
            menu.tutorialButton = null;
            menu.bossButton = Entry("BossTest", "Challenge", 1);
            menu.settingsButton = Entry("Settings", "Settings", 2);
            menu.recordsButton = null;          // (the records are on the Achievements screen)
            menu.achievementsButton = Entry("Achievements", "Achievements", 3);
            menu.quitButton = Entry("Quit", "Quit", 4);
            var ptrImg = UIBuilder.Img(t, "Pointer", ArtGenerator.S("UI/menu_pointer"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42, 33));
            var ptr = menu.gameObject.AddComponent<MenuPointer>();
            ptr.pointer = ptrImg.rectTransform; ptr.scope = main.transform;
            menu.mainPanel = main;
            PopupMotion.On(main);                   // (every screen and panel comes up the same way: PopupMotion)

            menu.keysPanel = UIBuilder.KeysPanel(t);
            // boss test: one button per boss stage of the run (area bosses and the final guardian)
            {
                var ui = BossListPanel(t, cfg, new Vector2(0, -40));
                menu.bossButtons = ui.buttons; menu.bossBest = ui.best; menu.bossNames = ui.names; menu.bossStages = ui.stages; menu.bossLockIcon = ArtGenerator.S("UI/challenge_lock");
                menu.bossBack = ui.back; menu.bossPanel = ui.panel;
            }
            // save slots: Start Run asks which of the three to play
            {
                var sp = UIBuilder.Panel(t, "SlotPanel", new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1040, 600));
                UIBuilder.Label(sp.transform, "Title", "Choose a Save", 46, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(800, 64));
                UIBuilder.Label(sp.transform, "Hint", "Each save keeps its own village, embers and records.", 22, new Color(1f, 1f, 1f, 0.75f),
                    TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -104), new Vector2(900, 32));
                int n = SaveSystem.SlotCount;
                menu.slotButtons = new Button[n]; menu.slotTexts = new TMPro.TMP_Text[n];
                menu.slotErase = new Button[n]; menu.slotEraseLabels = new TMPro.TMP_Text[n];
                for (int i = 0; i < n; i++)
                {
                    float y = -160 - i * 104;
                    menu.slotButtons[i] = UIBuilder.Button(sp.transform, "Slot_" + i, "", new Vector2(0.5f, 1f), new Vector2(-90, y), new Vector2(760, 92), out menu.slotTexts[i]);
                    menu.slotTexts[i].fontSize = 26; menu.slotTexts[i].lineSpacing = 12f;
                    menu.slotErase[i] = UIBuilder.Button(sp.transform, "Erase_" + i, "Erase", new Vector2(0.5f, 1f), new Vector2(392, y), new Vector2(170, 92), out menu.slotEraseLabels[i]);
                    menu.slotEraseLabels[i].fontSize = 26;
                }
                menu.slotBack = UIBuilder.Button(sp.transform, "Back", "Back", new Vector2(0.5f, 0f), new Vector2(0, 36), new Vector2(320, 66));
                menu.slotPanel = sp.gameObject;
                PopupMotion.On(sp.gameObject, sp.rectTransform);
            }
            menu.settingsPanel = UIBuilder.Settings(t);
            menu.recordsPanel = null;               // (the records are on the Achievements screen, below)
            {
                // Achievements, on one page: the overall statistics at the top, then a grid of tiles (one for each
                // achievement: its picture in a frame, a lock over it while not earned); a tile pressed shows its
                // name and what earns it in a box beside it
                var ap = UIBuilder.Panel(t, "AchievementsPanel", new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1180, 900));
                var ach = ap.gameObject.AddComponent<AchievementsPanel>();
                PopupMotion.On(ap.gameObject, ap.rectTransform);
                var dimGold = new Color(1f, 0.84f, 0.38f, 0.75f);
                TMPro.TMP_Text TopLeft(string name, string text, int size, Color c, float x, float y, float w, float h, FontStyle style = FontStyle.Normal)
                {
                    var l = UIBuilder.Label(ap.transform, name, text, size, c, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(x, y), new Vector2(w, h), true, style);
                    return l;
                }
                TopLeft("StatsHead", "Overall Statistics", 36, gold, 80, -40, 700, 50);
                TopLeft("RunsHead", "Runs", 20, dimGold, 110, -112, 440, 30, FontStyle.Bold);
                TopLeft("BossHead", "Challenge  -  best time against each boss", 20, dimGold, 540, -112, 560, 30, FontStyle.Bold);
                menu.recordsText = TopLeft("Stats", "", 24, Color.white, 110, -152, 480, 300);
                menu.recordsText.lineSpacing = 30f;
                // the bosses: one column, the size of the statistics beside it, in a window between the heading and the
                // Achievements heading that it scrolls in (the wheel, its bar, a pad's right stick) - however many there are
                {
                    const float bx = 540, by = -150, bw = 540, bh = 300;
                    var bossView = UIBuilder.Img(ap.transform, "BossView", null, new Color(0f, 0f, 0f, 0f), new Vector2(0f, 1f), new Vector2(bx, by), new Vector2(bw, bh));
                    bossView.rectTransform.pivot = new Vector2(0f, 1f);
                    bossView.rectTransform.anchoredPosition = new Vector2(bx, by);
                    bossView.raycastTarget = true;                       // (so the wheel works over it)
                    bossView.gameObject.AddComponent<RectMask2D>();
                    var bl = UIBuilder.Label(bossView.transform, "Bosses", "", 22, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 1f), Vector2.zero, new Vector2(bw - 24, bh), true);
                    var brt = bl.rectTransform;
                    brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f); brt.pivot = new Vector2(0f, 1f); brt.anchoredPosition = Vector2.zero;
                    bl.lineSpacing = 12f;
                    bl.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                    bl.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                    menu.bossRecordsText = bl;
                    var bscroll = bossView.gameObject.AddComponent<ScrollRect>();
                    bscroll.content = brt; bscroll.viewport = bossView.rectTransform;
                    bscroll.horizontal = false; bscroll.vertical = true;
                    bscroll.movementType = ScrollRect.MovementType.Clamped; bscroll.scrollSensitivity = 30f; bscroll.inertia = false;
                    var btrack = UIBuilder.Img(ap.transform, "BossScrollbar", null, new Color(1f, 1f, 1f, 0.1f), new Vector2(0f, 1f), new Vector2(bx + bw + 4, by - 8), new Vector2(10, bh - 16));
                    btrack.raycastTarget = true;
                    var bhandle = UIBuilder.Img(btrack.transform, "Handle", null, new Color(1f, 0.84f, 0.38f, 0.85f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    UIBuilder.Stretch(bhandle.rectTransform);
                    bhandle.raycastTarget = true;
                    var bbar = btrack.gameObject.AddComponent<Scrollbar>();
                    bbar.direction = Scrollbar.Direction.BottomToTop;
                    bbar.handleRect = bhandle.rectTransform; bbar.targetGraphic = bhandle;
                    var bnav = bbar.navigation; bnav.mode = Navigation.Mode.None; bbar.navigation = bnav;
                    bscroll.verticalScrollbar = bbar;
                    bscroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                    ach.bossScroll = bscroll;
                }
                TopLeft("AchHead", "Achievements", 36, gold, 80, -484, 700, 50);
                ach.count = UIBuilder.Label(ap.transform, "Count", "", 26, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-80, -508), new Vector2(200, 40));
                ach.count.rectTransform.pivot = new Vector2(1f, 0.5f);
                // the grid: eight to a row, each tile 26 px shown at four times (104) over its 24 px picture (96)
                int n = Achievements.All.Length;
                const float tile = 104f, gap = 22f, pad = 12f; const int perRow = 8, rowsShown = 2;
                // the window the grid is seen through: two rows; more are reached with the scrollbar, the wheel, or by
                // moving the selection down (ScrollToSelected). BACK sits below it, so the grid never reaches it.
                int rows = Mathf.Max(1, (n + perRow - 1) / perRow);
                float viewW = pad * 2 + perRow * tile + (perRow - 1) * gap, viewH = pad * 2 + rowsShown * tile + (rowsShown - 1) * gap;
                var gridView = UIBuilder.Img(ap.transform, "GridView", null, new Color(0f, 0f, 0f, 0f), new Vector2(0f, 1f), new Vector2(98, -538), new Vector2(viewW, viewH));
                gridView.raycastTarget = true;                           // (so the wheel works between the tiles too)
                gridView.gameObject.AddComponent<RectMask2D>();
                var grid = UIBuilder.Node(gridView.transform, "Grid");
                var grt = UIBuilder.Rect(grid);
                grt.anchorMin = new Vector2(0f, 1f); grt.anchorMax = new Vector2(1f, 1f); grt.pivot = new Vector2(0.5f, 1f);
                grt.anchoredPosition = Vector2.zero; grt.sizeDelta = new Vector2(0f, pad * 2 + rows * tile + (rows - 1) * gap);
                var gscroll = gridView.gameObject.AddComponent<ScrollRect>();
                gscroll.content = grt; gscroll.viewport = gridView.rectTransform;
                gscroll.horizontal = false; gscroll.vertical = true;
                gscroll.movementType = ScrollRect.MovementType.Clamped; gscroll.scrollSensitivity = 40f; gscroll.inertia = false;
                gridView.gameObject.AddComponent<ScrollToSelected>().margin = pad;
                ach.scroll = gscroll;
                if (rows > rowsShown)
                {
                    var track = UIBuilder.Img(ap.transform, "GridScrollbar", null, new Color(1f, 1f, 1f, 0.1f), new Vector2(0f, 1f), new Vector2(98 + viewW + 14, -538 - 8), new Vector2(10, viewH - 16));
                    track.raycastTarget = true;
                    var handle = UIBuilder.Img(track.transform, "Handle", null, new Color(1f, 0.84f, 0.38f, 0.85f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    UIBuilder.Stretch(handle.rectTransform);
                    handle.raycastTarget = true;
                    var bar = track.gameObject.AddComponent<Scrollbar>();
                    bar.direction = Scrollbar.Direction.BottomToTop;
                    bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
                    var nav = bar.navigation; nav.mode = Navigation.Mode.None; bar.navigation = nav;      // the keys go from tile to tile, never onto the bar
                    gscroll.verticalScrollbar = bar;
                    gscroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
                }
                ach.icons = new Image[n]; ach.frames = new Image[n]; ach.locks = new Image[n]; ach.tiles = new Button[n]; ach.pictures = new Sprite[n]; ach.ids = new string[n];
                for (int i = 0; i < n; i++)
                {
                    var go = UIBuilder.Node(grid.transform, "Tile" + i);
                    UIBuilder.Place(UIBuilder.Rect(go), new Vector2(0f, 1f), new Vector2(pad + tile / 2 + (i % perRow) * (tile + gap), -pad - tile / 2 - (i / perRow) * (tile + gap)), new Vector2(tile, tile), new Vector2(0.5f, 0.5f));
                    var hit = go.AddComponent<Image>(); hit.color = new Color(0f, 0f, 0f, 0f);      // (only so the mouse can find it)
                    var b = go.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                    var at = go.AddComponent<AchievementTile>(); at.panel = ach; at.index = i;
                    at.focus = UIBuilder.Img(go.transform, "Focus", UIBuilder.softSlotSprite != null ? UIBuilder.softSlotSprite : UIBuilder.slotSprite, new Color(1f, 0.82f, 0.4f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tile + 20, tile + 20), true);
                    at.focus.enabled = false;
                    ach.tiles[i] = b;
                    ach.ids[i] = Achievements.All[i].id;
                    ach.pictures[i] = ArtGenerator.S("UI/" + Achievements.All[i].Icon);
                    ach.icons[i] = UIBuilder.Img(go.transform, "Icon", ach.pictures[i], Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
                    ach.frames[i] = UIBuilder.Img(go.transform, "Frame", ArtGenerator.S("UI/ach_frame"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tile, tile));
                    ach.locks[i] = UIBuilder.Img(go.transform, "Lock", ArtGenerator.S("UI/ach_lock"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32, 40));
                }
                ach.frameEarned = ArtGenerator.S("UI/ach_frame_gold");
                ach.frameLocked = ArtGenerator.S("UI/ach_frame");
                ach.secretPicture = ArtGenerator.S("UI/ach_secret");
                ach.back = UIBuilder.Button(ap.transform, "Back", "Back", new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(280, 58));
                {
                    // the box beside the tile pressed (anchored at the middle of the panel, its pivot at its top left)
                    var tip = UIBuilder.Panel(ap.transform, "Tip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 150));
                    tip.rectTransform.pivot = new Vector2(0f, 1f);
                    tip.color = new Color(0.8f, 0.85f, 1f, 1f);
                    ach.tip = tip.rectTransform;
                    // a solid back under the frame, so the tiles behind it do not show through
                    var solid = UIBuilder.Img(tip.transform, "Back", ArtGenerator.S("Center/pixel"), new Color(0.06f, 0.07f, 0.13f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    UIBuilder.Stretch(solid.rectTransform, 6f);
                    ach.tipTitle = UIBuilder.Label(tip.transform, "Name", "", 26, gold, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(18, -18), new Vector2(344, 36), true, FontStyle.Bold);
                    ach.tipText = UIBuilder.Label(tip.transform, "Line", "", 22, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(18, -58), new Vector2(344, 90));
                    tip.gameObject.SetActive(false);
                }
                menu.achievementsPanel = ach;
                ap.gameObject.SetActive(false);
            }
            menu.versionText = UIBuilder.Label(t, "Version", "", 22, new Color(1, 1, 1, 0.5f), TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(20, 16), new Vector2(900, 40), false);
            UIBuilder.Label(t, "Hint", "[move] navigate   ·   [confirm] select   ·   [jump] jump   ·   [whip] blade   ·   [use] use gear   ·   hold [gear] gear wheel   ·   [enter] enter", 22,
                new Color(1, 1, 1, 0.55f), TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-20, 16), new Vector2(1300, 40), false);

            // Loading screen (menu -> game): its own canvas above everything, kept across scene changes.
            {
                var lc = UIBuilder.Canvas("LoadingCanvas", 100);
                var ls = lc.gameObject.AddComponent<LoadingScreen>();
                var cover = UIBuilder.Node(lc.transform, "Cover");
                UIBuilder.Stretch(UIBuilder.Rect(cover));
                ls.cover = cover;
                ls.group = cover.AddComponent<CanvasGroup>();
                var mid = new Vector2(0.5f, 0.5f);
                var back = UIBuilder.Img(cover.transform, "Back", null, new Color(0.035f, 0.045f, 0.11f, 1f), mid, Vector2.zero, Vector2.zero);
                UIBuilder.Stretch(back.rectTransform);
                back.raycastTarget = true;
                var lsnow = UIBuilder.Node(cover.transform, "Snow");
                UIBuilder.Stretch(UIBuilder.Rect(lsnow));
                var lsn = lsnow.AddComponent<MenuSnow>();
                lsn.farFlakes = 70; lsn.nearFlakes = 24;
                var lt = UIBuilder.Label(cover.transform, "Title", "<size=92>B</size>RINDLEMOOR", 66, Color.white, TextAnchor.MiddleCenter, mid, new Vector2(0, 150), new Vector2(1400, 120));
                lt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                string lspaced = string.Join(" ", GameConst.PartName.ToUpperInvariant().Replace(" ", "  ").ToCharArray());
                UIBuilder.Label(cover.transform, "Part", lspaced, 24, new Color(0.96f, 0.9f, 0.74f), TextAnchor.MiddleCenter, mid, new Vector2(0, 62), new Vector2(1200, 40));
                ls.tip = UIBuilder.Label(cover.transform, "Tip", "", 30, new Color(0.84f, 0.88f, 0.98f, 0.95f), TextAnchor.MiddleCenter, mid, new Vector2(0, -70), new Vector2(1300, 110), true, FontStyle.Italic);
                var track = UIBuilder.Img(cover.transform, "Track", ArtGenerator.S("Center/pixel"), new Color(1f, 0.84f, 0.38f, 0.22f), mid, new Vector2(0, -190), new Vector2(600, 4));
                var lfill = UIBuilder.Img(track.transform, "Fill", ArtGenerator.S("Center/pixel"), new Color(1f, 0.84f, 0.38f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0, 4));
                ls.fill = lfill.rectTransform; ls.fillWidth = 600f;
                ls.loadingText = UIBuilder.Label(cover.transform, "Loading", "Loading...", 24, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleLeft, mid, new Vector2(0, -232), new Vector2(120, 36));
                ls.tips = new[]
                {
                    "Bombs open walls. They open you just as easily.",
                    "A rope reaches where a jump cannot.",
                    "Hold [gear] to choose what you carry in your hand.",
                    "Shopkeepers remember a thief for the rest of the run.",
                    "Stay too long in one level and something comes looking for you.",
                    "Every boss gives itself away just before it strikes.",
                    "Boots, coats and charms from the shops make a hard place easier - none of them is needed.",
                    "Hanging from a ledge is a good place to think.",
                };
            }
            UIBuilder.menuStyle = false;
            EditorSceneManager.SaveScene(scene, G + "Scenes/MainMenu.unity");
        }

        static Tilemap MakeTilemap(Transform parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<Tilemap>();
            var r = go.AddComponent<TilemapRenderer>();
            r.sortingOrder = order;
            r.sharedMaterial = spriteMat;
            r.mode = TilemapRenderer.Mode.Chunk;
            return tm;
        }

        static void BuildGameScene(GameConfig cfg, InputActionAsset input, PixelFont font)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = MakeCamera(new Color(0.08f, 0.06f, 0.05f));
            var follow = cam.gameObject.AddComponent<CameraFollow>();

            // outdoor sky backdrop (enabled by GameDirector in outdoor areas)
            var skyGo = new GameObject("Sky");
            skyGo.transform.SetParent(cam.transform, false);
            var sky = skyGo.AddComponent<SkyBackdrop>();
            sky.cam = cam;
            SpriteRenderer SkySr(string name, string sprite, int order)
            {
                var go = new GameObject(name);
                go.transform.SetParent(skyGo.transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = ArtGenerator.S(sprite); r.sharedMaterial = unlitMat; r.sortingOrder = order;
                return r;
            }
            sky.gradient = SkySr("Gradient", "Sky/gradient", -41);
            sky.sun = SkySr("Sun", "Sky/sun", -39);
            sky.moonSprite = ArtGenerator.S("Sky/moon");
            sky.stars = SkySr("Stars", "Sky/stars", -40);
            sky.stars.gameObject.SetActive(false);
            sky.layers = new[] { SkySr("Range", "Sky/range", -38), SkySr("Mountains", "Sky/mountains", -37), SkySr("Hills", "Sky/hills", -35) };
            sky.parallax = new[] { 0.04f, 0.1f, 0.24f };
            sky.layerHeight = new[] { 0.8f, -0.6f, -3.0f };
            sky.layerBase = new[] { BottomColour("Sky/range"), BottomColour("Sky/mountains"), BottomColour("Sky/hills") };
            sky.clouds = new[]
            {
                SkySr("Cloud0", "Sky/cloud_0", -36), SkySr("Cloud1", "Sky/cloud_1", -36), SkySr("Cloud2", "Sky/cloud_0", -36),
                SkySr("Cloud3", "Sky/cloud_1", -38), SkySr("Cloud4", "Sky/cloud_0", -38),
            };
            skyGo.SetActive(false);

            // indoor parallax rock layers (enabled by GameDirector in indoor areas)
            var caveGo = new GameObject("CaveBackdrop");
            caveGo.transform.SetParent(cam.transform, false);
            var cave = caveGo.AddComponent<CaveBackdrop>();
            cave.cam = cam;
            SpriteRenderer CaveSr(string name, string sprite, int order, float alpha)
            {
                var go = new GameObject(name);
                go.transform.SetParent(caveGo.transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = ArtGenerator.S(sprite); r.sharedMaterial = spriteMat; r.sortingOrder = order;
                r.color = new Color(0.1f, 0.08f, 0.12f, alpha);
                return r;
            }
            cave.layers = new[] { CaveSr("Far", "Sky/cave_0", -19, 0.22f), CaveSr("Near", "Sky/cave_1", -18, 0.3f) };
            cave.parallax = new[] { 0.55f, 0.78f };

            // open-air forest far off in the mist, over the camera's sky colour (enabled by GameDirector in open-air areas)
            var forestGo = new GameObject("ForestBackdrop");
            forestGo.transform.SetParent(cam.transform, false);
            var forest = forestGo.AddComponent<ForestBackdrop>();
            forest.cam = cam;
            ForestBackdrop.Layer ForestLayer(string name, string sprite, int order, ForestBackdrop.Kind kind, float parallax)
            {
                var go = new GameObject(name);
                go.transform.SetParent(forestGo.transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = ArtGenerator.S(sprite); r.sharedMaterial = unlitMat; r.sortingOrder = order;
                return new ForestBackdrop.Layer { renderer = r, kind = kind, parallax = parallax };
            }
            forest.layers = new[]
            {
                ForestLayer("FarTrunks", "Sky/forest_far", -40, ForestBackdrop.Kind.Trunks, 0.12f),
                ForestLayer("MidTrunks", "Sky/forest_mid", -39, ForestBackdrop.Kind.Trunks, 0.25f),
                ForestLayer("Shafts", "Sky/forest_shafts", -38, ForestBackdrop.Kind.Shafts, 0.25f),   // with the mid trunks it lights
                ForestLayer("NearTrunks", "Sky/forest_near", -37, ForestBackdrop.Kind.Trunks, 0.42f),
                ForestLayer("Undergrowth", "Sky/forest_under", -36, ForestBackdrop.Kind.Undergrowth, 0.5f),
                ForestLayer("Canopy", "Sky/forest_canopy", -35, ForestBackdrop.Kind.Canopy, 0.5f),
            };
            forestGo.SetActive(false);

            // post-processing + lighting + atmosphere
            var postGo = new GameObject("PostFX");
            var vol = postGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = PostProfile();
            var lightGo = new GameObject("Lighting");
            var lighting = lightGo.AddComponent<LevelLighting>();
            lighting.torchFrames = ArtGenerator.Frames("Sprites/Props/torch_flame", 3);
            lighting.torchBracket = ArtGenerator.S("Sprites/Props/torch");
            lighting.glowMaterial = unlitMat;
            lighting.litMaterial = spriteMat;
            var ambGo = new GameObject("Ambience");
            var amb = ambGo.AddComponent<Ambience>();
            amb.pixel = ArtGenerator.S("Center/pixel");
            amb.litMaterial = spriteMat;
            amb.glowMaterial = unlitMat;
            UIBuilder.EventSystem();

            // world
            var worldGo = new GameObject("World");
            var world = worldGo.AddComponent<World>();
            world.config = cfg;
            var grid = new GameObject("Grid");
            grid.transform.SetParent(worldGo.transform, false);
            grid.AddComponent<Grid>();
            var lr = grid.AddComponent<LevelRenderer>();
            lr.background = MakeTilemap(grid.transform, "Background", -20);
            lr.background.color = new Color(0.85f, 0.85f, 0.85f);
            lr.shade = MakeTilemap(grid.transform, "Shade", -15);
            lr.decor = MakeTilemap(grid.transform, "Decor", -10);
            lr.decor.color = new Color(0.55f, 0.55f, 0.62f);   // decor is dimmed so it never reads as a collectible
            lr.terrain = MakeTilemap(grid.transform, "Terrain", 0);
            lr.overlay = MakeTilemap(grid.transform, "Overlay", 1);
            world.levelRenderer = lr;
            var ents = new GameObject("Entities");
            ents.transform.SetParent(worldGo.transform, false);
            world.entityRoot = ents.transform;

            // fx
            var fxGo = new GameObject("Fx");
            var fx = fxGo.AddComponent<Fx>();
            fx.pixel = ArtGenerator.S("Center/pixel");
            fx.smokeFrames = ArtGenerator.Frames("Center/smoke", 4);
            fx.leafFrames = ArtGenerator.Frames("Center/leaf", 4);
            fx.explosionAnim = anims["explosion"];
            fx.font = font;
            fx.spriteMaterial = spriteMat;
            fx.glowMaterial = unlitMat;
            fx.cameraFollow = follow;

            // director
            var dirGo = new GameObject("GameDirector");
            var dir = dirGo.AddComponent<GameDirector>();
            var reader = dirGo.AddComponent<PlayerInputReader>();
            reader.actions = input;
            dir.config = cfg; dir.world = world; dir.cameraFollow = follow; dir.cam = cam; dir.input = reader;
            dir.sky = sky;
            dir.caveBackdrop = cave;
            dir.forestBackdrop = forest;
            // Glim, the tutorial's snow spirit (TutorialSpirit)
            dir.spiritFrames = new Sprite[6];
            for (int i = 0; i < 6; i++) dir.spiritFrames[i] = ArtGenerator.S("Sprites/Props/spirit_" + i);
            dir.spiritMaterial = unlitMat;
            dir.frozenIce = ArtGenerator.S("Sprites/Tutorial/frozen_ice");
            // the tutorial's picture boards (TutorialBoard)
            dir.tutorialBoards = new Sprite[ArtGenerator.TutorialBoards.Length];
            for (int i = 0; i < dir.tutorialBoards.Length; i++) dir.tutorialBoards[i] = ArtGenerator.S("Sprites/Tutorial/board_" + ArtGenerator.TutorialBoards[i]);

            // UI
            var gold = new Color(1f, 0.84f, 0.38f);
            // the in-game UI wears the title-screen look: quiet panels, strip buttons, serif texts
            UIBuilder.menuStyle = true;
            var canvas = UIBuilder.Canvas("GameCanvas", 10);
            var t = canvas.transform;
            var hudGo = UIBuilder.Node(t, "HUD");
            UIBuilder.Stretch(UIBuilder.Rect(hudGo));
            var hud = hudGo.AddComponent<HUD>();
            {
                // the quest in hand: its name and what to do next, under the clock (in the village, in the clock's place)
                var qp = UIBuilder.Panel(hudGo.transform, "Quest", new Vector2(1f, 1f), new Vector2(-16, -178), new Vector2(460, 104));
                var qmark = UIBuilder.Img(qp.transform, "Mark", ArtGenerator.S("UI/wp_goal"), Color.white, new Vector2(0f, 1f), new Vector2(34, -30), new Vector2(30, 30));
                qmark.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                hud.questTitle = UIBuilder.Label(qp.transform, "Name", "", 24, gold, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(58, -30), new Vector2(390, 48), true, FontStyle.Bold);      // (the box taller than the line: cut to fit, a line taller than its box shows nothing at all)
                hud.questTitle.rectTransform.pivot = new Vector2(0f, 0.5f);
                hud.questTitle.textWrappingMode = TMPro.TextWrappingModes.NoWrap; hud.questTitle.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                hud.questStep = UIBuilder.Label(qp.transform, "Step", "", 22, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(22, -52), new Vector2(420, 48));
                hud.questStep.rectTransform.pivot = new Vector2(0f, 1f);
                hud.questRoot = qp.rectTransform;
                qp.gameObject.SetActive(false);
            }
            {
                // where on its sheet each picture is drawn: for showing things large and centred (HUD.FitIcon)
                var frames = LoadOrCreate<IconFrames>(G + "Data/IconFrames.asset");
                if (ArtGenerator.Drawn.Count > 0)
                {
                    frames.sprites.Clear(); frames.frames.Clear();
                    foreach (var kv in ArtGenerator.Drawn)
                    {
                        if (!(kv.Key.StartsWith("Sprites/Items/") || kv.Key.StartsWith("UI/") || kv.Key.StartsWith("Sprites/NPC/ware") || kv.Key.StartsWith("Sprites/Props/"))) continue;
                        var sp = ArtGenerator.Find(kv.Key);
                        if (sp == null) continue;
                        frames.sprites.Add(sp); frames.frames.Add(kv.Value);
                    }
                    EditorUtility.SetDirty(frames);
                }
                hud.iconFrames = frames;
            }
            var vig = UIBuilder.Img(hudGo.transform, "DamageVignette", ArtGenerator.S("UI/vignette"), new Color(0.8f, 0f, 0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UIBuilder.Stretch(vig.rectTransform);
            hud.damageVignette = vig;
            var bar = UIBuilder.Panel(hudGo.transform, "TopLeft", new Vector2(0f, 1f), new Vector2(16, -8), new Vector2(490, 104));
            TMPro.TMP_Text Stat(string name, string icon, float x, out Image img)
            {
                img = UIBuilder.Img(bar.transform, name + "Icon", ArtGenerator.S(icon), Color.white, new Vector2(0f, 0.5f), new Vector2(x, 9), new Vector2(48, 48));
                img.rectTransform.pivot = new Vector2(0f, 0.5f);
                var tx = UIBuilder.Label(bar.transform, name, "0", 40, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(x + 56, 9), new Vector2(120, 60), true, FontStyle.Bold);
                tx.rectTransform.pivot = new Vector2(0f, 0.5f);
                return tx;
            }
            hud.healthText = Stat("Health", "UI/icon_heart", 20, out hud.heartIcon);
            // health (current/limit) and gold only: bombs and ropes are counted on the gear slot below
            hud.healthText.rectTransform.sizeDelta = new Vector2(150, 60);
            hud.goldText = Stat("Gold", "UI/icon_gold", 240, out hud.goldIcon);
            hud.goldSprite = ArtGenerator.S("UI/icon_gold"); hud.emberSprite = ArtGenerator.S("UI/icon_ember");
            hud.goldText.color = gold;
            hud.goldText.rectTransform.sizeDelta = new Vector2(180, 60);
            // the village's second money, beside the embers: only shown there, where the frame is wider (HUD.VillageFrameWidth)
            hud.sparkText = Stat("Spark", "UI/icon_spark", 480, out hud.sparkIcon);
            hud.sparkText.color = new Color(1f, 0.92f, 0.55f);
            hud.sparkText.rectTransform.sizeDelta = new Vector2(140, 60);
            hud.sparkText.gameObject.SetActive(false); hud.sparkIcon.gameObject.SetActive(false);
            // dash energy: one plain bar along the bottom of that panel, under the health and the gold (which sit a
            // little above the middle to leave it room)
            {
                const float ew = 440f;
                var eBack = UIBuilder.Img(bar.transform, "EnergyBack", ArtGenerator.S("Center/pixel"), new Color(0.2f, 0.23f, 0.32f, 1f), new Vector2(0f, 0f), new Vector2(23, 13), new Vector2(ew + 4, 10));
                eBack.rectTransform.pivot = new Vector2(0f, 0f);
                hud.energyFill = UIBuilder.Img(eBack.transform, "Fill", ArtGenerator.S("Center/pixel"), new Color(0.45f, 0.9f, 1f), new Vector2(0f, 0.5f), new Vector2(2, 0), new Vector2(ew, 6));
                hud.energyFill.rectTransform.pivot = new Vector2(0f, 0.5f);
                hud.energyFillWidth = ew;
            }
            hud.upgradesText = UIBuilder.Label(hudGo.transform, "Upgrades", "", 24, new Color(0.7f, 1f, 0.75f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(28, -108), new Vector2(900, 40));
            hud.upgradesText.rectTransform.pivot = new Vector2(0f, 1f);
            hud.upgradesText.rectTransform.anchoredPosition = new Vector2(28, -226);

            // Item in hand: just the icon with its count in the corner, the button that changes it on top and the
            // button that uses it underneath. Its name pops up over the player when it is switched.
            var gearBox = UIBuilder.Node(hudGo.transform, "Gear");
            UIBuilder.Place(UIBuilder.Rect(gearBox), new Vector2(0f, 1f), new Vector2(24, -120), new Vector2(104, 172));
            var gframe = UIBuilder.Img(gearBox.transform, "IconFrame", UIBuilder.Slot, new Color(1f, 0.8f, 0.35f), new Vector2(0.5f, 1f), new Vector2(0, -34), new Vector2(104, 104), true);
            hud.equipIcon = UIBuilder.Img(gframe.transform, "Icon", ArtGenerator.S("UI/icon_bomb"), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(76, 76));
            hud.equipName = null;
            hud.equipAmmo = UIBuilder.Label(gframe.transform, "Ammo", "4", 30, Color.white, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-12, 8), new Vector2(90, 36), true, FontStyle.Bold);
            // arrows either side of the button say "this one switches"
            UIBuilder.Label(gearBox.transform, "ChangeKey", "\u25C4 [gear] \u25BA", 22, new Color(1f, 0.84f, 0.38f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(150, 32), false);
            UIBuilder.Label(gearBox.transform, "UseKey", "[use]", 24, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(104, 32), false);
            // boss health bar (top centre, only during a boss fight)
            // no frame: just the boss's name and its health bar
            var bossBar = UIBuilder.Node(hudGo.transform, "BossBar");
            UIBuilder.Place(UIBuilder.Rect(bossBar), new Vector2(0.5f, 1f), new Vector2(0, -112), new Vector2(600, 76));
            hud.bossRoot = bossBar.gameObject;
            hud.bossName = UIBuilder.Label(bossBar.transform, "Name", "", 24, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -8), new Vector2(560, 28), true, FontStyle.Bold);
            var bossBack = UIBuilder.Img(bossBar.transform, "Back", UIBuilder.buttonSprite, new Color(0.12f, 0.08f, 0.1f), new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(544, 22), true);
            hud.bossFill = UIBuilder.Img(bossBack.transform, "Fill", ArtGenerator.S("Center/pixel"), new Color(0.86f, 0.2f, 0.24f), new Vector2(0f, 0.5f), new Vector2(6, 0), new Vector2(532, 12));
            hud.bossFillWidth = 532f;
            bossBar.gameObject.SetActive(false);
            // equipment being worn: a row of small icons next to it
            hud.wornIcons = new Image[5];
            for (int wi = 0; wi < hud.wornIcons.Length; wi++)
            {
                hud.wornIcons[wi] = UIBuilder.Img(hudGo.transform, "Worn" + wi, null, Color.white, new Vector2(0f, 1f), new Vector2(144 + wi * 54, -146), new Vector2(46, 46));
                hud.wornIcons[wi].enabled = false;
            }

            // Rows are placed by their vertical centre (pivot y = 0.5) so everything stays inside the frame.
            var tr = UIBuilder.Panel(hudGo.transform, "TopRight", new Vector2(1f, 1f), new Vector2(-16, -16), new Vector2(460, 150));
            var rowPivot = new Vector2(1f, 0.5f);
            hud.stageText = UIBuilder.Label(tr.transform, "Stage", "1-1", 28, gold, TextAnchor.MiddleRight, new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            UIBuilder.Place(hud.stageText.rectTransform, new Vector2(1f, 1f), new Vector2(-28, -38), new Vector2(404, 36), rowPivot);
            // a long area name shrinks to stay on its one line inside the frame instead of wrapping over the clock
            hud.stageText.enableAutoSizing = true; hud.stageText.fontSizeMin = 14; hud.stageText.fontSizeMax = 28;
            hud.stageText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            var clock = UIBuilder.Img(tr.transform, "Clock", ArtGenerator.S("UI/icon_clock"), Color.white, new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            UIBuilder.Place(clock.rectTransform, new Vector2(1f, 1f), new Vector2(-178, -80), new Vector2(34, 34), rowPivot);
            hud.timeText = UIBuilder.Label(tr.transform, "Time", "00:00.0", 36, Color.white, TextAnchor.MiddleRight, new Vector2(1f, 1f), Vector2.zero, Vector2.zero, true, FontStyle.Bold);
            UIBuilder.Place(hud.timeText.rectTransform, new Vector2(1f, 1f), new Vector2(-28, -80), new Vector2(140, 44), rowPivot);
            hud.corners = new[] { bar.gameObject, gearBox, tr.gameObject };
            hud.totalTimeText = UIBuilder.Label(tr.transform, "Total", "", 20, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleRight, new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            UIBuilder.Place(hud.totalTimeText.rectTransform, new Vector2(1f, 1f), new Vector2(-28, -116), new Vector2(404, 26), rowPivot);

            // Waypoint marker (Compass upgrade): full-screen layer, marker positioned at runtime.
            var comp = UIBuilder.Node(hudGo.transform, "Waypoint");
            UIBuilder.Stretch(UIBuilder.Rect(comp));
            hud.wpGroup = comp.AddComponent<CanvasGroup>();
            hud.wpGroup.blocksRaycasts = false; hud.wpGroup.interactable = false;
            var mk = UIBuilder.Node(comp.transform, "Marker");
            UIBuilder.Place(UIBuilder.Rect(mk), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72, 72));
            hud.wpMarker = (RectTransform)mk.transform;
            var c0 = new Vector2(0.5f, 0.5f);
            hud.wpPing = UIBuilder.Img(mk.transform, "Ping", ArtGenerator.S("UI/wp_ping"), Color.white, c0, Vector2.zero, new Vector2(76, 76));
            hud.wpTail = UIBuilder.Img(mk.transform, "Tail", ArtGenerator.S("UI/wp_tail"), Color.white, c0, new Vector2(0, -43), new Vector2(18, 18));
            UIBuilder.Img(mk.transform, "Fill", ArtGenerator.S("UI/wp_fill"), new Color(0.06f, 0.08f, 0.11f, 0.82f), c0, Vector2.zero, new Vector2(72, 72));
            hud.wpRing = UIBuilder.Img(mk.transform, "Ring", ArtGenerator.S("UI/wp_ring"), Color.white, c0, Vector2.zero, new Vector2(72, 72));
            hud.wpExitIcon = ArtGenerator.S("UI/wp_exit");
            hud.wpGoalIcon = ArtGenerator.S("UI/wp_goal");
            hud.wpIcon = UIBuilder.Img(mk.transform, "Icon", hud.wpExitIcon, Color.white, c0, new Vector2(0, 1), new Vector2(38, 38));
            var piv = UIBuilder.Node(mk.transform, "ArrowPivot");
            UIBuilder.Place(UIBuilder.Rect(piv), c0, Vector2.zero, Vector2.zero);
            hud.wpArrowPivot = (RectTransform)piv.transform;
            hud.wpChevron = UIBuilder.Img(piv.transform, "Chevron", ArtGenerator.S("UI/wp_chevron"), Color.white, c0, new Vector2(54, 0), new Vector2(28, 28));
            hud.compassText = UIBuilder.Label(mk.transform, "Dist", "", 22, Color.white, TextAnchor.MiddleCenter, c0, new Vector2(0, -68), new Vector2(160, 28), true, FontStyle.Bold);
            hud.compassRoot = comp;

            // What the thing in front of the player offers, says or reads - three places, so none of it is lost in
            // one grey line at the bottom (HUD.SplitPrompt takes the prompt apart):
            // 1. what to press: a small tag at the right edge of the screen
            {
                var tag = UIBuilder.Node(hudGo.transform, "PromptTag");
                var trt = UIBuilder.Rect(tag);
                UIBuilder.Place(trt, new Vector2(1f, 0.36f), new Vector2(-18, 0), new Vector2(420, 58), new Vector2(1f, 0.5f));
                var back = UIBuilder.Img(tag.transform, "Back", ArtGenerator.S("UI/tag_fade"), new Color(0.05f, 0.06f, 0.11f, 0.94f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UIBuilder.Stretch(back.rectTransform);
                var edge = UIBuilder.Img(tag.transform, "Edge", ArtGenerator.S("Center/pixel"), gold, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5, 0));
                edge.rectTransform.anchorMin = new Vector2(0f, 0f); edge.rectTransform.anchorMax = new Vector2(0f, 1f); edge.rectTransform.pivot = new Vector2(0f, 0.5f);
                edge.rectTransform.sizeDelta = new Vector2(5, 0);
                // (its box is as tall as a one-line tag and the words sit in the middle of it: level with the strip, not low in it)
                hud.tagText = UIBuilder.Label(tag.transform, "Text", "", 27, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(24, 0), new Vector2(1200, 58), true, FontStyle.Bold);
                hud.tagText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                hud.tagSub = UIBuilder.Label(tag.transform, "Sub", "", 21, new Color(1f, 0.92f, 0.7f, 0.9f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(24, -56), new Vector2(1200, 30));
                hud.tagSub.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                hud.tagRoot = trt;
                tag.SetActive(false);
            }
            // 2. somebody speaking: a box with their name on a plate
            {
                var talk = UIBuilder.Panel(hudGo.transform, "Talk", new Vector2(0.5f, 0f), new Vector2(0, 54), new Vector2(1180, 150));
                var plate = UIBuilder.Img(talk.transform, "NamePlate", ArtGenerator.S("Center/pixel"), new Color(0.72f, 0.5f, 0.16f), new Vector2(0f, 1f), new Vector2(34, 0), new Vector2(300, 46));
                plate.rectTransform.pivot = new Vector2(0f, 0.5f);
                var inner = UIBuilder.Img(plate.transform, "Inner", ArtGenerator.S("Center/pixel"), new Color(0.09f, 0.08f, 0.15f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UIBuilder.Stretch(inner.rectTransform, 3f);
                hud.talkName = UIBuilder.Label(plate.transform, "Name", "", 27, gold, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(22, 0), new Vector2(900, 40), true, FontStyle.Bold);
                hud.talkName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                hud.talkText = UIBuilder.Label(talk.transform, "Text", "", 31, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(44, -46), new Vector2(1092, 260));
                var more = UIBuilder.Label(talk.transform, "More", "[enter]", 24, gold, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-26, 14), new Vector2(160, 36));
                more.rectTransform.pivot = new Vector2(1f, 0f);
                hud.talkMore = more.gameObject;
                more.gameObject.SetActive(false);
                hud.talkPlate = plate.rectTransform;
                hud.talkRoot = talk.rectTransform;
                talk.gameObject.SetActive(false);
            }
            // 3. a sign being read: a pale card with dark writing - nothing else on the screen looks like it
            {
                var note = UIBuilder.Img(hudGo.transform, "Note", ArtGenerator.S("Center/pixel"), new Color(0.36f, 0.23f, 0.1f), new Vector2(0.5f, 0f), new Vector2(0, 54), new Vector2(1120, 120));
                var paper = UIBuilder.Img(note.transform, "Paper", ArtGenerator.S("Center/pixel"), new Color(0.97f, 0.91f, 0.74f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UIBuilder.Stretch(paper.rectTransform, 5f);
                var noteRule = UIBuilder.Img(note.transform, "Rule", ArtGenerator.S("Center/pixel"), new Color(0.72f, 0.5f, 0.16f), new Vector2(0.5f, 1f), new Vector2(0, -5), new Vector2(0, 6));
                noteRule.rectTransform.anchorMin = new Vector2(0f, 1f); noteRule.rectTransform.anchorMax = new Vector2(1f, 1f); noteRule.rectTransform.sizeDelta = new Vector2(-10, 6);
                hud.noteText = UIBuilder.Label(note.transform, "Text", "", 29, new Color(0.2f, 0.13f, 0.08f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -3), new Vector2(1040, 300), false);
                // (which button puts the card away: the one that opened it)
                var noteHint = UIBuilder.Label(note.transform, "Close", "[enter]", 20, new Color(0.2f, 0.13f, 0.08f, 0.85f), TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-14, 10), new Vector2(120, 30), false);
                noteHint.rectTransform.pivot = new Vector2(1f, 0f);
                hud.noteRoot = note.rectTransform;
                note.gameObject.SetActive(false);
            }
            // A thing picked up for the first time: a card across the upper part of the screen - its picture, its name,
            // how many, what it is. (Not on top of the player, who stays free to move while it is up.)
            {
                var itemCard = UIBuilder.Img(hudGo.transform, "ItemCard", ArtGenerator.S("Center/pixel"), new Color(0.03f, 0.04f, 0.07f, 0.84f), new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(980, 210));      // (above the middle of the screen: the player stands in the middle and must not be hidden)
                foreach (float cardEdge in new[] { 0f, 1f })
                {
                    var cardLine = UIBuilder.Img(itemCard.transform, cardEdge > 0f ? "Top" : "Bottom", ArtGenerator.S("Center/pixel"), new Color(1f, 1f, 1f, 0.3f), new Vector2(0.5f, cardEdge), new Vector2(0, cardEdge > 0f ? -8 : 8), new Vector2(0, 2));
                    cardLine.rectTransform.anchorMin = new Vector2(0f, cardEdge); cardLine.rectTransform.anchorMax = new Vector2(1f, cardEdge); cardLine.rectTransform.sizeDelta = new Vector2(-28, 2);
                }
                hud.cardIcon = UIBuilder.Img(itemCard.transform, "Icon", null, Color.white, new Vector2(0f, 0.5f), new Vector2(112, 0), new Vector2(128, 128));
                hud.cardIcon.rectTransform.pivot = new Vector2(0.5f, 0.5f); hud.cardIcon.preserveAspect = true;
                hud.cardName = UIBuilder.Label(itemCard.transform, "Name", "", 38, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 0.5f), new Vector2(220, 70), new Vector2(720, 48), true, FontStyle.BoldAndItalic);
                hud.cardName.rectTransform.pivot = new Vector2(0f, 1f);
                hud.cardName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                var countChip = UIBuilder.Img(itemCard.transform, "Count", ArtGenerator.S("Center/pixel"), new Color(0f, 0f, 0f, 0.6f), new Vector2(0f, 0.5f), new Vector2(222, 16), new Vector2(64, 32));
                countChip.rectTransform.pivot = new Vector2(0f, 1f);
                hud.cardCount = UIBuilder.Label(countChip.transform, "Text", "", 24, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 32), false, FontStyle.Bold);
                hud.cardText = UIBuilder.Label(itemCard.transform, "Text", "", 25, new Color(1f, 1f, 1f, 0.93f), TextAnchor.UpperLeft, new Vector2(0f, 0.5f), new Vector2(220, -26), new Vector2(720, 120), true, FontStyle.Italic);
                hud.cardText.rectTransform.pivot = new Vector2(0f, 1f);
                var cardGo = UIBuilder.Label(itemCard.transform, "Go", "[jump]  continue", 22, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-30, 18), new Vector2(360, 34));
                cardGo.rectTransform.pivot = new Vector2(1f, 0f);
                hud.cardHint = cardGo.gameObject;
                cardGo.gameObject.SetActive(false);
                hud.cardRoot = itemCard.rectTransform;
                itemCard.gameObject.SetActive(false);
            }
            // Things picked up again: a short list at the left cardEdge - picture, name, how many - each cardLine for a few seconds
            {
                const int rows = 7;
                hud.feedRows = new RectTransform[rows]; hud.feedIcons = new Image[rows];
                hud.feedNames = new TMPro.TMP_Text[rows]; hud.feedAmounts = new TMPro.TMP_Text[rows];
                for (int i = 0; i < rows; i++)
                {
                    var gainRow = UIBuilder.Img(hudGo.transform, "Gained" + i, ArtGenerator.S("UI/tag_fade"), new Color(0.05f, 0.06f, 0.11f, 0.86f), new Vector2(0f, 0.5f), new Vector2(18, 90 - i * 52), new Vector2(420, 46));
                    gainRow.rectTransform.pivot = new Vector2(0f, 0.5f);
                    gainRow.gameObject.AddComponent<CanvasGroup>();
                    var gainLine = UIBuilder.Img(gainRow.transform, "Line", ArtGenerator.S("UI/tag_fade"), new Color(1f, 1f, 1f, 0.35f), new Vector2(0f, 0f), Vector2.zero, new Vector2(360, 2));
                    gainLine.rectTransform.pivot = new Vector2(0f, 0f);
                    hud.feedIcons[i] = UIBuilder.Img(gainRow.transform, "Icon", null, Color.white, new Vector2(0f, 0.5f), new Vector2(30, 0), new Vector2(36, 36));
                    hud.feedIcons[i].rectTransform.pivot = new Vector2(0.5f, 0.5f); hud.feedIcons[i].preserveAspect = true;
                    hud.feedNames[i] = UIBuilder.Label(gainRow.transform, "Name", "", 24, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(60, 0), new Vector2(220, 40));
                    hud.feedNames[i].textWrappingMode = TMPro.TextWrappingModes.NoWrap; hud.feedNames[i].overflowMode = TMPro.TextOverflowModes.Ellipsis;
                    hud.feedAmounts[i] = UIBuilder.Label(gainRow.transform, "Amount", "", 24, new Color(0.75f, 1f, 0.6f), TextAnchor.MiddleRight, new Vector2(0f, 0.5f), new Vector2(350, 0), new Vector2(90, 40), true, FontStyle.Bold);
                    hud.feedAmounts[i].rectTransform.pivot = new Vector2(1f, 0.5f);
                    hud.feedRows[i] = gainRow.rectTransform;
                    gainRow.gameObject.SetActive(false);
                }
            }

            var banner = UIBuilder.Node(hudGo.transform, "Banner");
            UIBuilder.Place(UIBuilder.Rect(banner), new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(1600, 160));
            hud.bannerGroup = banner.AddComponent<CanvasGroup>();
            hud.bannerTitle = UIBuilder.Label(banner.transform, "Title", "", 58, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(1600, 80), true, FontStyle.Bold);
            hud.bannerSub = UIBuilder.Label(banner.transform, "Sub", "", 30, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -128), new Vector2(1600, 50));

            // area introduction card (start of every level)
            var intro = UIBuilder.Node(hudGo.transform, "AreaIntro");
            UIBuilder.Place(UIBuilder.Rect(intro), new Vector2(0.5f, 1f), new Vector2(0, -210), new Vector2(1600, 220));
            hud.introGroup = intro.AddComponent<CanvasGroup>();
            hud.introGroup.alpha = 0f; hud.introGroup.blocksRaycasts = false; hud.introGroup.interactable = false;
            hud.introName = UIBuilder.Label(intro.transform, "Name", "", 88, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(1600, 110), true, FontStyle.Bold);
            hud.introName.fontSharedMaterial = UIBuilder.matTitle;
            var rule = UIBuilder.Img(intro.transform, "Rule", ArtGenerator.S("Center/pixel"), new Color(1f, 0.84f, 0.38f, 0.9f), new Vector2(0.5f, 1f), new Vector2(0, -138), new Vector2(560, 4), false);
            rule.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            hud.introRule = rule.rectTransform;
            var gem = UIBuilder.Img(intro.transform, "Gem", ArtGenerator.S("Center/pixel"), new Color(1f, 0.9f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, -138), new Vector2(16, 16), false);
            gem.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            hud.introGem = gem.rectTransform;
            hud.introRuleWidth = 560f;

            var msg = UIBuilder.Node(hudGo.transform, "Message");
            UIBuilder.Place(UIBuilder.Rect(msg), new Vector2(0.5f, 0f), new Vector2(0, 230), new Vector2(1600, 60));
            hud.messageGroup = msg.AddComponent<CanvasGroup>();
            hud.messageText = UIBuilder.Label(msg.transform, "Text", "", 30, new Color(1f, 0.92f, 0.6f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 60));

            var hurt = UIBuilder.Node(hudGo.transform, "Hurt");
            UIBuilder.Place(UIBuilder.Rect(hurt), new Vector2(0.5f, 0f), new Vector2(0, 160), new Vector2(1200, 60));
            hud.hurtGroup = hurt.AddComponent<CanvasGroup>();
            hud.hurtText = UIBuilder.Label(hurt.transform, "Text", "", 32, new Color(1f, 0.4f, 0.4f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 60), true, FontStyle.Bold);
            dir.hud = hud;

            // gear wheel (hold R1 / D)
            var wheelGo = UIBuilder.Node(t, "GearWheel");
            UIBuilder.Stretch(UIBuilder.Rect(wheelGo));
            var wheel = wheelGo.AddComponent<EquipmentWheel>();
            var wroot = UIBuilder.Img(wheelGo.transform, "Root", null, new Color(0f, 0f, 0f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UIBuilder.Stretch(wroot.rectTransform);
            wheel.root = wroot.gameObject;
            // Compact: no panel, no title, no description. A row of slots over the dimmed game, arrows either side
            // of the chosen one, its name underneath and one small line saying how to move.
            var row = UIBuilder.Node(wroot.transform, "Row");
            UIBuilder.Place(UIBuilder.Rect(row), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(900, 130));
            wheel.row = (RectTransform)row.transform;
            { var motion = PopupMotion.On(wroot.gameObject, wheel.row); motion.fadeTime = 0.14f; motion.bodyTime = 0.22f; motion.bodyRise = 14f; motion.bodyStartScale = 0.96f; }
            var slot = UIBuilder.Img(row.transform, "SlotTemplate", UIBuilder.Slot, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112, 112), true);
            UIBuilder.Img(slot.transform, "Icon", ArtGenerator.S("UI/icon_bomb"), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(80, 80));
            UIBuilder.Label(slot.transform, "Ammo", "4", 28, Color.white, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-12, 8), new Vector2(90, 34), true, FontStyle.Bold);
            wheel.slotTemplate = slot.gameObject;
            var arrowL = UIBuilder.Label(row.transform, "ArrowLeft", "\u25C4", 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 40), true);
            var arrowR = UIBuilder.Label(row.transform, "ArrowRight", "\u25BA", 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 40), true);
            wheel.arrowLeft = arrowL.rectTransform; wheel.arrowRight = arrowR.rectTransform;
            wheel.spacing = 132f;
            wheel.nameText = UIBuilder.Label(wroot.transform, "Name", "", 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(1200, 56), true, FontStyle.Bold);
            wheel.descText = null;
            wheel.hintText = UIBuilder.Label(wroot.transform, "Hint", "", 22, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -116), new Vector2(600, 34), true);
            wheel.input = reader;
            wheel.director = dir;
            dir.gearWheel = wheel;

            // equipment screen (Tab / Select)
            var invGo = UIBuilder.Node(t, "Inventory");
            UIBuilder.Stretch(UIBuilder.Rect(invGo));
            var inv = invGo.AddComponent<InventoryScreen>();
            var iroot = UIBuilder.Img(invGo.transform, "Root", null, new Color(0f, 0f, 0f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UIBuilder.Stretch(iroot.rectTransform);
            inv.root = iroot.gameObject;
            var ipanel = UIBuilder.Panel(iroot.transform, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1040, 880));
            PopupMotion.On(iroot.gameObject, ipanel.rectTransform);
            // the tabs across the top: what is worn, what is used, what is kept for good
            string[] tabNames = { "Wear", "Items", "Key items" };
            inv.tabLabels = new TMPro.TMP_Text[3]; inv.tabFrames = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var tf = UIBuilder.Img(ipanel.transform, "Tab" + i, UIBuilder.Slot, Color.white, new Vector2(0.5f, 1f), new Vector2((i - 1) * 270, -48), new Vector2(250, 56), true);
                inv.tabFrames[i] = tf;
                inv.tabLabels[i] = UIBuilder.Label(tf.transform, "Label", tabNames[i], 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 44), true, FontStyle.Bold);
            }
            var islots = UIBuilder.Node(ipanel.transform, "Slots");
            UIBuilder.Place(UIBuilder.Rect(islots), new Vector2(0.5f, 1f), new Vector2(0, -212), new Vector2(900, 10), new Vector2(0.5f, 0.5f));
            inv.slotRow = (RectTransform)islots.transform;
            inv.bagLabel = UIBuilder.Label(ipanel.transform, "BagLabel", "In the bag", 20, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -324), new Vector2(600, 28), false);
            inv.pouchIcon = ArtGenerator.S("UI/icon_pouch");
            inv.bookIcon = ArtGenerator.S("UI/icon_book");
            inv.ocarinaIcon = ArtGenerator.S("Sprites/Village/ocarina");
            inv.dollsIcon = ArtGenerator.S("Sprites/Village/dolls");
            inv.mailIcon = ArtGenerator.S("Sprites/Village/mail");
            var igrid = UIBuilder.Node(ipanel.transform, "Grid");
            UIBuilder.Place(UIBuilder.Rect(igrid), new Vector2(0.5f, 1f), new Vector2(0, -412), new Vector2(900, 10), new Vector2(0.5f, 0.5f));
            inv.grid = (RectTransform)igrid.transform;
            var cell = UIBuilder.Img(igrid.transform, "CellTemplate", UIBuilder.Slot, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104), true);
            UIBuilder.Img(cell.transform, "Icon", ArtGenerator.S("Sprites/Items/springboots"), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(76, 76));
            UIBuilder.Label(cell.transform, "Slot", "Feet", 18, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, -26), new Vector2(150, 24), false);
            var wornMark = UIBuilder.Img(cell.transform, "Worn", UIBuilder.buttonSprite, new Color(1f, 0.82f, 0.3f), new Vector2(1f, 1f), new Vector2(-8, -8), new Vector2(22, 22), true);
            inv.cellTemplate = cell.gameObject;
            inv.emptyText = UIBuilder.Label(ipanel.transform, "Empty", "Nothing to wear yet. Shops sell boots, coats and charms.", 26, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(900, 60));
            inv.nameText = UIBuilder.Label(ipanel.transform, "Name", "", 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(940, 44), true, FontStyle.Bold);
            inv.descText = UIBuilder.Label(ipanel.transform, "Desc", "", 24, new Color(1f, 1f, 1f, 0.85f), TextAnchor.UpperCenter, new Vector2(0.5f, 0f), new Vector2(0, 86), new Vector2(940, 60));
            inv.hintText = UIBuilder.Label(ipanel.transform, "Hint", "", 22, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(960, 34), false);
            inv.input = reader;
            inv.director = dir;
            dir.inventory = inv;

            // the Field Guide (read from the bag's KEY ITEMS): the list of pages on the left, the page on the right
            {
                var cxGo = UIBuilder.Node(t, "Codex");
                UIBuilder.Stretch(UIBuilder.Rect(cxGo));
                var cx = cxGo.AddComponent<CodexScreen>();
                var cxRoot = UIBuilder.Img(cxGo.transform, "Root", null, new Color(0f, 0f, 0f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UIBuilder.Stretch(cxRoot.rectTransform);
                cx.root = cxRoot.gameObject;
                var cxPanel = UIBuilder.Panel(cxRoot.transform, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1560, 900));
                PopupMotion.On(cxRoot.gameObject, cxPanel.rectTransform);
                // the head of the page, one line: CLOSE at the left, the title in the middle, the count at the right - all on
                // one middle line 57 below the top, and the page under it from 120 down (the title clear of the picture)
                cx.title = UIBuilder.Label(cxPanel.transform, "Title", "Field Guide", 50, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -22), new Vector2(900, 70), true, FontStyle.Bold);
                var listBack = UIBuilder.Img(cxPanel.transform, "List", ArtGenerator.S("Center/pixel"), new Color(0f, 0f, 0f, 0.28f), new Vector2(0f, 1f), new Vector2(48, -120), new Vector2(470, 690));
                listBack.rectTransform.pivot = new Vector2(0f, 1f);
                var mark = UIBuilder.Img(listBack.transform, "Marker", ArtGenerator.S("UI/tag_fade"), new Color(0.72f, 0.5f, 0.16f, 0.75f), new Vector2(0f, 1f), new Vector2(0, -26), new Vector2(470, 44));
                mark.rectTransform.pivot = new Vector2(0f, 0.5f);
                cx.marker = mark.rectTransform;
                const int lines = 15;
                cx.rows = new TMPro.TMP_Text[lines];
                for (int i = 0; i < lines; i++)
                {
                    cx.rows[i] = UIBuilder.Label(listBack.transform, "Row" + i, "", 25, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(20, -26 - i * 45), new Vector2(440, 40));
                    cx.rows[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                    cx.rows[i].textWrappingMode = TMPro.TextWrappingModes.NoWrap; cx.rows[i].overflowMode = TMPro.TextOverflowModes.Ellipsis;
                }
                var frame = UIBuilder.Img(cxPanel.transform, "PictureFrame", ArtGenerator.S("Center/pixel"), new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, 1f), new Vector2(560, -120), new Vector2(230, 230));
                frame.rectTransform.pivot = new Vector2(0f, 1f);
                cx.picture = UIBuilder.Img(frame.transform, "Picture", null, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160, 160));
                cx.pictureBox = 200f;
                cx.sky = UIBuilder.Img(frame.transform, "Sky", ArtGenerator.S("Sky/gradient"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230, 230));
                cx.sky.transform.SetAsFirstSibling();
                {
                    // a place has no creature to show: a little view of it instead, four tiles by three, of its own stone
                    const int sceneCols = 4, sceneRows = 4; const float sceneCell = 57.5f;      // (the whole frame: every page stands in front of its place's wall)
                    cx.sceneColumns = sceneCols;
                    cx.sceneCells = new Image[sceneCols * sceneRows];
                    for (int i = 0; i < sceneCols * sceneRows; i++)
                    {
                        var c = UIBuilder.Img(frame.transform, "Scene" + i, null, Color.white, new Vector2(0.5f, 0.5f),
                            new Vector2((i % sceneCols - (sceneCols - 1) * 0.5f) * sceneCell, ((sceneRows - 1) * 0.5f - i / sceneCols) * sceneCell), new Vector2(sceneCell, sceneCell));
                        c.enabled = false;
                        cx.sceneCells[i] = c;
                    }
                    cx.picture.transform.SetAsLastSibling();
                    cx.overlay = UIBuilder.Img(frame.transform, "Overlay", null, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
                    cx.overlay.enabled = false;
                    var keys = new List<string>(); var pics = new List<Sprite>();
                    void Pic(string key) { if (keys.Contains(key)) return; var sp = ArtGenerator.Find(key); if (sp != null) { keys.Add(key); pics.Add(sp); } }
                    foreach (var setName in new HashSet<string>(Codex.TileSets.Values))
                    {
                        for (int b = 0; b < 4; b++) Pic("Tiles/" + setName + "/bg_" + b);
                        Pic("Tiles/" + setName + "/dirt_01_0");
                    }
                    foreach (var pg in Codex.Pages) if (!string.IsNullOrEmpty(pg.art) && !pg.art.StartsWith("scene:")) foreach (var part in pg.art.Split('+')) Pic(part);
                    cx.artKeys = keys.ToArray(); cx.artSprites = pics.ToArray();
                }
                cx.sectionText = UIBuilder.Label(cxPanel.transform, "Section", "", 24, gold, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(826, -132), new Vector2(680, 34), true, FontStyle.Bold);
                cx.sectionText.rectTransform.pivot = new Vector2(0f, 1f);
                cx.nameText = UIBuilder.Label(cxPanel.transform, "Name", "", 50, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(826, -170), new Vector2(680, 70), true, FontStyle.Bold);
                cx.nameText.rectTransform.pivot = new Vector2(0f, 1f);
                cx.nameText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                cx.killsText = UIBuilder.Label(cxPanel.transform, "Kills", "", 26, new Color(0.75f, 1f, 0.6f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(826, -248), new Vector2(680, 36), true, FontStyle.Bold);
                cx.killsText.rectTransform.pivot = new Vector2(0f, 1f);
                cx.bodyText = UIBuilder.Label(cxPanel.transform, "Body", "", 28, new Color(1f, 1f, 1f, 0.92f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(560, -384), new Vector2(950, 430));
                cx.bodyText.rectTransform.pivot = new Vector2(0f, 1f);
                cx.countText = UIBuilder.Label(cxPanel.transform, "Count", "", 22, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-52, -42), new Vector2(360, 30));
                UIBuilder.Label(cxPanel.transform, "Hint", "[up] [down] turn the pages   ·   [left] [right] next place   ·   [pause] close", 22, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 36), new Vector2(1400, 34));
                cx.closeLabel = UIBuilder.Label(cxPanel.transform, "Close", "Close", 24, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(52, -57), new Vector2(140, 36), true, FontStyle.Bold);
                cx.closeLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
                cx.input = reader; cx.director = dir;
                dir.codex = cx;
                cxRoot.gameObject.SetActive(false);
            }

            // the Blue Ocarina, played (from the bag's KEY ITEMS): a staff the notes are written on, eight holes under it
            {
                var ocGo = UIBuilder.Node(t, "Ocarina");
                UIBuilder.Stretch(UIBuilder.Rect(ocGo));
                var oc = ocGo.AddComponent<OcarinaScreen>();
                var ocRoot = UIBuilder.Img(ocGo.transform, "Root", null, new Color(0f, 0f, 0f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UIBuilder.Stretch(ocRoot.rectTransform);
                oc.root = ocRoot.gameObject;
                var ocPanel = UIBuilder.Panel(ocRoot.transform, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1120, 600));
                PopupMotion.On(ocRoot.gameObject, ocPanel.rectTransform);
                oc.title = UIBuilder.Label(ocPanel.transform, "Title", "Blue Ocarina", 46, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -34), new Vector2(800, 64), true, FontStyle.Bold);
                var ocPic = UIBuilder.Img(ocPanel.transform, "Picture", ArtGenerator.S("Sprites/Village/ocarina"), Color.white, new Vector2(0f, 1f), new Vector2(120, -26), new Vector2(110, 80));      // (level with the title: both centred 66 below the top)
                ocPic.preserveAspect = true;
                oc.picture = ocPic;
                // the staff: five lines, the notes scroll along it from the right
                const float gap = 16f;
                var staffBack = UIBuilder.Img(ocPanel.transform, "Staff", null, new Color(0f, 0f, 0f, 0f), new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(940, 190));
                staffBack.gameObject.AddComponent<RectMask2D>();
                for (int k = -2; k <= 2; k++)
                    UIBuilder.Img(staffBack.transform, "Line" + (k + 2), ArtGenerator.S("Center/pixel"), new Color(1f, 1f, 1f, 0.32f), new Vector2(0.5f, 0.5f), new Vector2(0, k * gap), new Vector2(940, 2));
                UIBuilder.Img(staffBack.transform, "Pen", ArtGenerator.S("Center/pixel"), new Color(1f, 0.86f, 0.5f, 0.35f), new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(2, gap * 7f));
                oc.staff = staffBack.rectTransform;
                oc.lineGap = gap;
                oc.noteSprite = ArtGenerator.S("UI/note_head");
                var sharp = UIBuilder.Label(staffBack.transform, "Sharp", "#", 24, new Color(1f, 0.86f, 0.5f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 30), false, FontStyle.Bold);
                sharp.gameObject.SetActive(false);
                oc.sharpTemplate = sharp;
                // the eight holes
                oc.holes = new Image[8]; oc.holeNames = new TMPro.TMP_Text[8]; oc.holeKeys = new TMPro.TMP_Text[8]; oc.faceDots = new Image[16];
                for (int i = 0; i < 8; i++)
                {
                    float x = (i - 3.5f) * 118f;
                    var hole = UIBuilder.Img(ocPanel.transform, "Hole" + i, ArtGenerator.S("UI/ocarina_hole"), new Color(0.16f, 0.36f, 0.62f), new Vector2(0.5f, 0f), new Vector2(x, 200), new Vector2(88, 88));
                    oc.holes[i] = hole;
                    oc.holeNames[i] = UIBuilder.Label(hole.transform, "Name", "", 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 50), true, FontStyle.Bold);
                    oc.holeKeys[i] = UIBuilder.Label(ocPanel.transform, "Key" + i, "", 26, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(x, 128), new Vector2(100, 36), false, FontStyle.Bold);
                    if (i >= 4)
                    {
                        // a face button: a diamond of four, the one to press lit (bottom, left, top, right)
                        Vector2[] at = { new Vector2(0, -13), new Vector2(-13, 0), new Vector2(0, 13), new Vector2(13, 0) };
                        for (int d = 0; d < 4; d++)
                        {
                            bool lit = d == i - 4;
                            oc.faceDots[(i - 4) * 4 + d] = UIBuilder.Img(ocPanel.transform, "Face" + i + "_" + d, ArtGenerator.S("UI/ocarina_hole"), lit ? new Color(1f, 0.84f, 0.38f) : new Color(1f, 1f, 1f, 0.28f), new Vector2(0.5f, 0f), new Vector2(x, 128) + at[d], new Vector2(12, 12));
                        }
                    }
                }
                oc.modeText = UIBuilder.Label(ocPanel.transform, "Hint", "", 22, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 44), new Vector2(1040, 34));
                // what it is played on: the ocarina first (when the player has both), the flute Pip sells
                oc.instruments = new[]
                {
                    new OcarinaScreen.Instrument { id = Villagers.KeyOcarina, name = "Blue Ocarina", picture = ArtGenerator.S("Sprites/Village/ocarina"),
                                                   noteClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioGenerator.Root + "Sfx/ocarina_note.wav") },
                    new OcarinaScreen.Instrument { id = Villagers.KeyFlute, name = "Willow Flute", picture = ArtGenerator.S("Sprites/Items/" + Villagers.KeyFlute),
                                                   noteClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioGenerator.Root + "Sfx/flute_note.wav") },
                };
                oc.input = reader;
                dir.ocarina = oc;
                ocRoot.gameObject.SetActive(false);
            }

            // transition
            var trGo = UIBuilder.Node(t, "Transition");
            UIBuilder.Stretch(UIBuilder.Rect(trGo));
            var trs = trGo.AddComponent<TransitionScreen>();
            var trRoot = UIBuilder.Img(trGo.transform, "Root", null, new Color(0.03f, 0.02f, 0.03f, 0.96f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UIBuilder.Stretch(trRoot.rectTransform);
            trs.root = trRoot.gameObject;
            trs.title = UIBuilder.Label(trRoot.transform, "Title", "", 64, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1600, 90), true, FontStyle.Bold);
            trs.body = UIBuilder.Label(trRoot.transform, "Body", "", 34, Color.white, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(760, 260));
            trs.hint = UIBuilder.Label(trRoot.transform, "Hint", "", 26, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(1200, 50));
            {
                var motion = PopupMotion.On(trRoot.gameObject);
                motion.fadeTime = 0.3f;
                motion.parts = new[] { trs.title.rectTransform, trs.body.rectTransform, trs.hint.rectTransform };
                motion.partsStart = 0.12f; motion.partsStep = 0.12f; motion.partTime = 0.35f; motion.partRise = 28f; motion.partStartScale = 1f;
            }
            dir.transition = trs;

            // which way next: three cards, one for each area offered before an area of the run (RunPlan.Choice)
            {
                var acGo = UIBuilder.Node(t, "AreaChoice");
                UIBuilder.Stretch(UIBuilder.Rect(acGo));
                var ac = acGo.AddComponent<AreaChoiceScreen>();
                var acRoot = UIBuilder.Img(acGo.transform, "Root", null, new Color(0.03f, 0.02f, 0.03f, 0.94f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UIBuilder.Stretch(acRoot.rectTransform);
                ac.root = acRoot.gameObject;
                ac.title = UIBuilder.Label(acRoot.transform, "Title", "", 56, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 380), new Vector2(1600, 80), true, FontStyle.Bold);
                ac.hint = UIBuilder.Label(acRoot.transform, "Hint", "", 26, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(1200, 50));
                const int n = 3;
                // a card: the parchment (UI/areacard_back, at 5 screen pixels to its pixel), the area's emblem in the
                // upper part, its name below that, well clear of the scrolls in the bottom corners
                const float scale = 5f;
                var cardSize = new Vector2(ArtGenerator.CardBackW, ArtGenerator.CardBackH + 6) * scale;      // (cut in nine: any height; a little taller than drawn, room for the name)
                var back = ArtGenerator.S("UI/areacard_back");
                ac.cards = new Button[n]; ac.banners = new Image[n]; ac.names = new TMPro.TMP_Text[n];
                for (int i = 0; i < n; i++)
                {
                    var card = UIBuilder.Button(acRoot.transform, "Card" + i, "", new Vector2(0.5f, 0.5f), new Vector2((i - 1) * (cardSize.x + 60), 0), cardSize, out var cardLabel);
                    cardLabel.gameObject.SetActive(false);
                    var img = card.GetComponent<Image>();
                    img.sprite = back; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 100f / (16f * scale);      // (the canvas counts 100 to a unit, the picture 16)
                    // the card in focus lifts to full light; the others sit a little dimmed
                    var cb = card.colors;
                    cb.normalColor = new Color(0.62f, 0.6f, 0.58f);
                    cb.highlightedColor = new Color(0.9f, 0.88f, 0.84f);
                    cb.selectedColor = new Color(1f, 0.96f, 0.82f);
                    cb.pressedColor = new Color(1f, 1f, 1f);
                    cb.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
                    card.colors = cb;
                    ac.cards[i] = card;
                    float emblem = ArtGenerator.EmblemSize * scale;
                    ac.banners[i] = UIBuilder.Img(card.transform, "Emblem", null, Color.white, new Vector2(0.5f, 1f), new Vector2(0, -9 * scale), new Vector2(emblem, emblem));
                    ac.banners[i].raycastTarget = false;
                    ac.banners[i].preserveAspect = true;
                    ac.names[i] = UIBuilder.Label(card.transform, "Name", "", 26, new Color(0.27f, 0.18f, 0.13f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 17.5f * scale - 25f), new Vector2(cardSize.x - 16, 50), false, FontStyle.Bold);
                    if (ac.names[i] is TMPro.TextMeshProUGUI tn) { tn.enableAutoSizing = true; tn.fontSizeMin = 16; tn.fontSizeMax = 26; tn.enableWordWrapping = false; }
                }
                {
                    // the dark, then the three cards rising into place one after another
                    var motion = PopupMotion.On(acRoot.gameObject);
                    motion.fadeTime = 0.4f;
                    motion.parts = System.Array.ConvertAll(ac.cards, b => (RectTransform)b.transform);
                    motion.partsStart = 0f; motion.partsStep = 0.1f; motion.partTime = 0.55f; motion.partRise = 70f; motion.partStartScale = 0.86f;
                }
                // each area's emblem, by its name (the area assets as they are on disk: the catalogue's own references
                // are not to be trusted this deep into a rebuild)
                var bNames = new List<string>(); var bSprites = new List<Sprite>();
                foreach (var guid in AssetDatabase.FindAssets("t:AreaConfig"))
                {
                    var area = AssetDatabase.LoadAssetAtPath<AreaConfig>(AssetDatabase.GUIDToAssetPath(guid));
                    if (area == null || bNames.Contains(area.displayName)) continue;
                    var (_, _, set) = ChallengeTheme(area, false);
                    var sp = !string.IsNullOrEmpty(set) ? ArtGenerator.S("UI/areacard_" + set.ToLowerInvariant()) : null;
                    bNames.Add(area.displayName); bSprites.Add(sp);
                }
                ac.bannerAreas = bNames.ToArray(); ac.bannerSprites = bSprites.ToArray();
                Debug.Log($"[AreaChoice] {bNames.Count} areas, {bSprites.FindAll(x => x != null).Count} emblems");
                dir.areaChoice = ac;
                ac.root.SetActive(false);
            }

            // a villager's shop (and the elder's work on the bags): a screen with the wares in a list - in the village
            // nothing is laid out on the floor
            {
                var vsGo = UIBuilder.Node(t, "VillageShop");
                UIBuilder.Stretch(UIBuilder.Rect(vsGo));
                var vs = vsGo.AddComponent<VillageShopPanel>();
                var vsRoot = UIBuilder.Dimmer(vsGo.transform, "Root");
                vs.root = vsRoot.gameObject;
                var vsPanel = UIBuilder.Panel(vsRoot.transform, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 368));
                PopupMotion.On(vsRoot.gameObject, vsPanel.rectTransform);
                vs.panel = vsPanel.rectTransform;
                var vp = vsPanel.transform;
                Color ember = new Color(1f, 0.72f, 0.36f);
                // (UIBuilder.Place: a thing's position is that of its own anchor corner - top edge for what hangs from the top)
                vs.title = UIBuilder.Label(vp, "Title", "", 46, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(880, 64), true, FontStyle.Bold);
                vs.line = UIBuilder.Label(vp, "Line", "", 24, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(880, 66));
                vs.embers = null;          // (what is in the pouch is on the HUD above: not written again on the screen)
                int vsRows = 0;          // (a row for every ware of the stall that has the most: none is ever cut off)
                foreach (var v in Villagers.All) vsRows = Mathf.Max(vsRows, v.wares.Length);
                vs.rows = new Button[vsRows]; vs.icons = new Image[vsRows]; vs.planSheets = new Image[vsRows];
                vs.names = new TMPro.TMP_Text[vsRows]; vs.descs = new TMPro.TMP_Text[vsRows]; vs.prices = new TMPro.TMP_Text[vsRows];
                vs.firstRowY = -176f; vs.rowStep = 82f; vs.baseHeight = 322f;
                for (int i = 0; i < vsRows; i++)
                {
                    var wareRow = UIBuilder.Button(vp, "Row_" + i, "", new Vector2(0.5f, 1f), new Vector2(0, vs.firstRowY - vs.rowStep * i), new Vector2(880, 76));
                    vs.rows[i] = wareRow;
                    // (the blueprint paper first, so the picture is drawn on it)
                    // the paper and the picture share one middle, 54 from the row's left edge (HUD.FitIcon places a picture
                    // by its middle, so both are pivoted there: a smaller picture stays in the middle of the paper)
                    vs.planSheets[i] = UIBuilder.Img(wareRow.transform, "PlanSheet", ArtGenerator.S("UI/blueprint_sheet"), Color.white, new Vector2(0f, 0.5f), new Vector2(54, 0), new Vector2(68, 68));
                    vs.planSheets[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    vs.planSheets[i].enabled = false;
                    vs.icons[i] = UIBuilder.Img(wareRow.transform, "Icon", null, Color.white, new Vector2(0f, 0.5f), new Vector2(54, 0), new Vector2(60, 60));
                    vs.icons[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    vs.icons[i].preserveAspect = true;
                    vs.names[i] = UIBuilder.Label(wareRow.transform, "Name", "", 28, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(102, 17), new Vector2(480, 38));
                    vs.descs[i] = UIBuilder.Label(wareRow.transform, "Desc", "", 20, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(102, VillageShopPanel.DescY), new Vector2(560, VillageShopPanel.DescHeight), false);       // (it stops well short of the price, which stands in the middle of the row: "Bag full" and the like need room)
                    vs.prices[i] = UIBuilder.Label(wareRow.transform, "Price", "", 28, ember, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-24, 0), new Vector2(200, 40), false);
                }
                vs.note = UIBuilder.Label(vp, "Note", "", 22, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 110), new Vector2(880, 34), false);
                vs.closeButton = UIBuilder.Button(vp, "Close", "Close", new Vector2(0.5f, 0f), new Vector2(0, 28), new Vector2(320, 66));
                dir.villageShop = vs;
            }

            // pause
            var pauseGo = UIBuilder.Node(t, "Pause");
            UIBuilder.Stretch(UIBuilder.Rect(pauseGo));
            var pm = pauseGo.AddComponent<PauseMenu>();
            var proot = UIBuilder.Dimmer(pauseGo.transform, "Root");
            pm.root = proot.gameObject;
            PopupMotion.On(proot.gameObject);
            var pmain = UIBuilder.Panel(proot.transform, "MainPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 610));
            UIBuilder.Label(pmain.transform, "Title", "Paused", 56, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(700, 80), true, FontStyle.Bold);
            Vector2 pb = new Vector2(480, 64);
            pm.resumeButton = UIBuilder.Button(pmain.transform, "Resume", "Resume", new Vector2(0.5f, 1f), new Vector2(0, -172), pb);
            pm.settingsButton = UIBuilder.Button(pmain.transform, "Settings", "Settings", new Vector2(0.5f, 1f), new Vector2(0, -250), pb);
            pm.menuButton = UIBuilder.Button(pmain.transform, "Menu", "Main Menu", new Vector2(0.5f, 1f), new Vector2(0, -328), pb);
            // buttons that belong to one place only (PauseMenu.Layout shows them, puts every button in its row and fits the panel)
            pm.giveUpButton = UIBuilder.Button(pmain.transform, "GiveUp", "Give Up", new Vector2(0.5f, 1f), new Vector2(0, -406), pb);
            pm.skipTutorialButton = UIBuilder.Button(pmain.transform, "SkipTutorial", "Skip Tutorial", new Vector2(0.5f, 1f), new Vector2(0, -406), pb);
            pm.fightAgainButton = UIBuilder.Button(pmain.transform, "FightAgain", "Fight Again", new Vector2(0.5f, 1f), new Vector2(0, -406), pb);
            pm.bossListButton = UIBuilder.Button(pmain.transform, "BossList", "Boss List", new Vector2(0.5f, 1f), new Vector2(0, -484), pb);
            // "give up this run?"
            var pconfirm = UIBuilder.Panel(proot.transform, "ConfirmPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 470));
            UIBuilder.Label(pconfirm.transform, "Title", "Give Up This Run?", 48, gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -64), new Vector2(700, 70), true, FontStyle.Bold);
            UIBuilder.Label(pconfirm.transform, "Body", "You go home to Brindlemoor and lose what you carry.\nEmbers and freed villagers are kept.", 26, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -160), new Vector2(680, 100));
            pm.confirmYesButton = UIBuilder.Button(pconfirm.transform, "Yes", "Back to Village", new Vector2(0.5f, 1f), new Vector2(0, -276), pb);
            pm.confirmNoButton = UIBuilder.Button(pconfirm.transform, "No", "Keep Going", new Vector2(0.5f, 1f), new Vector2(0, -354), pb);
            pm.confirmPanel = pconfirm.gameObject;
            PopupMotion.On(pconfirm.gameObject, pconfirm.rectTransform);
            pconfirm.gameObject.SetActive(false);
            // the list of bosses, inside the game: another boss without going out to the title screen
            {
                var ui = BossListPanel(proot.transform, cfg, Vector2.zero);
                pm.bossButtons = ui.buttons; pm.bossBest = ui.best; pm.bossNames = ui.names; pm.bossStages = ui.stages; pm.bossLockIcon = ArtGenerator.S("UI/challenge_lock");
                pm.bossBack = ui.back; pm.bossPanel = ui.panel;
                ui.panel.SetActive(false);
            }
            pm.infoText = UIBuilder.Label(pmain.transform, "Info", "", 22, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(720, 90));
            pm.mainPanel = pmain.gameObject;
            PopupMotion.On(pmain.gameObject, pmain.rectTransform);
            pm.keysPanel = UIBuilder.KeysPanel(proot.transform);
            pm.settingsPanel = UIBuilder.Settings(proot.transform);
            dir.pauseMenu = pm;

            // results
            var resGo = UIBuilder.Node(t, "Results");
            UIBuilder.Stretch(UIBuilder.Rect(resGo));
            var rs = resGo.AddComponent<ResultsScreen>();
            var rroot = UIBuilder.Dimmer(resGo.transform, "Root");
            rs.root = rroot.gameObject;
            // Layout, top to bottom: big title, how it ended, how far it got, a rule, four stat tiles,
            // then (bottom up) the buttons, the seed, lifetime records and any "new best" news.
            var rp = UIBuilder.Panel(rroot.transform, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060, 800));
            var top = new Vector2(0.5f, 1f); var bottom = new Vector2(0.5f, 0f);
            rs.title = UIBuilder.Label(rp.transform, "Headline", "You Died", 84, Color.red, TextAnchor.MiddleCenter, top, new Vector2(0, -52), new Vector2(1000, 100), true, FontStyle.Bold);
            // a long headline ("TUTORIAL COMPLETE") shrinks to stay on its one line instead of wrapping over the text below
            rs.title.enableAutoSizing = true; rs.title.fontSizeMax = rs.title.fontSize; rs.title.fontSizeMin = 40; rs.title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            rs.cause = UIBuilder.Label(rp.transform, "Cause", "", 30, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter, top, new Vector2(0, -158), new Vector2(960, 40));
            rs.reached = UIBuilder.Label(rp.transform, "Reached", "", 26, gold, TextAnchor.MiddleCenter, top, new Vector2(0, -204), new Vector2(960, 34), true, FontStyle.Bold);
            UIBuilder.Img(rp.transform, "Rule", ArtGenerator.S("Center/pixel"), new Color(1f, 0.84f, 0.38f, 0.45f), top, new Vector2(0, -256), new Vector2(820, 3));
            var statsGo = UIBuilder.Node(rp.transform, "Stats");
            UIBuilder.Place(UIBuilder.Rect(statsGo), top, new Vector2(0, -282), new Vector2(960, 150));
            rs.statsRoot = statsGo;
            TMPro.TMP_Text Tile(string label, float x, Color valueColor, string icon)
            {
                var tile = UIBuilder.Img(statsGo.transform, label, UIBuilder.Slot, new Color(0.62f, 0.5f, 0.3f), new Vector2(0.5f, 1f), new Vector2(x, 0), new Vector2(222, 150), true);
                float lx = 0f;
                if (icon != null)
                {
                    UIBuilder.Img(tile.transform, "Icon", ArtGenerator.S(icon), Color.white, new Vector2(0.5f, 1f), new Vector2(-42, -16), new Vector2(30, 30));
                    lx = 16f;
                }
                UIBuilder.Label(tile.transform, "Label", label, 20, new Color(1f, 1f, 1f, 0.65f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(lx, -16), new Vector2(160, 30), false, FontStyle.Bold);
                return UIBuilder.Label(tile.transform, "Value", "0", 46, valueColor, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(210, 64), true, FontStyle.Bold);
            }
            rs.statGold = Tile("Gold", -357, gold, "UI/icon_gold");
            rs.statTime = Tile("Time", -119, Color.white, "UI/icon_clock");
            rs.statKills = Tile("Kills", 119, Color.white, null);
            rs.statLevels = Tile("Levels", 357, Color.white, null);
            rs.body = UIBuilder.Label(rp.transform, "Body", "", 30, Color.white, TextAnchor.UpperCenter, top, new Vector2(0, -190), new Vector2(880, 240));
            rs.news = UIBuilder.Label(rp.transform, "News", "", 30, gold, TextAnchor.MiddleCenter, bottom, new Vector2(0, 286), new Vector2(1000, 44), true, FontStyle.Bold);
            rs.records = UIBuilder.Label(rp.transform, "Records", "", 22, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, bottom, new Vector2(0, 204), new Vector2(1000, 66));
            rs.seedText = UIBuilder.Label(rp.transform, "Seed", "", 20, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, bottom, new Vector2(0, 160), new Vector2(1000, 30), false);
            rs.newRunButton = UIBuilder.Button(rp.transform, "NewRun", "New Run", bottom, new Vector2(-340, 60), new Vector2(320, 76), out rs.newRunLabel);
            rs.retrySeedButton = UIBuilder.Button(rp.transform, "RetrySeed", "Same Seed", bottom, new Vector2(0, 60), new Vector2(320, 76));
            rs.menuButton = UIBuilder.Button(rp.transform, "Menu", "Main Menu", bottom, new Vector2(340, 60), new Vector2(320, 76));
            {
                var motion = PopupMotion.On(rroot.gameObject, rp.rectTransform);
                motion.fadeTime = 0.3f; motion.bodyTime = 0.42f; motion.bodyRise = 40f; motion.bodyStartScale = 0.9f; motion.holdInput = true;
                motion.parts = new[] { (RectTransform)rs.statGold.transform.parent, (RectTransform)rs.statTime.transform.parent, (RectTransform)rs.statKills.transform.parent, (RectTransform)rs.statLevels.transform.parent };
                motion.partsStart = 0.22f; motion.partsStep = 0.08f; motion.partTime = 0.26f; motion.partRise = 0f; motion.partStartScale = 0.85f;
            }
            dir.results = rs;
            {
                // an achievement earned: a board slides down from the top of the screen (AchievementToast)
                var host = UIBuilder.Node(t, "Achievements");
                UIBuilder.Stretch(UIBuilder.Rect(host));
                var toast = host.AddComponent<AchievementToast>();
                var board = UIBuilder.Panel(host.transform, "Toast", new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(800, 152));
                toast.root = board.rectTransform;
                toast.icon = UIBuilder.Img(board.transform, "Icon", null, Color.white, new Vector2(0f, 0.5f), new Vector2(70, 0), new Vector2(72, 72));
                toast.icon.rectTransform.pivot = new Vector2(0.5f, 0.5f); toast.icon.preserveAspect = true;
                var head = UIBuilder.Label(board.transform, "Head", "Achievement Unlocked", 18, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(136, -24), new Vector2(630, 26), true, FontStyle.Bold);
                head.rectTransform.pivot = new Vector2(0f, 0.5f);
                toast.head = head;
                toast.title = UIBuilder.Label(board.transform, "Name", "", 30, gold, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(136, -52), new Vector2(630, 36), true, FontStyle.Bold);
                toast.title.rectTransform.pivot = new Vector2(0f, 0.5f); toast.title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                toast.line = UIBuilder.Label(board.transform, "Line", "", 20, new Color(1f, 1f, 1f, 0.9f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(136, -72), new Vector2(630, 50), true, FontStyle.Italic);
                toast.line.rectTransform.pivot = new Vector2(0f, 1f);
                toast.icons = Achievements.All.Select(a => ArtGenerator.S("UI/" + a.Icon)).ToArray();
                board.gameObject.SetActive(false);
            }

            UIBuilder.menuStyle = false;
            EditorSceneManager.SaveScene(scene, G + "Scenes/Game.unity");
        }

        // ------------------------------------------------------------------ build

        [MenuItem("Brindlemoor/Build Windows (Builds/Windows)", priority = 20)]
        public static void BuildWindows() => Build("Builds/Windows", null);

        /// <summary>The one test build (Builds/Test): the game with the test window (TestMode, F1) - start any level or
        /// boss of any area, no health lost, endless bags... Its saves are kept apart from the game's.</summary>
        [MenuItem("Brindlemoor/Build Test (Windows)", priority = 21)]
        public static void BuildTest() => Build("Builds/Test", new[] { "BRINDLEMOOR_TEST" });

        static void Build(string folder, string[] defines)
        {
            // never a game whose menu or achievements are out of step with the code (see CheckAchievements)
            var wrong = CheckAchievements();
            wrong.AddRange(CheckHalls());
            if (wrong.Count > 0)
            {
                foreach (var w in wrong) Debug.LogError("[Build] " + w);
                Debug.LogError("[Build] Result: Failed - fix the above (a new achievement or boss: run Brindlemoor > Build Everything first)");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), folder);
            Directory.CreateDirectory(outDir);
            SetupWindow();
            // no Unity logo at launch: the game opens on the studio's own (StudioSplash)
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            // the game used to build as Gloomdelve.exe: that old copy goes, so only one game is left in the folder
            try
            {
                File.Delete(Path.Combine(outDir, "Gloomdelve.exe"));
                foreach (var old in new[] { "Gloomdelve_Data", "Gloomdelve_BurstDebugInformation_DoNotShip" })
                    if (Directory.Exists(Path.Combine(outDir, old))) Directory.Delete(Path.Combine(outDir, old), true);
            }
            catch (Exception e) { Debug.LogWarning($"[Build] Could not remove the old Gloomdelve build: {e.Message}"); }
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { G + "Scenes/MainMenu.unity", G + "Scenes/Game.unity" },
                locationPathName = Path.Combine(outDir, "Brindlemoor.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4HC,      // the data files are packed (about a third the size on disk; loading is as fast)
                extraScriptingDefines = defines,
            };
            var report = UnityEditor.BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[Build] Result: {report.summary.result}, size {report.summary.totalSize / (1024 * 1024)} MB, errors {report.summary.totalErrors}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// What would make the achievements wrong in a build: a boss of the game (a boss hall of GameConfig) with no
        /// achievement in Achievements.BossList, an achievement with no picture file (Art/UI/ach_&lt;id&gt;.png), or a
        /// title menu built from another list than Achievements.All (its tiles are made by Build Everything only).
        /// </summary>
        /// <summary>
        /// Every hand-made level (Data/Levels) read as the game reads it: a symbol in a map that means nothing - one
        /// mistyped, or a hall's own thing that was not declared in its header ("marks:") - is refused. (A letter added
        /// to the legend every hall shares once turned the glowing mushrooms of two halls into moon lamps.)
        /// </summary>
        static List<string> CheckHalls()
        {
            var wrong = new List<string>();
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(G + "Data/GameConfig.asset");
            // which hall each boss stage holds is the catalogue's own (GameConfig.stages: drag a hall file onto a stage to
            // move a boss): every area needs a hall for when it comes early and one, marked lateBoss, for when it comes late
            if (cfg != null && cfg.stages != null)
            {
                var areas = new List<AreaConfig>();
                foreach (var st in cfg.stages) if (st != null && st.area != null && st.kind == LevelKind.Boss && !areas.Contains(st.area)) areas.Add(st.area);
                foreach (var a in areas)
                {
                    int early = 0, late = 0;
                    foreach (var st in cfg.stages)
                        if (st != null && st.area == a && st.kind == LevelKind.Boss)
                        {
                            if (st.handcrafted == null) wrong.Add($"{a.displayName}: a boss stage with no hall");
                            else if (st.lateBoss) late++; else early++;
                        }
                    // (an area still being made - not drawn for runs - may not have both bosses yet; never more than one of each)
                    bool ok = a.inRuns ? early == 1 && late == 1 : early <= 1 && late <= 1;
                    if (!ok) wrong.Add($"{a.displayName}: {early} hall(s) for its boss and {late} for its late boss (one of each)");
                }
            }
            foreach (var path in Directory.GetFiles(G + "Data/Levels", "*.txt"))
            {
                var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(path.Replace("\\", "/"));
                if (ta == null) continue;
                try
                {
                    var d = HandcraftedLevel.Parse(ta.text, ta.name, LevelKind.Boss, 1, cfg != null ? cfg.customMarkers : null);
                    if (d.unknownMarks.Count > 0) wrong.Add($"{ta.name}: symbols that mean nothing in the map: {string.Join(" ", d.unknownMarks)} (a hall's own thing goes in its header: \"marks: x=id\")");
                }
                catch (System.Exception e) { wrong.Add($"{ta.name}: {e.Message}"); }
            }
            return wrong;
        }

        static List<string> CheckAchievements()
        {
            var wrong = new List<string>();
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(G + "Data/GameConfig.asset");
            var reg = AssetDatabase.LoadAssetAtPath<PrefabRegistry>(G + "Data/PrefabRegistry.asset");
            if (cfg != null && cfg.stages != null && reg != null)
                foreach (var st in cfg.stages)
                {
                    if (st == null || (st.kind != LevelKind.Boss && st.kind != LevelKind.Final) || st.handcrafted == null) continue;
                    string bossId = "";
                    foreach (var line in st.handcrafted.text.Split('\n'))
                    {
                        string l = line.Trim();
                        if (l == "---") break;
                        if (l.StartsWith("boss:")) bossId = l.Substring(5).Trim();
                    }
                    var entry = bossId.Length > 0 ? reg.entries.Find(en => en != null && en.id == bossId) : null;
                    var name = entry != null && entry.prefab != null ? entry.prefab.displayName : null;
                    if (name != null && Achievements.BossId(name) == null)
                        wrong.Add($"the boss {name} ({st.handcrafted.name}) has no achievement: add it to Achievements.BossList");
                }
            foreach (var a in Achievements.All)
                if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Assets/Game/Art/UI/" + a.Icon + ".png")))
                    wrong.Add($"the achievement {a.title} has no picture: Assets/Game/Art/UI/{a.Icon}.png");
            // the menu's tiles: the ids it was built with, read from the scene file as it is on disk
            var built = new List<string>();
            string scene = Path.Combine(Directory.GetCurrentDirectory(), G + "Scenes/MainMenu.unity");
            if (File.Exists(scene))
            {
                bool inIds = false;
                foreach (var raw in File.ReadLines(scene))
                {
                    if (raw.StartsWith("  ids:")) { inIds = true; continue; }
                    if (!inIds) continue;
                    if (raw.StartsWith("  - ")) built.Add(raw.Substring(4).Trim());
                    else break;
                }
            }
            var want = new List<string>();
            foreach (var a in Achievements.All) want.Add(a.id);
            if (string.Join(",", built) != string.Join(",", want))
                wrong.Add($"the title menu has {built.Count} achievement tiles built for another list than Achievements.All ({want.Count}): run Build Everything");
            return wrong;
        }

        [MenuItem("Brindlemoor/Open Main Menu Scene", priority = 40)]
        public static void OpenMenu() => EditorSceneManager.OpenScene(G + "Scenes/MainMenu.unity");

        [MenuItem("Brindlemoor/Open Game Scene", priority = 41)]
        public static void OpenGame() => EditorSceneManager.OpenScene(G + "Scenes/Game.unity");
    }
}
