using System;
using UnityEngine;

namespace ByTheBook
{
    /// <summary>
    /// Paints the Highspire backdrop in code: sky, sun, mountains, the city on its cliff, waterfalls, lake and hills.
    /// "warmth" runs from 0 (gloomy: grey stone, dark sky, lamps lit) to 1 (sunny: golden stone, blue sky).
    /// Also makes the tiling layers that drift on top (clouds, mist, rain, sunbeams) and the shading overlays.
    /// </summary>
    public static class BackdropPainter
    {
        public const int Width = 640, Height = 360;

        // ---------- Noise ----------

        static double Frac(double x) => x - Math.Floor(x);
        static double Hash(double x, double y) => Frac(Math.Sin(x * 127.1 + y * 311.7) * 43758.5453);
        static double Smooth(double t) => t * t * (3.0 - 2.0 * t);

        static double Noise(double x, double y)
        {
            double ix = Math.Floor(x), iy = Math.Floor(y);
            double fx = Smooth(x - ix), fy = Smooth(y - iy);
            double a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            double bottom = a + (b - a) * fx, top = c + (d - c) * fx;
            return bottom + (top - bottom) * fy;
        }

        static double Fbm(double x, double y, int octaves)
        {
            double sum = 0, amp = 0.5, freq = 1, total = 0;
            for (int i = 0; i < octaves; i++) { sum += amp * Noise(x * freq, y * freq); total += amp; amp *= 0.5; freq *= 2; }
            return sum / total;
        }

        /// <summary>Noise that repeats every `period` units in x, so layers can scroll forever without a seam.</summary>
        static double TileNoise(double x, double y, double period)
        {
            double ix = Math.Floor(x), iy = Math.Floor(y);
            double fx = Smooth(x - ix), fy = Smooth(y - iy);
            double x0 = Mod(ix, period), x1 = Mod(ix + 1, period);
            double a = Hash(x0, iy), b = Hash(x1, iy), c = Hash(x0, iy + 1), d = Hash(x1, iy + 1);
            double bottom = a + (b - a) * fx, top = c + (d - c) * fx;
            return bottom + (top - bottom) * fy;
        }

        static double TileFbm(double x, double y, double period, int octaves)
        {
            double sum = 0, amp = 0.5, freq = 1, total = 0;
            for (int i = 0; i < octaves; i++) { sum += amp * TileNoise(x * freq, y * freq, period * freq); total += amp; amp *= 0.5; freq *= 2; }
            return sum / total;
        }

        static double Mod(double a, double m) => a - m * Math.Floor(a / m);

        static float SStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static Color Lerp(Color a, Color b, float t) => Color.LerpUnclamped(a, b, t);
        static Color Rgb(float r, float g, float b) => new Color(r, g, b, 1f);

        struct Tower
        {
            public float cx, width, top; public int roof; // roof: 0 spire, 1 dome, 2 battlements
            public Tower(float cx, float width, float top, int roof) { this.cx = cx; this.width = width; this.top = top; this.roof = roof; }
        }

        static readonly Tower[] Towers =
        {
            new Tower(0.335f, 0.020f, 0.56f, 0), new Tower(0.370f, 0.035f, 0.52f, 2), new Tower(0.410f, 0.045f, 0.60f, 1),
            new Tower(0.455f, 0.030f, 0.66f, 0), new Tower(0.495f, 0.060f, 0.57f, 1), new Tower(0.535f, 0.022f, 0.74f, 0),
            new Tower(0.570f, 0.040f, 0.55f, 2), new Tower(0.605f, 0.026f, 0.62f, 0)
        };

        static readonly float[] Waterfalls = { 0.355f, 0.43f, 0.515f, 0.59f };

        // ---------- The painting ----------

        public static Texture2D Paint(float w)
        {
            const float aspect = (float)Width / Height;
            const float sunU = 0.80f, sunV = 0.80f, cityBase = 0.40f;

            Color skyTop = Lerp(Rgb(.12f, .14f, .19f), Rgb(.33f, .56f, .86f), w);
            Color skyHorizon = Lerp(Rgb(.34f, .35f, .40f), Rgb(.99f, .84f, .60f), w);
            Color farCol = Lerp(Rgb(.19f, .21f, .26f), Rgb(.50f, .60f, .74f), w);
            Color nearCol = Lerp(Rgb(.11f, .12f, .15f), Rgb(.32f, .40f, .42f), w);
            Color stone = Lerp(Rgb(.27f, .27f, .31f), Rgb(.93f, .86f, .71f), w);
            Color roofCol = Lerp(Rgb(.20f, .20f, .26f), Rgb(.45f, .52f, .70f), w);
            Color fgCol = Lerp(Rgb(.06f, .07f, .09f), Rgb(.17f, .30f, .19f), w);
            Color water = Lerp(Rgb(.16f, .18f, .22f), Rgb(.45f, .68f, .82f), w);
            Color window = Lerp(Rgb(1f, .78f, .42f), Rgb(.35f, .30f, .28f), w);   // lamps lit when gloomy
            Color fall = Lerp(Rgb(.55f, .60f, .66f), Rgb(.92f, .96f, 1f), w);
            Color farHazed = Lerp(farCol, skyHorizon, 0.35f);
            Color midHazed = Lerp(Lerp(farCol, nearCol, 0.5f), skyHorizon, 0.15f);
            Color mesaCol = Lerp(nearCol, stone, 0.18f);
            float light = Mathf.Lerp(0.62f, 1f, w);

            // Per-column shapes, worked out once.
            var far = new float[Width]; var mid = new float[Width]; var near = new float[Width];
            var hill = new float[Width]; var trees = new float[Width]; var mesaTop = new float[Width];
            for (int x = 0; x < Width; x++)
            {
                float u = (x + 0.5f) / Width;
                float r1 = 1f - Mathf.Abs(2f * (float)Fbm(u * 2.6, 1.7, 5) - 1f);
                far[x] = 0.40f + 0.26f * Mathf.Pow(r1, 1.5f);
                float r2 = 1f - Mathf.Abs(2f * (float)Fbm(u * 4.0 + 5, 4.2, 5) - 1f);
                mid[x] = 0.30f + 0.17f * Mathf.Pow(r2, 1.3f);
                near[x] = 0.20f + 0.12f * (float)Fbm(u * 5.0, 7.3, 5);
                float hillL = 0.30f - 0.9f * Mathf.Pow(Mathf.Max(u - 0.05f, 0f), 1.4f) + 0.05f * (float)Fbm(u * 8, 2.2, 3);
                float hillR = 0.26f - 0.9f * Mathf.Pow(Mathf.Max(0.97f - u, 0f), 1.4f) + 0.05f * (float)Fbm(u * 8, 9.2, 3);
                hill[x] = Mathf.Max(hillL, hillR);
                double cell = Math.Floor(u * 70); float t = (float)Frac(u * 70);
                float treeHeight = 0.03f + 0.05f * (float)Hash(cell, 4.0);
                trees[x] = hill[x] > 0.06f ? treeHeight * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(t - 0.5f) * 2.2f), 0.8f) : 0f;
                mesaTop[x] = cityBase + 0.006f * (float)Fbm(u * 40, 2.0, 2);
            }

            var pixels = new Color[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                float v = (y + 0.5f) / Height;
                float halfWidth = 0.175f - 0.07f * (0.40f - v) / 0.40f + 0.018f * ((float)Fbm(v * 30, 1.3, 3) - 0.5f);

                for (int x = 0; x < Width; x++)
                {
                    float u = (x + 0.5f) / Width;

                    // Sky and sun.
                    Color col = Lerp(skyHorizon, skyTop, SStep(0.35f, 1f, v));
                    float du = (u - sunU) * aspect, dv = v - sunV;
                    float d = Mathf.Sqrt(du * du + dv * dv);
                    col += Rgb(1f, .85f, .55f) * (Mathf.Exp(-d * 5f) * 0.55f * w);
                    if (d < 0.045f) col = Lerp(col, Rgb(1f, .97f, .88f), w);

                    // Mountains, far to near.
                    if (v < far[x]) col = farHazed;
                    if (v < mid[x]) col = midHazed * (0.9f + 0.15f * (float)Fbm(u * 25, v * 10, 2));
                    if (v < near[x]) col = nearCol * (0.75f + 0.35f * (float)Fbm(u * 30, v * 12, 3));

                    // The mesa the city stands on.
                    if (Mathf.Abs(u - 0.47f) < halfWidth && v < mesaTop[x])
                        col = mesaCol * ((0.70f + 0.40f * (float)Fbm(u * 18, v * 26, 4)) * (u < 0.47f ? 0.82f : 1f));

                    // City walls with battlements.
                    bool plateau = u > 0.30f && u < 0.64f;
                    if (plateau && v >= cityBase - 0.01f && v < cityBase + 0.05f + 0.008f * (float)Mod(Math.Floor(u * 90), 2))
                        col = stone * 0.78f;

                    // Towers, back to front.
                    for (int i = 0; i < Towers.Length; i++)
                    {
                        Tower tw = Towers[i];
                        float x0 = tw.cx - tw.width / 2f, x1 = tw.cx + tw.width / 2f;
                        bool inX = u >= x0 && u <= x1;
                        bool body = inX && v >= cityBase && v <= tw.top;
                        bool roof = false;
                        if (v > tw.top)
                        {
                            if (tw.roof == 0)
                                roof = inX && v < tw.top + tw.width * 2.2f * (1f - Mathf.Abs(u - tw.cx) / (tw.width / 2f));
                            else if (tw.roof == 1)
                            {
                                float ex = (u - tw.cx) / (tw.width / 2f), ey = (v - tw.top) / (tw.width * 0.9f);
                                roof = ex * ex + ey * ey <= 1f;
                            }
                            else
                                roof = inX && v < tw.top + 0.012f && Mod(Math.Floor(u * 160), 2) == 0;
                        }
                        if (!body && !roof) continue;

                        float shade = (u < tw.cx ? 0.72f : 1f) * (0.92f + 0.08f * (float)Fbm(u * 80, v * 80, 2));
                        col = (roof && tw.roof != 2 ? roofCol : stone) * shade;

                        if (body && v > cityBase + 0.03f && v < tw.top - 0.015f)
                        {
                            double gx = Math.Floor((u - x0) / 0.008), gy = Math.Floor((v - cityBase) / 0.028);
                            bool inCell = Frac((u - x0) / 0.008) > 0.35 && Frac((v - cityBase) / 0.028) > 0.45;
                            if (inCell && Hash(gx + i * 13, gy) > 0.45) col = window;
                        }
                    }

                    // Arched bridge to the western cliffs.
                    if (u > 0.19f && u < 0.31f)
                    {
                        bool deck = v > 0.385f && v < 0.405f;
                        bool piers = v <= 0.385f && v > 0.24f;
                        float cellU = (float)Frac((u - 0.19f) / 0.03f) - 0.5f;
                        float ax = cellU * 0.03f / 0.0105f, ay = (v - 0.33f) / 0.04f;
                        bool open = piers && Mathf.Abs(cellU) < 0.34f && (v < 0.33f || ax * ax + ay * ay < 1f);
                        if (deck || (piers && !open)) col = stone * 0.7f;
                    }

                    // Waterfalls pouring off the cliff.
                    if (v < cityBase && v > 0.11f)
                    {
                        foreach (float fx in Waterfalls)
                        {
                            if (Mathf.Abs(u - fx) < 0.0045f)
                            {
                                float streak = 0.55f + 0.45f * (float)Noise(u * 400, v * 40);
                                col = Lerp(col, fall, streak * 0.85f);
                            }
                        }
                    }

                    // Lake.
                    if (v < 0.11f)
                        col = Lerp(water, skyHorizon, 0.35f * w) * (0.85f + 0.15f * (float)Noise(u * 60, v * 300));

                    // Foreground hills and pines.
                    if (v < hill[x] + trees[x])
                        col = fgCol * (0.85f + 0.3f * (float)Fbm(u * 40, v * 40, 2));

                    col *= light;
                    col.a = 1f;
                    pixels[y * Width + x] = col;
                }
            }

            return Make(Width, Height, pixels, TextureWrapMode.Clamp, "Highspire " + w.ToString("0.00"));
        }

        // ---------- Drifting layers ----------

        /// <summary>White clouds with soft, lighter tops; alpha holds the shape. Tiles left to right.</summary>
        public static Texture2D Clouds(int width, int height, float cover, float seed)
        {
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float n = (float)TileFbm(u * 6, v * 3 + seed, 6, 5);
                    float a = SStep(cover, cover + 0.22f, n) * SStep(0f, 0.25f, v);
                    float shade = 0.72f + 0.28f * SStep(0.3f, 0.9f, (float)TileFbm(u * 6, v * 3 + seed + 0.15, 6, 5));
                    pixels[y * width + x] = new Color(shade, shade, shade, a);
                }
            }
            return Make(width, height, pixels, TextureWrapMode.Repeat, "Clouds");
        }

        public static Texture2D Mist(int width, int height)
        {
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float a = SStep(0.35f, 0.75f, (float)TileFbm(u * 5, v * 2 + 3, 5, 5)) * Mathf.Pow(1f - v, 1.5f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, a);
                }
            }
            return Make(width, height, pixels, TextureWrapMode.Repeat, "Mist");
        }

        public static Texture2D Rain(int size)
        {
            var pixels = new Color[size * size];
            var random = new System.Random(4);
            for (int i = 0; i < 160; i++)
            {
                int x = random.Next(size), y = random.Next(size), length = random.Next(6, 14);
                for (int k = 0; k < length; k++)
                {
                    int px = (int)Mod(x - k / 3, size), py = (int)Mod(y - k, size); // streaks slant down to the left
                    pixels[py * size + px] = new Color(1f, 1f, 1f, 0.6f);
                }
            }
            return Make(size, size, pixels, TextureWrapMode.Repeat, "Rain");
        }

        public static Texture2D Rays(int size)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float angle = Mathf.Atan2(v - 1.05f, u - 0.80f);
                    float d = Mathf.Sqrt((u - 0.80f) * (u - 0.80f) + (v - 1.05f) * (v - 1.05f));
                    float a = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(angle * 26f), 3f) * Mathf.Exp(-d * 1.6f) * SStep(1.3f, 0.2f, d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            return Make(size, size, pixels, TextureWrapMode.Clamp, "Sunbeams");
        }

        public static Texture2D Vignette(int size)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size - 0.5f, v = (float)y / size - 0.5f;
                    float a = SStep(0.45f, 0.95f, Mathf.Sqrt(u * 1.25f * u * 1.25f + v * 1.6f * v * 1.6f));
                    pixels[y * size + x] = new Color(0f, 0f, 0f, a);
                }
            }
            return Make(size, size, pixels, TextureWrapMode.Clamp, "Vignette");
        }

        /// <summary>A soft dark oval behind a line of text at height `centerV` (0 = bottom, 1 = top).</summary>
        public static Texture2D TextShade(int size, float centerV)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float a = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.36f, 2f) - Mathf.Pow((v - centerV) / 0.10f, 2f));
                    pixels[y * size + x] = new Color(0f, 0f, 0f, a);
                }
            }
            return Make(size, size, pixels, TextureWrapMode.Clamp, "Text Shade");
        }

        /// <summary>A small bird: two wings in a shallow V.</summary>
        public static Texture2D Bird()
        {
            const int w = 16, h = 8;
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float wing = Mathf.Abs(x - 7.5f) * 0.55f + 1.5f;   // wings rise away from the body
                    bool on = Mathf.Abs(y - wing) < 1.0f && Mathf.Abs(x - 7.5f) < 7.5f;
                    pixels[y * w + x] = new Color(1f, 1f, 1f, on ? 1f : 0f);
                }
            }
            return Make(w, h, pixels, TextureWrapMode.Clamp, "Bird");
        }

        static Texture2D Make(int width, int height, Color[] pixels, TextureWrapMode wrap, string name)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = wrap, name = name
            };
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
