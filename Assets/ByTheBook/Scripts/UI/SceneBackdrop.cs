using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ByTheBook
{
    /// <summary>
    /// The animated Highspire backdrop behind the Title and Day Intro screens.
    /// Layers, back to front: the painting, sunbeams, light clouds, storm clouds, rain, mist, birds,
    /// a soft shade behind the title text, and a vignette. Its mood (0 gloomy .. 1 sunny) eases toward
    /// whatever GameUI sets, so the world visibly changes as the player's choices add up.
    /// GameUI creates this automatically; you don't need to add it yourself.
    /// </summary>
    public class SceneBackdrop : MonoBehaviour
    {
        const int MoodSteps = 4; // the painting is drawn at 5 moods: 0, 0.25, 0.5, 0.75, 1

        static readonly Dictionary<int, Texture2D> Paintings = new Dictionary<int, Texture2D>();
        static Texture2D lightCloudTex, stormCloudTex, mistTex, rainTex, raysTex, vignetteTex, birdTex;

        RawImage paintA, paintB, rays, lightClouds, stormClouds, rain, mist, shade, vignette;
        readonly List<RawImage> birds = new List<RawImage>();
        int shownStep = -1, fadingStep = -1;
        float fade;
        float mood = 0.5f, targetMood = 0.5f;
        bool hasMood;
        float time, birdClock;

        [Tooltip("Seconds for the world to change to a new mood.")]
        public float moodChangeSeconds = 3f;

        public static SceneBackdrop Create(Transform screenRoot, float textCenterV)
        {
            var go = new GameObject("Highspire Backdrop (temporary)", typeof(RectTransform));
            go.transform.SetParent(screenRoot, false);
            go.transform.SetAsFirstSibling(); // behind everything else on the screen
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var backdrop = go.AddComponent<SceneBackdrop>();
            backdrop.Build(textCenterV);
            return backdrop;
        }

        void Build(float textCenterV)
        {
            if (lightCloudTex == null) lightCloudTex = BackdropPainter.Clouds(512, 128, 0.48f, 1f);
            if (stormCloudTex == null) stormCloudTex = BackdropPainter.Clouds(512, 128, 0.38f, 9f);
            if (mistTex == null) mistTex = BackdropPainter.Mist(512, 96);
            if (rainTex == null) rainTex = BackdropPainter.Rain(128);
            if (raysTex == null) raysTex = BackdropPainter.Rays(256);
            if (vignetteTex == null) vignetteTex = BackdropPainter.Vignette(128);
            if (birdTex == null) birdTex = BackdropPainter.Bird();

            paintA = Layer("Painting", null, 0f, 1f);
            paintB = Layer("Painting (next mood)", null, 0f, 1f);
            paintB.color = new Color(1f, 1f, 1f, 0f);
            rays = Layer("Sunbeams", raysTex, 0f, 1f);
            lightClouds = Layer("Clouds", lightCloudTex, 0.70f, 1f);
            stormClouds = Layer("Storm Clouds", stormCloudTex, 0.66f, 1f);
            rain = Layer("Rain", rainTex, 0f, 1f);
            rain.uvRect = new Rect(0f, 0f, 5f, 3f); // repeat the small rain tile across the screen
            mist = Layer("Mist", mistTex, 0f, 0.35f);
            for (int i = 0; i < 5; i++)
            {
                RawImage bird = Layer("Bird", birdTex, 0f, 0f);
                bird.rectTransform.anchorMin = bird.rectTransform.anchorMax = new Vector2(0f, 0f);
                bird.rectTransform.sizeDelta = new Vector2(22f, 11f);
                bird.color = new Color(0.15f, 0.15f, 0.2f, 0f);
                birds.Add(bird);
            }
            shade = Layer("Text Shade", BackdropPainter.TextShade(128, textCenterV), 0f, 1f);
            shade.color = new Color(0f, 0f, 0f, 0.30f);
            vignette = Layer("Vignette", vignetteTex, 0f, 1f);
            vignette.color = new Color(0f, 0f, 0f, 0.42f);
        }

        RawImage Layer(string name, Texture texture, float bottom, float top)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            RectTransform rt = image.rectTransform;
            rt.anchorMin = new Vector2(0f, bottom);
            rt.anchorMax = new Vector2(1f, top);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return image;
        }

        /// <summary>Sets the mood. The first time it snaps; after that the world eases into it.</summary>
        public void SetMood(float warmth, bool instant = false)
        {
            targetMood = Mathf.Clamp01(warmth);

            // Paint every mood between here and there now (the screen is faded out), so the change never stutters.
            int from = hasMood ? Step(mood) : Step(targetMood), to = Step(targetMood);
            for (int s = Mathf.Min(from, to); s <= Mathf.Max(from, to); s++)
                Painting(s);

            if (!hasMood || instant)
            {
                mood = targetMood;
                hasMood = true;
                shownStep = Step(mood);
                paintA.texture = Painting(shownStep);
                paintB.color = new Color(1f, 1f, 1f, 0f);
                fadingStep = -1;
            }
            ApplyMood();
        }

        static int Step(float m) => Mathf.RoundToInt(m * MoodSteps);

        static Texture2D Painting(int step)
        {
            if (Paintings.TryGetValue(step, out Texture2D tex) && tex != null) return tex;
            tex = BackdropPainter.Paint(step / (float)MoodSteps);
            Paintings[step] = tex;
            return tex;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            time += dt;

            // Ease toward the target mood.
            if (!Mathf.Approximately(mood, targetMood))
            {
                mood = Mathf.MoveTowards(mood, targetMood, dt / Mathf.Max(0.1f, moodChangeSeconds));
                ApplyMood();
            }

            // Cross-fade to the painting for the new mood.
            int wanted = Step(mood);
            if (wanted != shownStep && fadingStep != wanted)
            {
                fadingStep = wanted;
                fade = 0f;
                paintB.texture = Painting(wanted);
            }
            if (fadingStep >= 0)
            {
                fade = Mathf.MoveTowards(fade, 1f, dt / 1.2f);
                paintB.color = new Color(1f, 1f, 1f, fade);
                if (fade >= 1f)
                {
                    paintA.texture = paintB.texture;
                    shownStep = fadingStep;
                    fadingStep = -1;
                    paintB.color = new Color(1f, 1f, 1f, 0f);
                }
            }

            // Drift.
            Scroll(lightClouds, 0.006f * dt, 0f);
            Scroll(stormClouds, 0.013f * dt, 0f);
            Scroll(mist, -0.01f * dt, 0f);
            Scroll(rain, 0.35f * dt, 1.4f * dt);
            Color r = rays.color;
            r.a = 0.28f * mood * mood * (0.85f + 0.15f * Mathf.Sin(time * 0.7f));
            rays.color = r;

            UpdateBirds(dt);
        }

        void ApplyMood()
        {
            float w = mood;
            rays.color = new Color(1f, 0.95f, 0.8f, 0.28f * w * w);
            Color light = Color.Lerp(new Color(.55f, .57f, .62f), new Color(1f, .97f, .92f), w);
            light.a = Mathf.Lerp(0.75f, 0.9f, w);
            lightClouds.color = light;
            stormClouds.color = new Color(.22f, .23f, .27f, Mathf.Pow(1f - w, 1.5f) * 0.92f);
            rain.color = new Color(.7f, .74f, .8f, 0.32f * Mathf.Max(0f, 1f - w / 0.4f));
            Color mistColor = Color.Lerp(new Color(.40f, .42f, .47f), new Color(.95f, .93f, .88f), w);
            mistColor.a = 0.45f;
            mist.color = mistColor;
        }

        static void Scroll(RawImage image, float dx, float dy)
        {
            Rect uv = image.uvRect;
            uv.x = Mathf.Repeat(uv.x + dx, 1f);
            uv.y = Mathf.Repeat(uv.y + dy, 1f);
            image.uvRect = uv;
        }

        /// <summary>A small flock crosses the sky now and then, but only in fair weather.</summary>
        void UpdateBirds(float dt)
        {
            RectTransform area = (RectTransform)transform;
            float width = area.rect.width, height = area.rect.height;
            birdClock += dt;
            const float crossing = 26f; // seconds to cross the screen
            float visibility = Mathf.Clamp01((mood - 0.5f) / 0.25f);
            for (int i = 0; i < birds.Count; i++)
            {
                RawImage bird = birds[i];
                float t = (birdClock / crossing + i * 0.015f) % 1.3f; // the extra 0.3 is a pause between flocks
                float x = Mathf.Lerp(-0.05f, 1.05f, t) * width - i * 26f;
                float y = height * (0.80f + 0.02f * Mathf.Sin(i * 1.7f)) + (i % 2) * 14f + Mathf.Sin(time * 0.9f + i) * 4f;
                bird.rectTransform.anchoredPosition = new Vector2(x, y);
                float flap = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(time * 6f + i * 1.3f));
                bird.rectTransform.localScale = new Vector3(1f, flap, 1f);
                Color c = bird.color;
                c.a = visibility * 0.75f * (t < 1.05f ? 1f : 0f);
                bird.color = c;
            }
        }
    }
}
