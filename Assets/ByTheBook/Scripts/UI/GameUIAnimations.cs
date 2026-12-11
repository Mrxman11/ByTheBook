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

        // ---------- Hooks called from GameUI.cs ----------

        /// <summary>Called at the end of ShowDesk, when a new traveler is on screen.</summary>
        void OnDeskShown()
        {
            StopDeskAnimations();
            ClearDeskStamp();
            CachePortrait();
            ResetPortrait();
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
        }

        void SetPortraitAlpha(float alpha)
        {
            Color c = portraitColor;
            c.a = portraitColor.a * alpha;
            desk.portrait.color = c;
        }

        IEnumerator Arrive()
        {
            RectTransform bubble = desk.dialogueText != null ? desk.dialogueText.transform.parent as RectTransform : null;
            Vector3 bubbleScale = bubble != null ? bubble.localScale : Vector3.one;
            if (bubble != null) bubble.localScale = bubbleScale * 0.001f;
            if (desk.dialogueText != null) desk.dialogueText.maxVisibleCharacters = 0;

            // Slide and fade the portrait in.
            if (portraitCached)
            {
                Vector2 start = portraitHome + new Vector2(-arrivalDistance, 0f);
                yield return Tween(arrivalSeconds, t =>
                {
                    portraitRect.anchoredPosition = Vector2.LerpUnclamped(start, portraitHome, EaseOutBack(t));
                    SetPortraitAlpha(t);
                });
                ResetPortrait();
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
                        sfx.PlayTalk();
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
            if (!portraitCached || idleBob <= 0f) yield break;
            float time = 0f;
            while (true)
            {
                time += Time.unscaledDeltaTime;
                float wave = Mathf.Sin(time * 1.8f);
                portraitRect.anchoredPosition = portraitHome + new Vector2(0f, wave * idleBob);
                portraitRect.localScale = portraitScale * (1f + wave * 0.006f);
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
                Vector2 from = portraitRect.anchoredPosition;
                bool approved = choice == Decision.Approve;
                // Approved: on through the gate (to the right). Denied: turned back (left), sinking a little.
                Vector2 to = portraitHome + (approved ? new Vector2(arrivalDistance * 1.3f, 0f) : new Vector2(-arrivalDistance, -40f));
                yield return Tween(exitSeconds, t =>
                {
                    float e = t * t; // ease in
                    portraitRect.anchoredPosition = Vector2.LerpUnclamped(from, to, e);
                    SetPortraitAlpha(1f - t);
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

            yield return Tween(stampSeconds, t =>
            {
                float e = t * t;
                rt.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, e);
                Color c = color;
                c.a = Mathf.Lerp(0f, 0.9f, t);
                stamp.color = c;
                border.color = c;
            });
            Sfx.PlayStamp(choice);

            // A tiny shake of the desk when it lands.
            RectTransform deskPanel = documents.parent as RectTransform;
            if (deskPanel != null)
            {
                Vector2 home = deskPanel.anchoredPosition;
                yield return Tween(0.15f, t =>
                {
                    float strength = (1f - t) * 6f;
                    deskPanel.anchoredPosition = home + new Vector2(Mathf.Sin(t * 60f) * strength, Mathf.Cos(t * 50f) * strength * 0.5f);
                });
                deskPanel.anchoredPosition = home;
            }
        }

        void ClearDeskStamp()
        {
            if (deskStamp != null) Destroy(deskStamp);
            deskStamp = null;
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
