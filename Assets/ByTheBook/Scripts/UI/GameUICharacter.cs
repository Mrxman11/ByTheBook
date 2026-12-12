using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ByTheBook
{
    /// <summary>
    /// Brings the traveler in the booth to life: they breathe, blink and move their mouth while talking.
    /// Half-orcs blink slowly, one eye at a time.
    ///
    /// With the generated placeholder faces this all works automatically: the photo background stays still
    /// and only the person moves. With your own portrait art, add "Eyes Closed" and "Mouth Open" versions
    /// on the traveler's asset to get blinking and talking; otherwise the picture gently bobs as before.
    /// Settings are on "By the Book Canvas" > Game UI, under "Character".
    /// </summary>
    public partial class GameUI
    {
        [Header("Character")]
        public bool blinking = true;
        [Tooltip("Open and close the traveler's mouth while their line types out.")]
        public bool talkingMouth = true;
        [Tooltip("How much the traveler rises and falls as they breathe (placeholder faces only).")]
        [Range(0f, 0.04f)] public float breathAmount = 0.012f;

        Image characterImage;
        bool generatedFace;
        int leftEye, rightEye;
        float mouthOpenUntil;
        Coroutine blinkRoutine;
        Sprite shownFace;

        bool FaceIsAnimated => generatedFace && characterImage != null;

        /// <summary>Called when a traveler reaches the desk: splits a generated face into a still backdrop and a moving person.</summary>
        void SetupCharacter()
        {
            leftEye = rightEye = PortraitPainter.EyeOpen;
            mouthOpenUntil = 0f;
            shownFace = null;
            if (desk.portrait == null || current == null) return;

            generatedFace = current.portrait == null;
            SetupWindow();          // see GameUIFrames.cs
            SetupPassportPhoto();

            if (characterImage == null)
            {
                var go = new GameObject("Character (temporary)", typeof(RectTransform));
                go.transform.SetParent(WindowView(), false); // stands behind the window glass
                characterImage = go.AddComponent<Image>();
                characterImage.preserveAspect = true;
                characterImage.raycastTarget = false;
                RectTransform rt = characterImage.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0f); // breathe from the shoulders up
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }

            characterImage.rectTransform.localScale = Vector3.one;
            characterImage.rectTransform.anchoredPosition = Vector2.zero;
            characterImage.color = Color.white;
            characterImage.enabled = generatedFace;
            if (generatedFace)
                desk.portrait.sprite = PortraitPainter.Backdrop();

            RenderFace(true);
        }

        void Breathe(float time)
        {
            float wave = Mathf.Sin(time * 1.6f);
            characterImage.rectTransform.localScale = new Vector3(1f, 1f + wave * breathAmount, 1f);
        }

        /// <summary>Shows the right picture for the current eyes and mouth. Only swaps when something changed.</summary>
        void RenderFace(bool force)
        {
            if (desk.portrait == null || current == null) return;
            bool mouthOpen = talkingMouth && Time.unscaledTime < mouthOpenUntil;

            Sprite face;
            if (generatedFace)
            {
                face = PortraitPainter.Generate(current.portraitSeed, false, current.race, leftEye, rightEye, mouthOpen, true);
            }
            else
            {
                face = current.portrait;
                bool eyesShut = leftEye == PortraitPainter.EyeClosed || rightEye == PortraitPainter.EyeClosed;
                if (eyesShut && current.portraitEyesClosed != null) face = current.portraitEyesClosed;
                else if (mouthOpen && current.portraitMouthOpen != null) face = current.portraitMouthOpen;
            }

            if (!force && face == shownFace) return;
            shownFace = face;
            if (generatedFace && characterImage != null) characterImage.sprite = face;
            else desk.portrait.sprite = face;
        }

        /// <summary>Called with each speech sound.</summary>
        void OpenMouthBriefly()
        {
            mouthOpenUntil = Time.unscaledTime + 0.09f;
        }

        void StartBlinking()
        {
            if (blinkRoutine != null) StopCoroutine(blinkRoutine);
            blinkRoutine = blinking ? StartCoroutine(BlinkLoop()) : null;
        }

        void StopCharacter()
        {
            if (blinkRoutine != null) StopCoroutine(blinkRoutine);
            blinkRoutine = null;
            leftEye = rightEye = PortraitPainter.EyeOpen;
            mouthOpenUntil = 0f;
            if (characterImage != null) characterImage.rectTransform.localScale = Vector3.one;
            RenderFace(true);
        }

        IEnumerator BlinkLoop()
        {
            bool halfOrc = current != null && current.race == Race.HalfOrc;
            while (true)
            {
                yield return new WaitForSecondsRealtime(halfOrc ? UnityEngine.Random.Range(3.5f, 7f) : UnityEngine.Random.Range(2.5f, 6f));

                if (halfOrc)
                {
                    // A slow, deliberate blink, one eye and then the other.
                    yield return OneEyeBlink(true);
                    yield return new WaitForSecondsRealtime(0.2f);
                    yield return OneEyeBlink(false);
                }
                else
                {
                    yield return QuickBlink();
                    if (UnityEngine.Random.value < 0.2f)
                    {
                        yield return new WaitForSecondsRealtime(0.12f);
                        yield return QuickBlink();
                    }
                }
            }
        }

        IEnumerator QuickBlink()
        {
            leftEye = rightEye = PortraitPainter.EyeHalf;
            yield return new WaitForSecondsRealtime(0.04f);
            leftEye = rightEye = PortraitPainter.EyeClosed;
            yield return new WaitForSecondsRealtime(0.07f);
            leftEye = rightEye = PortraitPainter.EyeHalf;
            yield return new WaitForSecondsRealtime(0.04f);
            leftEye = rightEye = PortraitPainter.EyeOpen;
        }

        IEnumerator OneEyeBlink(bool left)
        {
            SetEye(left, PortraitPainter.EyeHalf);
            yield return new WaitForSecondsRealtime(0.12f);
            SetEye(left, PortraitPainter.EyeClosed);
            yield return new WaitForSecondsRealtime(0.3f);
            SetEye(left, PortraitPainter.EyeHalf);
            yield return new WaitForSecondsRealtime(0.12f);
            SetEye(left, PortraitPainter.EyeOpen);
        }

        void SetEye(bool left, int state)
        {
            if (left) leftEye = state;
            else rightEye = state;
        }
    }
}
