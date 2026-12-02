using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gloomdelve
{
    /// <summary>Short "level complete" card between levels (it comes up smoothly: Animate).</summary>
    public class TransitionScreen : MonoBehaviour
    {
        public GameObject root;
        public TMPro.TMP_Text title;
        public TMPro.TMP_Text body;
        public TMPro.TMP_Text hint;
        public float autoContinue = 4f;

        Action onContinue;
        float t, autoDelay;
        bool done;

        // ---- coming up: the dark fades in, then the title, the figures and the hint each rise a little into place
        // as they fade in, one after the next (on the real clock)
        const float FadeTime = 0.3f, LineStart = 0.12f, LineStep = 0.12f, LineTime = 0.35f, Rise = 28f;
        CanvasGroup fade;
        TMPro.TMP_Text[] lines;
        Vector2[] linesAt;
        CanvasGroup[] lineFades;       // (a group, not the text's own alpha: the button picture in the hint fades with its words)
        /// <summary>Still coming up (tests).</summary>
        public bool Appearing => root != null && root.activeSelf && t < AppearTime;
        public static float AppearTime => LineStart + 2 * LineStep + LineTime;

        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

        void Animate(float time)
        {
            if (fade != null) fade.alpha = EaseOut(time / FadeTime);
            for (int i = 0; lines != null && i < lines.Length; i++)
            {
                if (lines[i] == null) continue;
                float k = EaseOut((time - LineStart - i * LineStep) / LineTime);
                if (lineFades[i] != null) lineFades[i].alpha = k;
                lines[i].rectTransform.anchoredPosition = linesAt[i] + new Vector2(0f, -Rise * (1f - k));
            }
        }

        void Awake() { root.SetActive(false); }

        public void Show(StageDef stage, RunState run, int goldGained, float autoDelayOverride, Action cont)
        {
            root.SetActive(true);
            if (fade == null)
            {
                fade = root.GetComponent<CanvasGroup>(); if (fade == null) fade = root.AddComponent<CanvasGroup>();
                lines = new[] { title, body, hint };
                linesAt = new Vector2[lines.Length];
                lineFades = new CanvasGroup[lines.Length];
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i] == null) continue;
                    linesAt[i] = lines[i].rectTransform.anchoredPosition;
                    lineFades[i] = lines[i].GetComponent<CanvasGroup>(); if (lineFades[i] == null) lineFades[i] = lines[i].gameObject.AddComponent<CanvasGroup>();
                }
            }
            onContinue = cont;
            t = 0f; done = false;
            Animate(0f);
            autoDelay = autoDelayOverride > 0f ? autoDelayOverride : autoContinue;
            title.text = $"{stage.displayName} COMPLETE";
            body.text =
                $"Level time:  {UIUtil.FormatTime(run.levelTime)}\n" +
                $"Total time:  {UIUtil.FormatTime(run.totalTime)}\n" +
                $"Gold found:  ${goldGained}     (total ${run.gold})\n" +
                $"Health {run.health}    Bombs {run.bombs}    Ropes {run.ropes}";
            hint.text = "Press [jump] to continue";
        }

        void Update()
        {
            if (!root.activeSelf || done) return;
            t += Time.unscaledDeltaTime;
            Animate(t);
            var kb = Keyboard.current;
            bool key = kb != null && t > 0.5f && (KeyBindings.Pressed("jump") || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
            var gp = Gamepad.current;
            if (t > 0.5f && InputDeviceTracker.PadConfirmPressed) key = true;
            // The hint shows the jump button: whatever jump is on this device has to work (on a pad that is not
            // the bottom face button any more), and so does the interact button.
            var gd = GameDirector.Instance;
            if (gd != null && gd.input != null && t > 0.5f && gd.input.ConfirmPressed) key = true;
            if (key || t >= autoDelay)
            {
                done = true;
                onContinue?.Invoke();
            }
        }
    }
}
