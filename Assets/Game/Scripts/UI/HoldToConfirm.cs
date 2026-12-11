using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gloomdelve
{
    /// <summary>
    /// A button that does what it does only when held down to the end (erasing a save): a line runs round its edge
    /// while it is held - along the top, down the right, back along the bottom, up the left - and when it has gone all
    /// the way round the deed is done. Let go before that and the line runs back to nothing. Held with the mouse, or,
    /// while the button is the one chosen, with Enter / Space or the pad's "yes" button pressed down on it.
    /// </summary>
    public class HoldToConfirm : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("Seconds it has to be held.")] public float holdTime = 1.5f;
        [Tooltip("Thickness of the line round the edge (canvas units).")] public float thickness = 5f;
        public Color lineColor = new Color(1f, 0.82f, 0.35f);
        /// <summary>Called once the line has gone all the way round.</summary>
        public Action onDone;

        /// <summary>How far round the line has run, 0 .. 1 (tests).</summary>
        public float Progress { get; private set; }
        /// <summary>Held by a test as if pressed (tests).</summary>
        [NonSerialized] public bool testHeld;

        bool pointerHeld, doneThisHold;
        Image[] edges;

        void Awake() => MakeEdges();

        void OnDisable() { pointerHeld = false; testHeld = false; keyHold = false; Progress = 0f; doneThisHold = false; Show(); }

        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pointerHeld = true; }
        public void OnPointerUp(PointerEventData e) => pointerHeld = false;
        public void OnPointerExit(PointerEventData e) => pointerHeld = false;

        bool keyHold;

        /// <summary>A key (Enter / Space) or the pad's "yes" button held on this button: it counts only if it went down
        /// while this button was the one chosen - a key already held from before never starts the line. Automated runs
        /// never hold it by keys (only by testHeld).</summary>
        bool KeysHeld()
        {
            if (ScenarioRunner.Active || AutoTest.Active) return false;
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject != gameObject) { keyHold = false; return false; }
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            bool down = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                        || (pad != null && pad.buttonEast.wasPressedThisFrame);      // (the pad's "yes", as everywhere in the menus: InputDeviceTracker)
            bool held = (kb != null && (kb.enterKey.isPressed || kb.numpadEnterKey.isPressed || kb.spaceKey.isPressed))
                        || (pad != null && pad.buttonEast.isPressed);
            if (down) keyHold = true;
            if (!held) keyHold = false;
            return keyHold;
        }

        void Update()
        {
            bool held = pointerHeld || testHeld || KeysHeld();
            if (!held) doneThisHold = false;
            float before = Progress;
            if (held && !doneThisHold) Progress = Mathf.MoveTowards(Progress, 1f, Time.unscaledDeltaTime / Mathf.Max(0.05f, holdTime));
            else Progress = Mathf.MoveTowards(Progress, 0f, Time.unscaledDeltaTime * 4f);
            if (held && !doneThisHold && Progress >= 1f)
            {
                doneThisHold = true;          // (once per hold: keep holding and nothing more happens)
                Progress = 0f;
                onDone?.Invoke();
            }
            if (!Mathf.Approximately(before, Progress)) Show();
        }

        /// <summary>The four edges as lines that fill in turn: top (left to right), right (top down), bottom (right to
        /// left), left (bottom up) - a line running once round, its share of each edge by its length.</summary>
        void MakeEdges()
        {
            var rt = (RectTransform)transform;
            var parts = new (string name, Vector2 min, Vector2 max, Image.FillMethod method, int origin)[]
            {
                ("EdgeTop", new Vector2(0f, 1f), new Vector2(1f, 1f), Image.FillMethod.Horizontal, (int)Image.OriginHorizontal.Left),
                ("EdgeRight", new Vector2(1f, 0f), new Vector2(1f, 1f), Image.FillMethod.Vertical, (int)Image.OriginVertical.Top),
                ("EdgeBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Image.FillMethod.Horizontal, (int)Image.OriginHorizontal.Right),
                ("EdgeLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), Image.FillMethod.Vertical, (int)Image.OriginVertical.Bottom),
            };
            edges = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject(parts[i].name, typeof(RectTransform));
                go.transform.SetParent(rt, false);
                var r = (RectTransform)go.transform;
                r.anchorMin = parts[i].min; r.anchorMax = parts[i].max;
                bool across = parts[i].method == Image.FillMethod.Horizontal;
                r.sizeDelta = across ? new Vector2(0f, thickness) : new Vector2(thickness, 0f);
                r.anchoredPosition = Vector2.zero;
                var img = go.AddComponent<Image>();
                img.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                img.color = lineColor;
                img.type = Image.Type.Filled;
                img.fillMethod = parts[i].method;
                img.fillOrigin = parts[i].origin;
                img.fillAmount = 0f;
                img.raycastTarget = false;
                edges[i] = img;
            }
            Show();
        }

        void Show()
        {
            if (edges == null) return;
            var size = ((RectTransform)transform).rect.size;
            float[] len = { size.x, size.y, size.x, size.y };
            float total = Mathf.Max(1f, 2f * (size.x + size.y)), run = Progress * total;
            for (int i = 0; i < 4; i++)
            {
                edges[i].fillAmount = Mathf.Clamp01(run / Mathf.Max(1f, len[i]));
                run -= len[i];
            }
        }
    }
}
