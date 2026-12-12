using UnityEngine;

namespace ByTheBook
{
    /// <summary>
    /// Puts the animated Highspire backdrop behind the Title and Day Intro screens, in the mood GameManager sets:
    /// sunny when the player has shown mercy, gloomy when they've gone strictly by the book.
    /// Settings are on "By the Book Canvas" > Game UI, under "Backdrop".
    /// </summary>
    public partial class GameUI
    {
        [Header("Backdrop")]
        [Tooltip("Show the animated Highspire scene behind the Title and Day Intro screens.")]
        public bool sceneBackdrop = true;

        SceneBackdrop titleBackdrop, dayIntroBackdrop;
        float worldMood = 0.6f;

        /// <summary>0 = gloomy, 1 = sunny. Used the next time a backdrop screen is shown.</summary>
        public void SetMood(float warmth)
        {
            worldMood = Mathf.Clamp01(warmth);
        }

        void ShowBackdrop(GameObject screenRoot, ref SceneBackdrop backdrop, float textCenterV)
        {
            if (screenRoot == null) return;
            if (!sceneBackdrop)
            {
                if (backdrop != null) backdrop.gameObject.SetActive(false);
                return;
            }
            if (backdrop == null) backdrop = SceneBackdrop.Create(screenRoot.transform, textCenterV);
            backdrop.gameObject.SetActive(true);
            backdrop.SetMood(worldMood);
        }
    }
}
