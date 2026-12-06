using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gloomdelve
{
    /// <summary>
    /// The one way from one scene to another (a level, the village, the menu): the screen fades to dark, the change
    /// is made and the new scene loads while nothing can be seen, then the screen clears. The game's clock runs again
    /// on the way (no scene opens stood still). From the menu into the game it is the loading screen instead
    /// (LoadingScreen). Test runs change at once. Nothing calls SceneManager.LoadScene but this.
    /// </summary>
    public static class SceneChange
    {
        /// <summary>The usual pace: the fade to dark, the hold in the dark, the fade back in (seconds).</summary>
        public const float OutTime = 0.45f, HoldTime = 0.3f, InTime = 0.65f;

        /// <summary>A change is under way: doors, buttons and deaths do not start another meanwhile.</summary>
        public static bool Busy => ScreenFade.Busy || LoadingScreen.Busy;

        /// <summary>Goes to 'scene' at the usual pace; 'before' runs in the dark, just before the scene is loaded.</summary>
        public static void To(string scene, Action before = null) => To(scene, OutTime, HoldTime, InTime, before);

        /// <summary>Goes to 'scene' at a pace of its own (the night ending, the ending's long fade).</summary>
        public static void To(string scene, float outTime, float hold, float inTime, Action before = null)
        {
            if (Instant) { Load(scene, before); return; }
            if (Busy) return;
            ScreenFade.Through(() => Load(scene, before), outTime, hold, inTime);
        }

        /// <summary>Goes to 'scene' at once, for a caller that has already covered the screen itself (the Sunstone's light).</summary>
        public static void Covered(string scene, Action before = null) => Load(scene, before);

        /// <summary>From the menu into the game: through the loading screen (a tip, a line that fills).</summary>
        public static void ThroughLoading(string scene, Action before = null)
        {
            if (Instant || LoadingScreen.Instance == null) { Load(scene, before); return; }
            if (Busy) return;
            LoadingScreen.Load(scene, before);
        }

        /// <summary>Tests (and the command-line shortcuts they use) do not wait on fades.</summary>
        static bool Instant => ScenarioRunner.Active || AutoTest.Active;

        static void Load(string scene, Action before)
        {
            Time.timeScale = 1f;
            before?.Invoke();
            SceneManager.LoadScene(scene);
        }
    }
}
