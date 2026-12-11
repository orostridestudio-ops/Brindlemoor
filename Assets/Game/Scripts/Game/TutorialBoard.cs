using TMPro;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// A picture board on the tutorial's wall: what to do, drawn (Sprites/Tutorial/board_&lt;art&gt;), and the buttons
    /// to do it with. The art leaves the buttons' place empty; they are put on it here, drawn as the texts of the game
    /// draw them (InputGlyphSet): the keys the player chose, or the buttons of the pad in hand, changing as soon as that changes.
    /// A board of one step has its buttons stacked down its left side; a board of two steps has each step's buttons
    /// above its picture. The level says where each board hangs and which buttons it shows (HandcraftedLevel: "boardN").
    /// A board facing left (flip) is the picture turned, its buttons on the right. It is dark until its lesson begins
    /// (TutorialSpirit.ReachedOrder), then lights up, and stays lit.
    /// </summary>
    public class TutorialBoard : MonoBehaviour
    {
        const float Ppu = 16f;
        const float CanvasScale = 0.01f;            // 100 canvas units to a cell
        static readonly Color Ink = new Color(0.23f, 0.17f, 0.16f);

        const float Dark = 0.3f;                    // a board not reached yet: this much of its light
        public BoardSpec Spec { get; private set; }
        /// <summary>0 dark .. 1 lit (tests).</summary>
        public float Brightness { get; private set; } = Dark;
        SpriteRenderer sr;
        CanvasGroup buttons;
        /// <summary>The buttons of each step, as the level writes them (tests).</summary>
        public string[] Shown { get; private set; }

        public static TutorialBoard Make(BoardSpec spec, Sprite art, Material mat, Transform parent)
        {
            var go = new GameObject("Board " + spec.art);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(spec.at.x, spec.at.y, 0f);
            var b = go.AddComponent<TutorialBoard>();
            b.Spec = spec;
            var sr = b.sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = art;
            sr.flipX = spec.flip;
            sr.sortingOrder = -6;                   // on the wall: behind the rock and everyone, like the torches' brackets
            if (mat != null) sr.sharedMaterial = mat;
            b.PutButtons(art);
            b.Show(b.Lit() ? 1f : Dark);
            return b;
        }

        bool seen;

        /// <summary>Lit once the player has come into its stretch of the way (on its floor, three or four steps from its edge) - or
        /// its lesson has begun; then for good.</summary>
        bool Lit()
        {
            if (seen) return true;
            var spirit = TutorialSpirit.Instance;
            if (spirit == null) return true;                // (no lessons going on: nothing to wait for)
            if (spirit.Gone || spirit.ReachedOrder >= Spec.order) return seen = true;
            var p = GameDirector.Instance != null ? GameDirector.Instance.Player : null;
            float half = sr != null && sr.sprite != null ? sr.sprite.rect.width / Ppu / 2f : 3f;
            if (p != null && !p.IsDead && Mathf.Abs(p.pos.x - Spec.at.x) <= half + 3.5f && p.pos.y > Spec.at.y - 6.5f && p.pos.y < Spec.at.y + 1f) return seen = true;
            return false;
        }

        void Show(float light)
        {
            Brightness = light;
            if (sr != null) sr.color = new Color(light, light, light, 1f);
            if (buttons != null) buttons.alpha = Mathf.Lerp(0.25f, 1f, (light - Dark) / (1f - Dark));
        }

        void Update()
        {
            float want = Lit() ? 1f : Dark;
            if (!Mathf.Approximately(Brightness, want)) Show(Mathf.MoveTowards(Brightness, want, Time.deltaTime * 1.4f));      // (lights up over half a second)
        }

        // ---- the buttons ----
        // Laid out here, not as a text: each step's buttons in a row ("[left] [right]", "[gear] > [use]") or, on a
        // board of one step, the ones pressed together one under another ("[down] + [use]"); centred on their place,
        // and made smaller only when they would not fit it (a long key name: "Mouse L"). Each button is its shape and
        // its name as the game's texts draw them (InputGlyphSet): the key the player chose, or the pad's button.
        const float KeyH = 68f;                     // a button 11 px of the board high (in canvas units: 6.25 a pixel)
        const float Gap = 8f;
        InputGlyphSet set;
        TMP_FontAsset font;
        RectTransform canvasRect;
        readonly System.Collections.Generic.List<RectTransform> steps = new System.Collections.Generic.List<RectTransform>();
        int shownDevice = -1, shownKeys = -1;
        /// <summary>Tests: -1 the device in use, 0 the keyboard, 1 a pad.</summary>
        public int forceDevice = -1;

        void PutButtons(Sprite art)
        {
            var keys = Spec.keys ?? new string[0];
            Shown = (string[])keys.Clone();
            if (keys.Length == 0 || art == null) return;
            var model = FindFirstObjectByType<GlyphText>(FindObjectsInactive.Include);
            set = model != null ? model.set : null;
            var modelText = model != null ? model.GetComponent<TMP_Text>() : null;
            font = modelText != null ? modelText.font : null;
            float w = art.rect.width, h = art.rect.height;
            var cgo = new GameObject("Buttons", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            buttons = cgo.AddComponent<CanvasGroup>();
            buttons.interactable = false; buttons.blocksRaycasts = false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = -5;
            canvasRect = (RectTransform)cgo.transform;
            canvasRect.sizeDelta = new Vector2(w / Ppu / CanvasScale, h / Ppu / CanvasScale);
            canvasRect.localScale = Vector3.one * CanvasScale;
            canvasRect.localPosition = Vector3.zero;
            bool oneStep = keys.Length == 1;
            for (int i = 0; i < keys.Length; i++)
            {
                // where the buttons go, in the board's pixels from its top left (where the art left them room), and how
                // much room they have there
                Vector2 px = oneStep ? new Vector2(19f, h / 2f) : new Vector2(i == 0 ? w / 4f + 1f : 3f * w / 4f - 1f, 13f);
                if (Spec.flip) px.x = w - px.x;         // (turned: the buttons follow their pictures)
                var rt = new GameObject("Step " + (i + 1), typeof(RectTransform)).GetComponent<RectTransform>();
                rt.SetParent(canvasRect, false);
                rt.sizeDelta = new Vector2((oneStep ? 26f : w / 2f - 12f) * 6.25f, (oneStep ? h - 14f : 13f) * 6.25f);
                rt.anchoredPosition = new Vector2((px.x - w / 2f) * 6.25f, (h / 2f - px.y) * 6.25f);
                steps.Add(rt);
            }
            Lay();
        }

        int Device => forceDevice >= 0 ? (forceDevice == 0 ? 0 : Mathf.Max(1, InputDeviceTracker.Kind)) : InputDeviceTracker.Kind;

        /// <summary>Puts the buttons on the board as the device in use shows them (again when that or a key changes).</summary>
        void Lay()
        {
            shownDevice = Device; shownKeys = KeyBindings.Version;
            var keys = Spec.keys ?? new string[0];
            bool oneStep = keys.Length == 1;
            for (int i = 0; i < steps.Count && i < keys.Length; i++)
            {
                var box = steps[i];
                for (int c = box.childCount - 1; c >= 0; c--) Destroy(box.GetChild(c).gameObject);
                // rows of things: buttons ("[jump]") and signs ("+", ">")
                var rows = new System.Collections.Generic.List<string[]>();
                if (oneStep)
                {
                    var parts = keys[i].Split('+');
                    for (int k = 0; k < parts.Length; k++)
                    {
                        if (k > 0) rows.Add(new[] { "+" });
                        rows.Add(parts[k].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));
                    }
                }
                else rows.Add(keys[i].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));
                var group = new GameObject("Group", typeof(RectTransform)).GetComponent<RectTransform>();
                group.SetParent(box, false);
                float widest = 0f, tall = 0f;
                var rowWidths = new float[rows.Count];
                var rowHeights = new float[rows.Count];
                var made = new System.Collections.Generic.List<(RectTransform rt, float w, int row)>();
                for (int r = 0; r < rows.Count; r++)
                {
                    float x = 0f, rh = 0f;
                    foreach (var item in rows[r])
                    {
                        var (rt, iw, ih) = Make(item, group);
                        if (rt == null) continue;
                        if (x > 0f) x += Gap;
                        made.Add((rt, iw, r));
                        rt.anchoredPosition = new Vector2(x + iw / 2f, 0f);
                        x += iw; rh = Mathf.Max(rh, ih);
                    }
                    rowWidths[r] = x; rowHeights[r] = rh;
                    widest = Mathf.Max(widest, x); tall += rh + (r > 0 ? Gap * 0.25f : 0f);
                }
                // every row centred; the rows one under another, the whole centred on its place
                float y = tall / 2f;
                var rowY = new float[rows.Count];
                for (int r = 0; r < rows.Count; r++) { rowY[r] = y - rowHeights[r] / 2f; y -= rowHeights[r] + Gap * 0.25f; }
                foreach (var (rt, iw, row) in made) rt.anchoredPosition = new Vector2(rt.anchoredPosition.x - rowWidths[row] / 2f, rowY[row]);
                float fit = Mathf.Min(1f, box.rect.width / Mathf.Max(1f, widest), box.rect.height / Mathf.Max(1f, tall));
                group.localScale = Vector3.one * fit;
            }
        }

        /// <summary>One thing of a row: a button (its shape and name) or a sign between buttons. Its width and height.</summary>
        (RectTransform, float, float) Make(string item, RectTransform parent)
        {
            if (item.StartsWith("[") && item.EndsWith("]") && set != null && set.Find(item.Substring(1, item.Length - 2), Device, out var shape, out var label, out var ink) && shape != null)
            {
                var go = new GameObject("Glyph", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(parent, false);
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.raycastTarget = false;
                img.sprite = shape;
                bool sliced = shape.border.sqrMagnitude > 0f;
                img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                if (sliced) img.pixelsPerUnitMultiplier = Mathf.Max(0.01f, shape.border.x * 100f / shape.pixelsPerUnit / (KeyH * 0.34f));
                var lt = Text(label, KeyH * 0.58f, ink, rt);
                float lw = lt.GetPreferredValues(label).x;
                float w = sliced ? Mathf.Max(KeyH, lw + KeyH * 0.62f) : KeyH * shape.rect.width / shape.rect.height;
                rt.sizeDelta = new Vector2(w, KeyH);
                lt.rectTransform.anchorMin = Vector2.zero; lt.rectTransform.anchorMax = Vector2.one;
                lt.rectTransform.offsetMin = lt.rectTransform.offsetMax = Vector2.zero;
                lt.rectTransform.anchoredPosition = new Vector2(0f, sliced ? KeyH * 0.05f : 0f);
                return (rt, w, KeyH);
            }
            {
                // a sign between buttons ("+", ">"), or a word with no button to it
                string sign = item;
                var t = Text(sign, KeyH * 0.7f, Ink, parent);
                var size = t.GetPreferredValues(sign);
                t.rectTransform.sizeDelta = size;
                return (t.rectTransform, size.x, Mathf.Min(size.y, KeyH * 0.7f));
            }
        }

        TextMeshProUGUI Text(string s, float size, Color col, RectTransform parent)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyles.Bold;
            t.color = col;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.text = s;
            return t;
        }

        void LateUpdate()
        {
            if (steps.Count == 0) return;
            InputDeviceTracker.Poll();
            if (Device != shownDevice || KeyBindings.Version != shownKeys) Lay();
        }
    }
}
