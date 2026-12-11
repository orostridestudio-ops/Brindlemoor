using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gloomdelve
{
    public static class UIUtil
    {
        public static void Select(Selectable s)
        {
            if (s == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(s.gameObject);
        }

        /// <summary>The same words with their first letter a capital (descriptions are written small in the data: "points to the exit").</summary>
        public static string Cap(string s)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            // (only a description that begins with a letter: "+3 bombs", a button picture or a tag are left as they are)
            int at = 0;
            while (at < s.Length && char.IsWhiteSpace(s[at])) at++;
            if (at < s.Length && char.IsLower(s[at])) return s.Substring(0, at) + char.ToUpperInvariant(s[at]) + s.Substring(at + 1);
            return s;
        }

        /// <summary>A name written all in capitals ("MOSSROOT CAVERNS") as a heading is written: each word with a capital
        /// first ("Mossroot Caverns"), the little joining words small (of, the, a...) unless they come first. Words with a
        /// small letter in them are left as they are.</summary>
        public static string TitleCase(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var words = s.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (w.Length == 0 || w != w.ToUpperInvariant()) continue;
                string low = w.ToLowerInvariant();
                bool small = i > 0 && (low == "of" || low == "the" || low == "a" || low == "an" || low == "and" || low == "to" || low == "in" || low == "on");
                words[i] = small ? low : char.ToUpperInvariant(low[0]) + low.Substring(1);
            }
            return string.Join(" ", words);
        }

        public static string FormatTime(float t)
        {
            if (t < 0f) return "--:--";
            int m = (int)(t / 60f);
            float s = t - m * 60f;
            return $"{m:00}:{s:00.0}";
        }

        public static void Wire(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b == null) return;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => { Sfx.PlayUI("menu_select"); a(); });
        }
    }
}
