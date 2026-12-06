using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// How every screen and panel comes up (the one way, for all of them): whenever its object is switched on, it
    /// fades in, its body rises a little into place as it grows to its size, and its parts (cards, tiles, lines)
    /// follow one after another. Runs on the real clock, since the game stands still behind most of them. Set up by
    /// ProjectBuilder on each screen; the screens only switch their root on and off.
    /// </summary>
    [DisallowMultipleComponent]
    public class PopupMotion : MonoBehaviour
    {
        [Tooltip("Seconds the whole thing takes to fade in.")] public float fadeTime = 0.25f;
        [Tooltip("Rises into place and grows to its size (a panel). None: only the fade.")] public RectTransform body;
        public float bodyTime = 0.38f, bodyRise = 36f, bodyStartScale = 0.92f;
        [Tooltip("Come up one after another after the body: each rises, grows and fades in.")] public RectTransform[] parts;
        public float partsStart = 0.1f, partsStep = 0.08f, partTime = 0.32f, partRise = 24f, partStartScale = 0.9f;
        [Tooltip("Buttons answer only once the body is nearly in place (no stray press lands while it comes up).")] public bool holdInput;

        CanvasGroup group;
        CanvasGroup[] partGroups;
        Vector2 bodyAt;
        Vector2[] partsAt;
        bool laidOut;
        float t;

        /// <summary>Seconds from switched on to settled.</summary>
        public float Duration
        {
            get
            {
                float d = Mathf.Max(fadeTime, body != null ? bodyTime : 0f);
                int n = parts != null ? parts.Length : 0;
                if (n > 0) d = Mathf.Max(d, partsStart + (n - 1) * partsStep + partTime);
                return d;
            }
        }

        /// <summary>Still coming up.</summary>
        public bool Appearing => isActiveAndEnabled && t < Duration;

        /// <summary>Adds the motion to a screen or panel (ProjectBuilder), or returns the one it has.</summary>
        public static PopupMotion On(GameObject go, RectTransform body = null)
        {
            var m = go.GetComponent<PopupMotion>();
            if (m == null) m = go.AddComponent<PopupMotion>();
            m.body = body;
            return m;
        }

        void LayOut()
        {
            if (laidOut) return;
            laidOut = true;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            if (body != null) bodyAt = body.anchoredPosition;
            int n = parts != null ? parts.Length : 0;
            partsAt = new Vector2[n];
            partGroups = new CanvasGroup[n];
            for (int i = 0; i < n; i++)
            {
                if (parts[i] == null) continue;
                partsAt[i] = parts[i].anchoredPosition;
                partGroups[i] = parts[i].GetComponent<CanvasGroup>();
                if (partGroups[i] == null) partGroups[i] = parts[i].gameObject.AddComponent<CanvasGroup>();
            }
        }

        void OnEnable()
        {
            LayOut();
            t = 0f;
            Pose(0f);
        }

        void OnDisable()
        {
            // left as it stands at rest, so nothing reads a half-way pose while it is off
            if (laidOut) Pose(float.MaxValue);
        }

        void LateUpdate()
        {
            if (t > Duration) return;
            t += Time.unscaledDeltaTime;
            Pose(t);
        }

        void Pose(float time)
        {
            group.alpha = EaseOut(time / fadeTime);
            if (holdInput) group.interactable = body == null || time >= bodyTime * 0.8f;
            if (body != null)
            {
                body.localScale = Vector3.one * Mathf.LerpUnclamped(bodyStartScale, 1f, EaseBack(time / bodyTime));
                body.anchoredPosition = bodyAt + Vector2.down * bodyRise * (1f - EaseOut(time / bodyTime));
            }
            for (int i = 0; parts != null && i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                float u = (time - partsStart - i * partsStep) / partTime;
                partGroups[i].alpha = EaseOut(u);
                parts[i].localScale = Vector3.one * Mathf.LerpUnclamped(partStartScale, 1f, EaseBack(u));
                parts[i].anchoredPosition = partsAt[i] + Vector2.down * partRise * (1f - EaseOut(u));
            }
        }

        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

        /// <summary>Eases out with a slight overshoot, so it settles rather than stops dead.</summary>
        static float EaseBack(float x) { x = Mathf.Clamp01(x); const float c = 1.4f; float u = x - 1f; return 1f + (c + 1f) * u * u * u + c * u * u; }
    }
}
