using System.Collections.Generic;
using UnityEngine;

namespace ByTheBook
{
    /// <summary>
    /// Draws simple placeholder faces so the game is playable before any art exists.
    /// The same seed always gives the same face. "Impostor" faces are guaranteed to look different,
    /// which is how fraud cases (glamours and stolen seals) show up on the Traveler's Seal.
    /// Replace these by assigning real sprites to a traveler's Portrait and Seal Portrait fields.
    /// </summary>
    public static class PortraitPainter
    {
        const int Size = 128;

        static readonly Color[] SkinTones =
        {
            new Color(0.98f, 0.86f, 0.74f), new Color(0.89f, 0.70f, 0.55f), new Color(0.75f, 0.54f, 0.38f),
            new Color(0.56f, 0.39f, 0.26f), new Color(0.40f, 0.27f, 0.19f)
        };

        static readonly Color[] OrcSkinTones =
        {
            new Color(0.55f, 0.66f, 0.42f), new Color(0.45f, 0.58f, 0.38f), new Color(0.58f, 0.62f, 0.50f),
            new Color(0.40f, 0.50f, 0.36f), new Color(0.50f, 0.55f, 0.45f)
        };

        static readonly Color TuskColor = new Color(0.96f, 0.93f, 0.84f);

        static readonly Color[] HairColors =
        {
            new Color(0.12f, 0.10f, 0.10f), new Color(0.36f, 0.23f, 0.13f), new Color(0.86f, 0.71f, 0.42f),
            new Color(0.62f, 0.62f, 0.64f), new Color(0.58f, 0.26f, 0.13f)
        };

        static readonly Color[] ShirtColors =
        {
            new Color(0.27f, 0.36f, 0.52f), new Color(0.55f, 0.28f, 0.28f), new Color(0.30f, 0.45f, 0.35f),
            new Color(0.45f, 0.42f, 0.38f), new Color(0.50f, 0.40f, 0.60f), new Color(0.75f, 0.60f, 0.30f)
        };

        static readonly Color PhotoBackground = new Color(0.80f, 0.84f, 0.88f);
        static readonly Color EyeColor = new Color(0.12f, 0.12f, 0.14f);

        static readonly Dictionary<long, Sprite> Cache = new Dictionary<long, Sprite>();
        static Sprite backdrop;

        /// <summary>Eye states for animation: open, half-closed, closed.</summary>
        public const int EyeOpen = 0, EyeHalf = 1, EyeClosed = 2;

        /// <summary>The plain photo background, used behind an animated (see-through) character.</summary>
        public static Sprite Backdrop()
        {
            if (backdrop != null) return backdrop;
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "Portrait Backdrop", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = PhotoBackground;
            texture.SetPixels(pixels);
            texture.Apply();
            backdrop = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            backdrop.name = texture.name;
            return backdrop;
        }

        /// <summary>The face shown in the booth.</summary>
        public static Sprite PortraitFor(ApplicantData applicant)
        {
            return applicant.portrait != null ? applicant.portrait : Generate(applicant.portraitSeed, false, applicant.race);
        }

        /// <summary>The portrait on the Traveler's Seal.</summary>
        public static Sprite SealPortraitFor(ApplicantData applicant)
        {
            if (applicant.sealPortrait != null)
                return applicant.sealPortrait;
            if (applicant.sealPortraitMatches)
                return PortraitFor(applicant);
            return Generate(applicant.portraitSeed, true, applicant.race);
        }

        public static Sprite Generate(int seed, bool impostor, Race race) =>
            Generate(seed, impostor, race, EyeOpen, EyeOpen, false, false);

        /// <summary>
        /// Draws a face. leftEye/rightEye are EyeOpen, EyeHalf or EyeClosed (left = left side of the picture).
        /// transparentBackground leaves the photo background out, so only the person is drawn.
        /// </summary>
        public static Sprite Generate(int seed, bool impostor, Race race, int leftEye, int rightEye, bool mouthOpen,
            bool transparentBackground)
        {
            long key = ((((((long)seed * 2 + (impostor ? 1 : 0)) * 8 + (int)race) * 3 + leftEye) * 3 + rightEye) * 2 +
                        (mouthOpen ? 1 : 0)) * 2 + (transparentBackground ? 1 : 0);
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            var random = new System.Random(seed);
            int skin = random.Next(SkinTones.Length);
            int hair = random.Next(HairColors.Length);
            int shirt = random.Next(ShirtColors.Length);
            int style = random.Next(4); // 0 short, 1 long, 2 bald, 3 bun
            bool glasses = random.Next(3) == 0;

            if (impostor)
            {
                skin = (skin + 2) % SkinTones.Length;
                hair = (hair + 2) % HairColors.Length;
                shirt = (shirt + 3) % ShirtColors.Length;
                style = (style + 1) % 4;
                glasses = !glasses;
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Portrait " + key
            };

            Color skinColor = race == Race.HalfOrc ? OrcSkinTones[skin % OrcSkinTones.Length] : SkinTones[skin];
            if (race == Race.Dwarf && style == 2)
                style = 0; // dwarves keep their hair; the beard is drawn below
            Color hairColor = HairColors[hair];
            Color shirtColor = ShirtColors[shirt];
            Color mouthColor = skinColor * 0.7f;
            mouthColor.a = 1f;
            Color lidColor = skinColor * 0.6f;
            lidColor.a = 1f;
            Color mouthInside = new Color(0.28f, 0.10f, 0.10f);
            Color background = transparentBackground ? new Color(0f, 0f, 0f, 0f) : PhotoBackground;

            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    Color c = background;

                    if (style == 1 && InCircle(x, y, 64, 70, 37) && y > 32)
                        c = hairColor; // long hair, behind the head
                    if (InEllipse(x, y, 64, 0, 56, 46))
                        c = shirtColor; // shoulders
                    if (x >= 55 && x <= 73 && y >= 30 && y <= 52)
                        c = skinColor; // neck
                    if (race == Race.Elf && (InTriangle(x, y, 36, 70, 38, 84, 20, 100) ||
                                             InTriangle(x, y, 92, 70, 90, 84, 108, 100)))
                        c = skinColor; // pointed ears
                    if (InCircle(x, y, 64, 74, 30))
                        c = skinColor; // head
                    if (style != 2 && InCircle(x, y, 64, 78, 32) && y >= 86)
                        c = hairColor; // hair on top
                    if (style == 3 && InCircle(x, y, 64, 112, 13))
                        c = hairColor; // bun
                    DrawEye(x, y, 54, leftEye, ref c, lidColor);
                    DrawEye(x, y, 74, rightEye, ref c, lidColor);
                    if (glasses && (InRing(x, y, 54, 76, 6f, 8f) || InRing(x, y, 74, 76, 6f, 8f) ||
                                    (y >= 76 && y <= 77 && x >= 61 && x <= 67)))
                        c = EyeColor;
                    if (mouthOpen)
                    {
                        if (InEllipse(x, y, 64, 60.5f, 6.5f, 3.6f)) c = mouthInside;
                    }
                    else if (y >= 60 && y <= 62 && x >= 57 && x <= 71)
                        c = mouthColor;
                    bool mouthGap = mouthOpen
                        ? InEllipse(x, y, 64, 60.5f, 6.5f, 3.6f)
                        : (y >= 59 && y <= 63 && x >= 58 && x <= 70);
                    if (race == Race.Dwarf && InEllipse(x, y, 64, 54, 28, 24) && y <= 66 && !mouthGap)
                        c = hairColor; // beard, with the mouth showing through
                    if (race == Race.HalfOrc && y >= 62 && y <= 68 && ((x >= 57 && x <= 59) || (x >= 69 && x <= 71)))
                        c = TuskColor; // tusks

                    pixels[y * Size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = texture.name;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>Paints one eye in its open, half-closed or closed state.</summary>
        static bool DrawEye(int x, int y, float cx, int state, ref Color c, Color lid)
        {
            const float cy = 76f;
            switch (state)
            {
                case EyeOpen:
                    if (InCircle(x, y, cx, cy, 3.5f)) { c = EyeColor; return true; }
                    return false;
                case EyeHalf:
                    if (y == 77 && Mathf.Abs(x - cx) <= 4f) { c = lid; return true; }
                    if (y <= 76 && InCircle(x, y, cx, cy, 3.5f)) { c = EyeColor; return true; }
                    return false;
                default: // closed: a short lid line
                    if ((y == 75 || y == 76) && Mathf.Abs(x - cx) <= 4f) { c = lid; return true; }
                    return false;
            }
        }

        static bool InCircle(int x, int y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return dx * dx + dy * dy <= r * r;
        }

        static bool InRing(int x, int y, float cx, float cy, float inner, float outer)
        {
            float dx = x - cx, dy = y - cy;
            float d = dx * dx + dy * dy;
            return d >= inner * inner && d <= outer * outer;
        }

        static bool InTriangle(int x, int y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = (x - bx) * (ay - by) - (ax - bx) * (y - by);
            float d2 = (x - cx) * (by - cy) - (bx - cx) * (y - cy);
            float d3 = (x - ax) * (cy - ay) - (cx - ax) * (y - ay);
            bool hasNegative = d1 < 0 || d2 < 0 || d3 < 0;
            bool hasPositive = d1 > 0 || d2 > 0 || d3 > 0;
            return !(hasNegative && hasPositive);
        }

        static bool InEllipse(int x, int y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }
    }
}
