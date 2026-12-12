using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ByTheBook
{
    /// <summary>
    /// Small code-driven animations for the game screens: travelers arriving, idling and leaving,
    /// papers lifting when you switch tabs, the stamp slamming down and the result card popping up.
    /// Tweak the timings on the "By the Book Canvas" object, in the Game UI component under "Animation".
    /// </summary>
    public partial class GameUI
    {
        [Header("Animation")]
        [Tooltip("Untick to switch every animation off.")]
        public bool animate = true;

        [Tooltip("How long a traveler takes to slide into the booth, in seconds.")]
        [Range(0.1f, 2f)] public float arrivalSeconds = 0.5f;

        [Tooltip("How far to the left the traveler starts, in pixels.")]
        public float arrivalDistance = 260f;

        [Tooltip("Letters per second when the traveler's line types out. 0 shows it all at once.")]
        [Range(0f, 200f)] public float typingSpeed = 55f;

        [Tooltip("How far the portrait bobs up and down while waiting, in pixels. 0 turns it off.")]
        [Range(0f, 12f)] public float idleBob = 4f;

        [Tooltip("Seconds for the stamp to slam onto the paper.")]
        [Range(0.05f, 1f)] public float stampSeconds = 0.25f;

        [Tooltip("Seconds to look at the stamp before the result card appears.")]
        [Range(0f, 2f)] public float stampHoldSeconds = 0.6f;

        [Tooltip("Seconds for the traveler to leave after you close the result card.")]
        [Range(0.1f, 2f)] public float exitSeconds = 0.45f;

        [Header("Screen fades")]
        [Tooltip("Fade through a dark color whenever the game changes screen.")]
        public bool fadeScreens = true;
        [Range(0.05f, 1f)] public float fadeOutSeconds = 0.18f;
        [Range(0.05f, 1f)] public float fadeInSeconds = 0.3f;
        public Color fadeColor = Palette.TopBar;

        Image fader;
        Coroutine fadeRoutine;
        bool showingAfterFade;

        RectTransform portraitRect;
        Vector2 portraitHome;
        Vector3 portraitScale = Vector3.one;
        Color portraitColor = Color.white;
        bool portraitCached;

        Coroutine arrivalRoutine;
        Coroutine idleRoutine;
        Coroutine typingRoutine;
        Coroutine documentRoutine;
        RectTransform liftingPanel;
        Vector2 liftingHome;
        GameObject deskStamp;
        bool busy;

        SoundEffects sfxCache;

        /// <summary>The scene's Sound Effects. Created automatically (with the default sounds) if there isn't one.</summary>
        SoundEffects Sfx
        {
            get
            {
                if (sfxCache == null) sfxCache = FindAnyObjectByType<SoundEffects>();
                if (sfxCache == null) sfxCache = new GameObject("Sound Effects").AddComponent<SoundEffects>();
                return sfxCache;
            }
        }

        void Start()
        {
            // Give every button the hover/press feel and click sound. Buttons that already have one keep its settings.
            foreach (Button b in GetComponentsInChildren<Button>(true))
            {
                if (b.GetComponent<ButtonFeel>() == null)
                    b.gameObject.AddComponent<ButtonFeel>();
            }
            // The paper tabs already rustle, so they skip the click.
            foreach (Button tab in new[] { desk.sealTab, desk.writTab, desk.oathTab })
            {
                ButtonFeel feel = tab != null ? tab.GetComponent<ButtonFeel>() : null;
                if (feel != null) feel.playClickSound = false;
            }
        }

        // ---------- Screen fades ----------

        /// <summary>
        /// Called at the top of each Show method. Returns true if it started a fade, which will call
        /// the same Show method again once the screen is dark.
        /// </summary>
        bool FadeFirst(Action show)
        {
            if (showingAfterFade || !animate || !fadeScreens) return false;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeThrough(show));
            return true;
        }

        Image Fader
        {
            get
            {
                if (fader != null) return fader;
                var go = new GameObject("Screen Fade (temporary)", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                fader = go.AddComponent<Image>();
                SetFade(1f); // the game starts dark and fades into the title
                return fader;
            }
        }

        void SetFade(float alpha)
        {
            Color c = fadeColor;
            c.a = alpha;
            fader.color = c;
        }

        IEnumerator FadeThrough(Action show)
        {
            Image f = Fader;
            f.gameObject.SetActive(true);
            f.transform.SetAsLastSibling();
            f.raycastTarget = true; // blocks clicks while fading

            float start = f.color.a;
            if (start < 1f)
                yield return Tween(fadeOutSeconds * (1f - start), t => SetFade(Mathf.Lerp(start, 1f, t)));

            showingAfterFade = true;
            try { show(); }
            finally { showingAfterFade = false; }

            f.transform.SetAsLastSibling();
            yield return Tween(fadeInSeconds, t => SetFade(1f - t));
            f.raycastTarget = false;
            f.gameObject.SetActive(false);
            fadeRoutine = null;
        }

        // ---------- Hooks called from GameUI.cs ----------

        /// <summary>Called at the end of ShowDesk, when a new traveler is on screen.</summary>
        void OnDeskShown()
        {
            StopDeskAnimations();
            ClearDeskStamp();
            CachePortrait();
            ResetPortrait();
            SetupCharacter(); // breathing, blinking and talking: see GameUICharacter.cs
            SetDecisionButtons(true);
            busy = false;

            if (!animate) return;
            arrivalRoutine = StartCoroutine(Arrive());
        }

        /// <summary>Called by ShowOutcome: stamp the paper first, then show the result card.</summary>
        IEnumerator StampThenShowOutcome(DecisionRecord record, int maxCitations, string nextLabel, Action onNext)
        {
            busy = true;
            SetDecisionButtons(false);
            if (typingRoutine != null)
            {
                StopCoroutine(typingRoutine);
                typingRoutine = null;
            }
            if (desk.dialogueText != null) desk.dialogueText.maxVisibleCharacters = 99999;

            yield return SlamStamp(record.Choice);
            yield return new WaitForSecondsRealtime(stampHoldSeconds);

            ShowOutcomeNow(record, maxCitations, nextLabel, onNext);
            busy = false;
            yield return PopIn(outcome.root != null ? FindCard(outcome.root.transform) : null);
            if (record.GotCitation)
                Sfx.PlayCitation();
        }

        /// <summary>Called when the result card's Next button is clicked: the traveler leaves, then the game moves on.</summary>
        void OnOutcomeNext(Decision choice, Action onNext)
        {
            if (busy) return;
            if (!animate)
            {
                onNext();
                return;
            }
            StartCoroutine(LeaveThen(choice, onNext));
        }

        /// <summary>Called by ShowDocument: the paper lifts a little as it appears.</summary>
        void AnimateDocument(GameObject panel)
        {
            if (!animate || panel == null) return;
            if (documentRoutine != null)
            {
                StopCoroutine(documentRoutine);
                if (liftingPanel != null)
                {
                    liftingPanel.localScale = Vector3.one;
                    liftingPanel.anchoredPosition = liftingHome;
                }
            }
            liftingPanel = (RectTransform)panel.transform;
            liftingHome = liftingPanel.anchoredPosition;
            documentRoutine = StartCoroutine(LiftPaper(liftingPanel, liftingHome));
        }

        // ---------- Traveler ----------

        void CachePortrait()
        {
            if (portraitCached || desk.portrait == null) return;
            portraitRect = desk.portrait.rectTransform;
            portraitHome = portraitRect.anchoredPosition;
            portraitScale = portraitRect.localScale;
            portraitColor = desk.portrait.color;
            portraitCached = true;
        }

        void ResetPortrait()
        {
            if (!portraitCached) return;
            portraitRect.anchoredPosition = portraitHome;
            portraitRect.localScale = portraitScale;
            desk.portrait.color = portraitColor;
            if (characterImage != null)
            {
                characterImage.color = Color.white;
                characterImage.rectTransform.localScale = Vector3.one;
                characterImage.rectTransform.anchoredPosition = Vector2.zero;
            }
        }

        void SetPortraitAlpha(float alpha)
        {
            Color c = portraitColor;
            c.a = portraitColor.a * alpha;
            desk.portrait.color = c;
            if (characterImage != null)
                characterImage.color = new Color(1f, 1f, 1f, alpha);
        }

        IEnumerator Arrive()
        {
            RectTransform bubble = desk.dialogueText != null ? desk.dialogueText.transform.parent as RectTransform : null;
            Vector3 bubbleScale = bubble != null ? bubble.localScale : Vector3.one;
            if (bubble != null) bubble.localScale = bubbleScale * 0.001f;
            if (desk.dialogueText != null) desk.dialogueText.maxVisibleCharacters = 0;

            // Walk up to the window (generated faces) or slide and fade the picture in (portrait art).
            if (portraitCached)
            {
                Vector2 start = new Vector2(-TravelDistance(), 0f);
                bool behindGlass = FaceIsAnimated;
                yield return Tween(arrivalSeconds, t =>
                    PlaceTraveler(Vector2.LerpUnclamped(start, Vector2.zero, EaseOutBack(t)), behindGlass ? 1f : t));
                PlaceTraveler(Vector2.zero, 1f);
            }

            // Pop the speech box, then type the line.
            if (bubble != null)
                yield return Tween(0.2f, t => bubble.localScale = bubbleScale * EaseOutBack(t));

            if (desk.dialogueText != null)
                typingRoutine = StartCoroutine(TypeOut(desk.dialogueText));

            idleRoutine = StartCoroutine(Idle());
            arrivalRoutine = null;
        }

        IEnumerator TypeOut(TextMeshProUGUI text)
        {
            text.ForceMeshUpdate();
            int total = text.textInfo.characterCount;
            if (typingSpeed <= 0f)
            {
                text.maxVisibleCharacters = total;
                yield break;
            }

            float shown = 0f;
            int visible = 0;
            int letters = 0;
            SoundEffects sfx = Sfx;
            while (shown < total)
            {
                shown += typingSpeed * Time.unscaledDeltaTime;
                int now = Mathf.Min(total, Mathf.FloorToInt(shown));
                for (int i = visible; i < now; i++)
                {
                    if (!char.IsLetterOrDigit(text.textInfo.characterInfo[i].character)) continue;
                    letters++;
                    if (letters % Mathf.Max(1, sfx.lettersPerSound) == 1 || sfx.lettersPerSound <= 1)
                    {
                        sfx.PlayTalk();
                        OpenMouthBriefly();
                    }
                }
                visible = now;
                text.maxVisibleCharacters = now;
                yield return null;
            }
            text.maxVisibleCharacters = total;
            typingRoutine = null;
        }

        IEnumerator Idle()
        {
            if (!portraitCached) yield break;
            StartBlinking();
            float time = 0f;
            while (true)
            {
                time += Time.unscaledDeltaTime;
                if (FaceIsAnimated)
                {
                    Breathe(time); // only the person moves; the photo background stays still
                }
                else if (idleBob > 0f)
                {
                    float wave = Mathf.Sin(time * 1.8f);
                    portraitRect.anchoredPosition = portraitHome + new Vector2(0f, wave * idleBob);
                    portraitRect.localScale = portraitScale * (1f + wave * 0.006f);
                }
                RenderFace(false);
                yield return null;
            }
        }

        IEnumerator LeaveThen(Decision choice, Action onNext)
        {
            busy = true;
            if (outcome.nextButton != null) outcome.nextButton.interactable = false;

            // Close the result card first, so the player watches the traveler go.
            Transform card = outcome.root != null ? FindCard(outcome.root.transform) : null;
            yield return PopOut(card);
            if (outcome.root != null) outcome.root.SetActive(false);

            StopDeskAnimations();
            if (portraitCached && desk.root != null && desk.root.activeInHierarchy)
            {
                Vector2 from = TravelerOffset();
                bool approved = choice == Decision.Approve;
                bool behindGlass = FaceIsAnimated;
                float distance = TravelDistance();
                // Approved: on through the gate (to the right). Denied: turned back (left), sinking a little.
                Vector2 to = approved ? new Vector2(distance * 1.15f, 0f) : new Vector2(-distance, -40f);
                yield return Tween(exitSeconds, t =>
                {
                    float e = t * t; // ease in
                    PlaceTraveler(Vector2.LerpUnclamped(from, to, e), behindGlass ? 1f : 1f - t);
                });
            }

            busy = false;
            onNext();
        }

        void StopDeskAnimations()
        {
            if (arrivalRoutine != null) StopCoroutine(arrivalRoutine);
            if (idleRoutine != null) StopCoroutine(idleRoutine);
            if (typingRoutine != null) StopCoroutine(typingRoutine);
            arrivalRoutine = idleRoutine = typingRoutine = null;
            StopCharacter();

            if (desk.dialogueText != null)
            {
                desk.dialogueText.maxVisibleCharacters = 99999;
                Transform bubble = desk.dialogueText.transform.parent;
                if (bubble != null && bubble.localScale.x < 0.5f) bubble.localScale = Vector3.one;
            }
        }

        // ---------- Stamp and result card ----------

        IEnumerator SlamStamp(Decision choice)
        {
            ClearDeskStamp();
            Transform documents = desk.sealPanel != null ? desk.sealPanel.transform.parent : null;
            if (documents == null || outcome.stampText == null || !animate) yield break;

            // Copy the result card's stamp text, so it uses the same font you chose for it.
            TextMeshProUGUI stamp = Instantiate(outcome.stampText, documents);
            deskStamp = stamp.gameObject;
            deskStamp.name = "Desk Stamp (temporary)";
            bool approved = choice == Decision.Approve;
            stamp.text = approved ? "APPROVED" : "DENIED";
            Color color = approved ? approveColor : denyColor;
            stamp.color = color;
            stamp.enableAutoSizing = false;
            stamp.fontSize = 110;
            stamp.characterSpacing = 6f;
            stamp.raycastTarget = false;

            RectTransform rt = stamp.rectTransform;
            rt.anchorMin = new Vector2(0.05f, 0.3f);
            rt.anchorMax = new Vector2(0.95f, 0.7f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();
            Quaternion angle = Quaternion.Euler(0f, 0f, approved ? 8f : -10f);
            rt.localRotation = angle;
            Image border = AddStampBorder(stamp, color);

            // Drop from high up, accelerating into the paper.
            yield return Tween(stampSeconds, t =>
            {
                float e = t * t * t;
                rt.localScale = Vector3.one * Mathf.Lerp(3.4f, 0.9f, e);
                Color c = color;
                c.a = Mathf.Lerp(0f, 0.95f, Mathf.Clamp01(t * 1.6f));
                stamp.color = c;
                border.color = c;
            });

            // Impact: sound, ink, and a squash that springs back.
            Sfx.PlayStamp(choice);
            SplatterInk(rt, border.rectTransform.sizeDelta, color);
            StartCoroutine(Tween(0.14f, t => rt.localScale = new Vector3(
                Mathf.LerpUnclamped(1.06f, 1f, EaseOutBack(t)), Mathf.LerpUnclamped(0.86f, 1f, EaseOutBack(t)), 1f)));

            // A strong, quick shake of the desk.
            RectTransform deskPanel = documents.parent as RectTransform;
            if (deskPanel != null)
            {
                Vector2 home = deskPanel.anchoredPosition;
                yield return Tween(0.24f, t =>
                {
                    float strength = (1f - t) * (1f - t) * 14f;
                    deskPanel.anchoredPosition = home + new Vector2(Mathf.Sin(t * 70f) * strength, Mathf.Cos(t * 55f) * strength * 0.6f);
                });
                deskPanel.anchoredPosition = home;
            }
        }

        void ClearDeskStamp()
        {
            if (deskStamp != null) Destroy(deskStamp);
            deskStamp = null;
            ClearInk();
        }

        static Transform FindCard(Transform outcomeRoot)
        {
            Transform card = outcomeRoot.Find("Card");
            return card != null ? card : (outcomeRoot.childCount > 0 ? outcomeRoot.GetChild(0) : null);
        }

        IEnumerator PopIn(Transform target)
        {
            if (!animate || target == null) yield break;
            Vector3 home = Vector3.one;
            yield return Tween(0.25f, t => target.localScale = home * Mathf.LerpUnclamped(0.85f, 1f, EaseOutBack(t)));
            target.localScale = home;
        }

        IEnumerator PopOut(Transform target)
        {
            if (target == null) yield break;
            yield return Tween(0.15f, t => target.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, t));
            target.localScale = Vector3.one;
        }

        void SetDecisionButtons(bool on)
        {
            if (desk.approveButton != null) desk.approveButton.interactable = on;
            if (desk.denyButton != null) desk.denyButton.interactable = on;
        }

        // ---------- Stamp border ----------

        static Sprite stampBorderSprite;

        /// <summary>A double rubber-stamp border with slightly patchy "ink", drawn once in code.</summary>
        static Sprite StampBorderSprite()
        {
            if (stampBorderSprite != null) return stampBorderSprite;

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Stamp Border"
            };
            var random = new System.Random(12);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                    bool ink = edge < 6 || (edge >= 9 && edge < 11); // thick outer line, thin inner line
                    byte alpha = 0;
                    if (ink)
                        alpha = (byte)(random.NextDouble() < 0.08 ? 110 : 225 + random.Next(30));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();

            stampBorderSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
            stampBorderSprite.name = "Stamp Border";
            return stampBorderSprite;
        }

        /// <summary>Puts a stamp border around a stamp text, sized to fit the word.</summary>
        Image AddStampBorder(TextMeshProUGUI text, Color color)
        {
            Transform existing = text.transform.Find("Stamp Border");
            Image border = existing != null ? existing.GetComponent<Image>() : null;
            if (border == null)
            {
                var go = new GameObject("Stamp Border", typeof(RectTransform));
                go.transform.SetParent(text.transform, false);
                border = go.AddComponent<Image>();
                border.raycastTarget = false;
            }
            border.sprite = StampBorderSprite();
            border.type = Image.Type.Sliced;

            text.ForceMeshUpdate();
            Vector2 wordSize = text.GetPreferredValues(text.text);
            RectTransform rt = border.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            float maxWidth = text.rectTransform.rect.width + 40f;
            rt.sizeDelta = new Vector2(Mathf.Min(wordSize.x + 70f, maxWidth), wordSize.y + 30f);
            border.color = color;
            return border;
        }

        // ---------- Papers ----------

        IEnumerator LiftPaper(RectTransform panel, Vector2 home)
        {
            yield return Tween(0.18f, t =>
            {
                float e = EaseOutBack(t);
                panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.96f, 1f, e);
                panel.anchoredPosition = home + new Vector2(0f, Mathf.LerpUnclamped(-14f, 0f, e));
            });
            panel.localScale = Vector3.one;
            panel.anchoredPosition = home;
            documentRoutine = null;
            liftingPanel = null;
        }

        // ---------- Tween helpers ----------

        static IEnumerator Tween(float seconds, Action<float> step)
        {
            float time = 0f;
            while (time < seconds)
            {
                time += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(time / seconds));
                yield return null;
            }
            step(1f);
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }
    }
}
