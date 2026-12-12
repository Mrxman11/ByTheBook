using UnityEngine;
using UnityEngine.UI;

namespace ByTheBook
{
    /// <summary>
    /// Frames for the two faces on the desk:
    /// the booth portrait becomes a wooden window the traveler walks up to,
    /// and the Traveler's Seal portrait becomes a passport photo (white border, shadow, embossed seal, slight tilt).
    /// Both are drawn in code; drop your own sprites into the slots on Game UI > "Frames" to replace them.
    /// </summary>
    public partial class GameUI
    {
        [Header("Frames")]
        [Tooltip("Show the booth traveler through a wooden window.")]
        public bool windowFrame = true;
        [Tooltip("Optional: your own window art (a square image, transparent where the glass is). Empty = the built-in window.")]
        public Sprite windowFrameSprite;
        [Tooltip("Style the Traveler's Seal portrait as a passport photo.")]
        public bool passportPhoto = true;
        [Tooltip("Optional: your own photo border (a sliced sprite). Empty = the built-in white border.")]
        public Sprite photoBorderSprite;
        [Tooltip("Optional: your own embossed seal for the photo's corner. Empty = the built-in seal.")]
        public Sprite photoSealSprite;
        [Tooltip("Tilt of the passport photo, in degrees.")]
        [Range(-8f, 8f)] public float photoTilt = -2f;
        public Color photoSealColor = new Color(0.36f, 0.27f, 0.55f, 0.55f);

        RectTransform windowView;
        Image windowImage;
        float windowSize = 300f;

        Image photoBorder, photoSeal, photoShadow;
        bool photoStyled;

        static Sprite builtInWindow, builtInBorder, builtInSeal, solidSquare;

        // ---------- Booth window ----------

        /// <summary>The square, clipped "glass" area the traveler stands behind. Created once, under the booth portrait.</summary>
        RectTransform WindowView()
        {
            if (windowView != null) return windowView;

            var view = new GameObject("Window View (temporary)", typeof(RectTransform));
            view.transform.SetParent(desk.portrait.transform, false);
            windowView = (RectTransform)view.transform;
            windowView.anchorMin = windowView.anchorMax = new Vector2(0.5f, 0.5f);
            view.AddComponent<RectMask2D>(); // the traveler is hidden outside the window

            var frame = new GameObject("Window Frame (temporary)", typeof(RectTransform));
            frame.transform.SetParent(desk.portrait.transform, false); // after the view, so it draws on top
            windowImage = frame.AddComponent<Image>();
            windowImage.raycastTarget = false;
            windowImage.preserveAspect = true;
            RectTransform rt = windowImage.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            return windowView;
        }

        /// <summary>Sizes the window to the portrait's square and shows or hides the frame.</summary>
        void SetupWindow()
        {
            if (desk.portrait == null) return;
            WindowView();
            RectTransform portrait = desk.portrait.rectTransform;
            windowSize = Mathf.Min(portrait.rect.width, portrait.rect.height);
            windowView.sizeDelta = new Vector2(windowSize, windowSize);
            windowView.anchoredPosition = Vector2.zero;

            windowImage.rectTransform.sizeDelta = new Vector2(windowSize, windowSize);
            windowImage.rectTransform.anchoredPosition = Vector2.zero;
            windowImage.transform.SetAsLastSibling();
            windowImage.sprite = windowFrameSprite != null ? windowFrameSprite : BuiltInWindow();
            windowImage.enabled = windowFrame;
        }

        /// <summary>How far the traveler walks to get in or out of view.</summary>
        float TravelDistance() => FaceIsAnimated ? windowSize : arrivalDistance;

        /// <summary>Moves the traveler: behind the window for generated faces, or the whole picture for portrait art.</summary>
        void PlaceTraveler(Vector2 offset, float alpha)
        {
            if (FaceIsAnimated)
            {
                characterImage.rectTransform.anchoredPosition = offset;
                characterImage.color = new Color(1f, 1f, 1f, alpha);
            }
            else if (portraitCached)
            {
                portraitRect.anchoredPosition = portraitHome + offset;
                SetPortraitAlpha(alpha);
            }
        }

        Vector2 TravelerOffset() => FaceIsAnimated
            ? characterImage.rectTransform.anchoredPosition
            : (portraitCached ? portraitRect.anchoredPosition - portraitHome : Vector2.zero);

        // ---------- Passport photo ----------

        void SetupPassportPhoto()
        {
            if (desk.sealPortrait == null) return;
            RectTransform photo = desk.sealPortrait.rectTransform;

            if (!passportPhoto)
            {
                if (photoBorder != null) photoBorder.enabled = false;
                if (photoSeal != null) photoSeal.enabled = false;
                if (photoShadow != null) photoShadow.enabled = false;
                if (photoStyled) photo.localRotation = Quaternion.identity;
                return;
            }

            float size = Mathf.Min(photo.rect.width, photo.rect.height);

            if (photoShadow == null)
            {
                // A soft shadow behind the photo, as a sibling placed just before it.
                photoShadow = NewSquare(photo.parent, "Photo Shadow (temporary)");
                photoShadow.transform.SetSiblingIndex(photo.GetSiblingIndex());
                RectTransform srt = photoShadow.rectTransform;
                srt.anchorMin = photo.anchorMin;
                srt.anchorMax = photo.anchorMax;
                srt.offsetMin = photo.offsetMin;
                srt.offsetMax = photo.offsetMax;
            }
            photoShadow.enabled = true;
            photoShadow.sprite = SolidSquare();
            photoShadow.preserveAspect = true;
            photoShadow.color = new Color(0f, 0f, 0f, 0.28f);
            photoShadow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, photoTilt);
            photoShadow.rectTransform.anchoredPosition = photo.anchoredPosition + new Vector2(7f, -7f);

            if (photoBorder == null)
            {
                photoBorder = NewSquare(photo, "Photo Border (temporary)");
                photoBorder.type = Image.Type.Sliced;
            }
            photoBorder.enabled = true;
            photoBorder.sprite = photoBorderSprite != null ? photoBorderSprite : BuiltInBorder();
            photoBorder.color = Color.white;
            SizeSquare(photoBorder.rectTransform, size, Vector2.zero);

            if (photoSeal == null)
                photoSeal = NewSquare(photo, "Photo Seal (temporary)");
            photoSeal.enabled = true;
            photoSeal.sprite = photoSealSprite != null ? photoSealSprite : BuiltInSeal();
            photoSeal.color = photoSealColor;
            float sealSize = size * 0.42f;
            SizeSquare(photoSeal.rectTransform, sealSize, new Vector2(size * 0.5f - sealSize * 0.25f, -size * 0.5f + sealSize * 0.25f));
            photoSeal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 14f);

            photo.localRotation = Quaternion.Euler(0f, 0f, photoTilt);
            if (desk.sealPortrait.color == Color.white)
                desk.sealPortrait.color = new Color(0.97f, 0.94f, 0.88f); // a faint aged-photo warmth
            photoStyled = true;
        }

        static Image NewSquare(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        static void SizeSquare(RectTransform rt, float size, Vector2 position)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = position;
        }

        // ---------- Built-in art, drawn once ----------

        static Sprite SolidSquare()
        {
            if (solidSquare != null) return solidSquare;
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "Solid Square" };
            var pixels = new Color32[16];
            for (int i = 0; i < 16; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            solidSquare = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return solidSquare;
        }

        /// <summary>A wooden window: arched glass, a frame with a little grain, a sill, and a faint reflection.</summary>
        static Sprite BuiltInWindow()
        {
            if (builtInWindow != null) return builtInWindow;
            const int size = 256;
            const float side = 20f, bottom = 34f;          // frame thickness at the sides/top and the sill
            float glassLeft = side, glassRight = size - side;
            float radius = (glassRight - glassLeft) * 0.5f;
            float centerX = size * 0.5f;
            float archBase = size - side - radius;        // where the straight sides meet the arch

            Color32 wood = new Color32(110, 76, 47, 255), woodDark = new Color32(70, 46, 28, 255),
                woodLight = new Color32(148, 108, 70, 255), clear = new Color32(0, 0, 0, 0);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Distance inside the glass opening (negative = outside it, in the wood).
                    float inside;
                    if (y <= archBase)
                        inside = Mathf.Min(Mathf.Min(x - glassLeft, glassRight - x), y - bottom);
                    else
                        inside = Mathf.Min(radius - Vector2.Distance(new Vector2(x, y), new Vector2(centerX, archBase)), y - bottom);

                    Color32 c;
                    if (inside >= 0f)
                    {
                        c = clear;
                        // Two faint diagonal reflection streaks on the glass.
                        float d = x + y * 0.7f;
                        if ((d > 150 && d < 166) || (d > 176 && d < 182))
                            c = new Color32(255, 255, 255, 30);
                        if (inside < 3f) c = new Color32(30, 20, 12, 150); // shadow just inside the frame
                    }
                    else
                    {
                        float grain = Mathf.Sin(y * 0.35f + Mathf.Sin(x * 0.05f) * 3f) * 0.5f + 0.5f;
                        c = Color32.Lerp(wood, woodLight, grain * 0.35f);
                        if (inside > -3f) c = woodDark;                                   // inner bevel
                        int edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                        if (edge < 3) c = woodDark;                                       // outer edge
                        if (y < bottom && y > bottom - 5) c = woodLight;                  // top of the sill
                        if (y < 8) c = Color32.Lerp(woodDark, wood, y / 8f);              // sill shading
                    }
                    pixels[y * size + x] = c;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Window Frame"
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            builtInWindow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            builtInWindow.name = texture.name;
            return builtInWindow;
        }

        /// <summary>A white photo border with a thin grey inner line, as a sliced sprite.</summary>
        static Sprite BuiltInBorder()
        {
            if (builtInBorder != null) return builtInBorder;
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (edge < 9) c = new Color32(250, 248, 242, 255);       // white photo paper
                    if (edge == 9) c = new Color32(150, 145, 135, 200);      // thin line where the picture starts
                    if (edge == 0) c = new Color32(205, 200, 190, 255);      // paper edge
                    pixels[y * size + x] = c;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Photo Border"
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            builtInBorder = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
            builtInBorder.name = texture.name;
            return builtInBorder;
        }

        /// <summary>A round embossed seal: two rings, a ring of dots and an eight-pointed star.</summary>
        static Sprite BuiltInSeal()
        {
            if (builtInSeal != null) return builtInSeal;
            const int size = 128;
            const float c0 = 63.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c0, dy = y - c0;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    float a = 0f;
                    if (r > 56f && r < 62f) a = 1f;                                    // outer ring
                    if (r > 44f && r < 47f) a = 1f;                                    // inner ring
                    float dotAngle = Mathf.Repeat(angle * 24f / (2f * Mathf.PI), 1f);  // 24 dots between the rings
                    if (r > 49f && r < 54f && Mathf.Abs(dotAngle - 0.5f) < 0.18f) a = 1f;
                    float star = 14f + 22f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 4f)), 6f); // eight-pointed star
                    if (r < star) a = 1f;
                    a *= Mathf.Clamp01(62.5f - r);                                     // soft outer edge
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Photo Seal"
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            builtInSeal = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            builtInSeal.name = texture.name;
            return builtInSeal;
        }
    }
}
