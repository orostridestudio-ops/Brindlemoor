using UnityEngine;
using UnityEngine.UI;

namespace Gloomdelve
{
    /// <summary>
    /// The Challenge list: a boss is open there only once it has been met on the mountain (SaveSystem.BossMet). A row
    /// not yet open keeps its place in its area's group, but dark: a lock in place of the boss's badge, "???" for its
    /// name, no best time. It can still be gone over with the keys (to see how many are left to meet); pressed, it only
    /// says no. Used by the main menu's list and by the one on the pause screen of a Challenge fight.
    /// </summary>
    public static class ChallengeLocks
    {
        /// <summary>What a row looked like as built, kept to put it back once its boss is met.</summary>
        class Row : MonoBehaviour
        {
            public string label;
            public Sprite badge;
            public bool locked;
        }

        static readonly Color Dark = new Color(0.32f, 0.3f, 0.36f, 1f);

        /// <summary>Shows each row open or locked, as its boss has been met or not.</summary>
        public static void Show(Button[] rows, string[] names, Sprite lockIcon)
        {
            if (rows == null || names == null) return;
            for (int i = 0; i < rows.Length && i < names.Length; i++)
            {
                var b = rows[i];
                if (b == null) continue;
                var r = b.GetComponent<Row>();
                var label = b.transform.Find("Label") != null ? b.transform.Find("Label").GetComponent<TMPro.TMP_Text>() : null;
                var badge = b.transform.Find("Badge") != null ? b.transform.Find("Badge").GetComponent<Image>() : null;
                if (r == null)
                {
                    r = b.gameObject.AddComponent<Row>();
                    r.label = label != null ? label.text : "";
                    r.badge = badge != null ? badge.sprite : null;
                }
                bool locked = !SaveSystem.BossMet(names[i]);
                r.locked = locked;
                if (label != null) label.text = locked ? "???" : r.label;
                if (badge != null) badge.sprite = locked && lockIcon != null ? lockIcon : r.badge;
                foreach (var img in b.GetComponentsInChildren<Image>(true))
                    if (img.name == "Banner" || img.name == "Chevron") img.color = locked ? Dark : Color.white;      // (the lock itself stays bright: plain on the dark row)
                if (label != null) label.color = Color.white;      // ("???" as plain as a name: only the banner goes dark)
                var plate = b.transform.Find("BestPlate");
                if (plate != null && locked) plate.gameObject.SetActive(false);
            }
        }

        /// <summary>The row's boss has not been met: a press only says no.</summary>
        public static bool Locked(Button row)
        {
            var r = row != null ? row.GetComponent<Row>() : null;
            if (r == null || !r.locked) return false;
            Sfx.PlayUI("error", 0.7f);
            return true;
        }
    }
}
