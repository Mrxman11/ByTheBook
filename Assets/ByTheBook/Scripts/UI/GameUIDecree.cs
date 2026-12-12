using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ByTheBook
{
    /// <summary>
    /// The Day Intro decree writes itself out one line at a time, with a quill sound.
    /// Click (or press Space / Enter) to finish the current line, then again for the next one.
    /// The "Open the gate" button appears once the whole decree has been read.
    /// Settings are on "By the Book Canvas" > Game UI, under "Day intro text".
    /// </summary>
    public partial class GameUI
    {
        [Header("Day intro text")]
        [Tooltip("Write the decree out line by line. Untick to show it all at once.")]
        public bool revealDecree = true;

        [Tooltip("Letters per second while the decree is being written.")]
        [Range(10f, 200f)] public float decreeTypingSpeed = 60f;

        [Tooltip("Shown at the bottom while the game waits for a click.")]
        public string continuePrompt = "Click to continue";

        Coroutine decreeRoutine;
        Coroutine hintRoutine;
        TextMeshProUGUI continueHint;
        bool advanceRequested;

        /// <summary>Called at the end of ShowDayIntro.</summary>
        void OnDayIntroShown()
        {
            if (decreeRoutine != null) StopCoroutine(decreeRoutine);
            decreeRoutine = null;

            if (!animate || !revealDecree)
            {
                foreach (TextMeshProUGUI text in DecreeTexts())
                    text.maxVisibleCharacters = 99999;
                SetContinueHint(false);
                SetBeginButton(true, false);
                return;
            }

            EnsureClickCatcher();
            decreeRoutine = StartCoroutine(RevealDecree());
        }

        IEnumerable<TextMeshProUGUI> DecreeTexts()
        {
            foreach (TextMeshProUGUI text in new[] { dayIntro.decreeTitleText, dayIntro.decreeBodyText, dayIntro.rulesText })
                if (text != null) yield return text;
        }

        // ---------- The reveal ----------

        IEnumerator RevealDecree()
        {
            SetBeginButton(false, false);
            SetContinueHint(false);

            // Split the decree into "beats": the title, each paragraph of the body, and each rule.
            var beats = new List<(TextMeshProUGUI text, int end)>();
            if (dayIntro.decreeTitleText != null) AddBeats(beats, dayIntro.decreeTitleText, false, false);
            if (dayIntro.decreeBodyText != null) AddBeats(beats, dayIntro.decreeBodyText, true, false);
            if (dayIntro.rulesText != null) AddBeats(beats, dayIntro.rulesText, false, true);

            // Let the screen finish fading in first.
            if (fadeScreens) yield return new WaitForSecondsRealtime(fadeInSeconds * 0.8f);

            SoundEffects sfx = Sfx;
            for (int b = 0; b < beats.Count; b++)
            {
                TextMeshProUGUI text = beats[b].text;
                int end = beats[b].end;
                advanceRequested = false;

                float shown = text.maxVisibleCharacters;
                int visible = text.maxVisibleCharacters;
                int letters = 0;
                while (visible < end && !advanceRequested)
                {
                    if (AdvancePressed()) advanceRequested = true;
                    shown += decreeTypingSpeed * Time.unscaledDeltaTime;
                    int now = Mathf.Min(end, Mathf.FloorToInt(shown));
                    for (int i = visible; i < now; i++)
                    {
                        if (!char.IsLetterOrDigit(text.textInfo.characterInfo[i].character)) continue;
                        letters++;
                        if (letters % Mathf.Max(1, sfx.lettersPerDecreeSound) == 1 || sfx.lettersPerDecreeSound <= 1)
                            sfx.PlayDecree();
                    }
                    visible = now;
                    text.maxVisibleCharacters = now;
                    yield return null;
                }
                text.maxVisibleCharacters = end;
                yield return null; // don't let the click that finished the line also skip the next one

                if (b == beats.Count - 1) break;

                // Wait for the player before writing the next line.
                advanceRequested = false;
                SetContinueHint(true);
                while (!advanceRequested)
                {
                    if (AdvancePressed()) advanceRequested = true;
                    yield return null;
                }
                SetContinueHint(false);
                yield return null;
            }

            SetContinueHint(false);
            SetBeginButton(true, true);
            decreeRoutine = null;
        }

        /// <summary>Adds reveal points for one text: its end, plus paragraph or line breaks if asked.</summary>
        static void AddBeats(List<(TextMeshProUGUI, int)> beats, TextMeshProUGUI text, bool byParagraph, bool byLine)
        {
            text.maxVisibleCharacters = 99999;
            text.ForceMeshUpdate();
            TMP_TextInfo info = text.textInfo;
            int count = info.characterCount;
            text.maxVisibleCharacters = 0;
            if (count == 0) return;

            int linesSeen = 0;
            for (int i = 0; i < count - 1; i++)
            {
                char c = info.characterInfo[i].character;
                if (c != '\n') continue;

                if (byParagraph && info.characterInfo[i + 1].character == '\n')
                    beats.Add((text, i));
                else if (byLine)
                {
                    linesSeen++;
                    // The first line is the heading ("THE CODEX TODAY"); it shows together with rule 1.
                    if (linesSeen >= 2) beats.Add((text, i));
                }
            }
            beats.Add((text, count));
        }

        bool AdvancePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                                        keyboard.numpadEnterKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
        }

        // ---------- Click anywhere ----------

        void EnsureClickCatcher()
        {
            if (dayIntro.root == null) return;
            var catcher = dayIntro.root.GetComponent<DecreeClickCatcher>();
            if (catcher == null) catcher = dayIntro.root.AddComponent<DecreeClickCatcher>();
            catcher.onClick = () => advanceRequested = true;
        }

        // ---------- Begin button and "click to continue" hint ----------

        void SetBeginButton(bool visible, bool pop)
        {
            if (dayIntro.beginButton == null) return;
            dayIntro.beginButton.gameObject.SetActive(visible);
            if (visible && pop && animate)
                StartCoroutine(PopIn(dayIntro.beginButton.transform));
        }

        void SetContinueHint(bool visible)
        {
            if (visible && continueHint == null) CreateContinueHint();
            if (continueHint == null) return;

            continueHint.gameObject.SetActive(visible);
            if (hintRoutine != null) StopCoroutine(hintRoutine);
            hintRoutine = visible ? StartCoroutine(PulseHint()) : null;
        }

        void CreateContinueHint()
        {
            // Copy the date text so the hint uses the font and color you chose for this screen,
            // and put it where the "Open the gate" button sits (the button is hidden until the end).
            if (dayIntro.root == null || dayIntro.dateText == null) return;
            continueHint = Instantiate(dayIntro.dateText, dayIntro.root.transform);
            continueHint.name = "Continue Hint (temporary)";
            continueHint.text = continuePrompt;
            continueHint.enableAutoSizing = false;
            continueHint.fontSize = 28;
            continueHint.alignment = TextAlignmentOptions.Center;
            continueHint.maxVisibleCharacters = 99999;

            RectTransform rt = continueHint.rectTransform;
            if (dayIntro.beginButton != null)
            {
                var button = (RectTransform)dayIntro.beginButton.transform;
                rt.anchorMin = button.anchorMin;
                rt.anchorMax = button.anchorMax;
                rt.offsetMin = button.offsetMin;
                rt.offsetMax = button.offsetMax;
            }
            else
            {
                rt.anchorMin = new Vector2(0.3f, 0.04f);
                rt.anchorMax = new Vector2(0.7f, 0.12f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
        }

        IEnumerator PulseHint()
        {
            Color baseColor = continueHint.color;
            float time = 0f;
            while (true)
            {
                time += Time.unscaledDeltaTime;
                Color c = baseColor;
                c.a = Mathf.Lerp(0.5f, 1f, 0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 2f / 1.6f));
                continueHint.color = c;
                yield return null;
            }
        }
    }
}
