using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Gloomdelve
{
    /// <summary>
    /// Choosing the way (RunPlan.Choice): before each area of a run - out of the village gate, through a boss arena's
    /// door - three cards, one for each area offered: its emblem and its name. The player moves between them and picks one (the jump or interact button, or a click). The game stands
    /// still meanwhile. In the tests a card is picked at once (the first) unless a scenario drives the screen itself.
    /// </summary>
    public class AreaChoiceScreen : MonoBehaviour
    {
        public GameObject root;
        public TMPro.TMP_Text title, hint;
        public Button[] cards;
        [Tooltip("Each card's emblem picture.")] public Image[] banners;
        public TMPro.TMP_Text[] names;
        [Tooltip("Each area's emblem (UI/areacard_*), by the area's name in bannerAreas.")]
        public Sprite[] bannerSprites;
        public string[] bannerAreas;

        /// <summary>Tests: a scenario that works the screen by key input sets this; otherwise a test run takes the first card.</summary>
        public static bool DrivenByTest;

        readonly List<AreaConfig> offers = new List<AreaConfig>();
        Action<AreaConfig> onPick;
        bool open;
        float openedAt, savedScale = 1f;

        public bool IsOpen => open;
        public IReadOnlyList<AreaConfig> Offers => offers;

        void Awake() { if (root != null) root.SetActive(false); }

        public void Show(int slot, List<AreaConfig> choices, Action<AreaConfig> pick)
        {
            offers.Clear(); offers.AddRange(choices);
            onPick = pick;
            if (offers.Count == 0) { pick?.Invoke(null); return; }
            if ((AutoTest.Active || ScenarioRunner.Active) && !DrivenByTest) { pick?.Invoke(offers[0]); return; }
            open = true;
            savedScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            openedAt = Time.unscaledTime;
            root.SetActive(true);       // (it comes up the way every screen does: PopupMotion - the dark, then the cards)
            if (title != null) title.text = slot == 0 ? "WHERE DOES THE NIGHT TAKE YOU?" : "WHICH WAY NOW?";
            if (hint != null) hint.text = "Choose with [move], go with [jump]";
            for (int i = 0; i < cards.Length; i++)
            {
                bool on = i < offers.Count;
                cards[i].gameObject.SetActive(on);
                if (!on) continue;
                var a = offers[i];
                if (names != null && i < names.Length && names[i] != null) names[i].text = a.displayName;
                if (banners != null && i < banners.Length && banners[i] != null)
                {
                    var sp = BannerOf(a);
                    banners[i].sprite = sp;
                    banners[i].enabled = sp != null;
                }
                int k = i;
                cards[i].onClick.RemoveAllListeners();
                cards[i].onClick.AddListener(() => Pick(k));
            }
            UIUtil.Select(cards[0]);
            Sfx.PlayUI("shop_open", 0.6f);
        }

        Sprite BannerOf(AreaConfig a)
        {
            for (int i = 0; bannerAreas != null && i < bannerAreas.Length && i < bannerSprites.Length; i++)
                if (bannerAreas[i] == a.displayName) return bannerSprites[i];
            return null;
        }

        /// <summary>Picks the card at 'i' (a click, or the button on the card in focus).</summary>
        public void Pick(int i)
        {
            if (!open || i < 0 || i >= offers.Count) return;
            if (Time.unscaledTime - openedAt < 0.35f) return;      // (the press that opened it is not also a pick)
            open = false;
            Time.timeScale = savedScale;
            Sfx.PlayUI("door");
            var dir = GameDirector.Instance;
            if (dir != null && dir.input != null) dir.input.ClearLatches();
            onPick?.Invoke(offers[i]);
            // the pick leads into another area: the cards stay up until the dark covers them (nothing under them shows
            // again on the way, such as the level's numbers); otherwise they go at once
            if (!SceneChange.Busy) root.SetActive(false);
        }

        /// <summary>The card in focus (tests).</summary>
        public int Focused
        {
            get
            {
                var es = UnityEngine.EventSystems.EventSystem.current;
                for (int i = 0; es != null && i < cards.Length; i++) if (es.currentSelectedGameObject == cards[i].gameObject) return i;
                return -1;
            }
        }
    }
}
