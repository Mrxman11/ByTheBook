using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ByTheBook
{
    /// <summary>
    /// Ink splatter for the stamp: blots squeeze out from under its edges, droplets spray out and arc down,
    /// and some of them land and stay on the paper until the next traveler.
    /// Settings are on "By the Book Canvas" > Game UI, under "Ink splatter".
    /// </summary>
    public partial class GameUI
    {
        [Header("Ink splatter")]
        public bool inkSplatter = true;
        [Tooltip("How many droplets spray out when the stamp lands.")]
        [Range(0, 80)] public int inkDroplets = 36;
        [Tooltip("How many big blots squeeze out from under the stamp's edges.")]
        [Range(0, 16)] public int inkBlots = 8;
        [Tooltip("Share of droplets that land and stay on the paper (0 = none, 1 = all).")]
        [Range(0f, 1f)] public float inkThatStays = 0.5f;
        [Tooltip("How fast the droplets fly, in pixels per second.")]
        [Range(100f, 2000f)] public float inkSpeed = 750f;

        static Sprite[] inkSprites;
        GameObject inkLayer;

        class Droplet
        {
            public RectTransform rt;
            public Image image;
            public Vector2 velocity;
            public float life, age, size;
            public bool stays;
        }

        /// <summary>Starts the splatter around a stamp that has just landed. Ink goes on a layer just under the stamp.</summary>
        void SplatterInk(RectTransform stamp, Vector2 stampSize, Color color)
        {
            if (!inkSplatter || !animate) return;
            Transform paper = stamp.parent;
            ClearInk();

            var layerObject = new GameObject("Ink (temporary)", typeof(RectTransform));
            layerObject.transform.SetParent(paper, false);
            var layer = (RectTransform)layerObject.transform;
            layer.anchorMin = layer.anchorMax = new Vector2(0.5f, 0.5f);
            layer.sizeDelta = Vector2.zero;
            layer.localPosition = stamp.localPosition; // the layer's origin is the stamp's centre
            layer.localRotation = stamp.localRotation;
            layer.SetSiblingIndex(stamp.GetSiblingIndex()); // just under the stamp
            inkLayer = layerObject;

            Color ink = color * 0.85f;
            ink.a = 0.9f;
            Vector2 half = stampSize * 0.5f;

            // Big blots squeezed out from under the edges.
            for (int i = 0; i < inkBlots; i++)
            {
                Vector2 edge = RandomPointOnEdge(half);
                Vector2 outward = OutwardFrom(edge, half);
                float size = Random.Range(14f, 34f);
                Image blot = NewInk(layer, edge + outward * Random.Range(0f, 8f), size, ink); // half under the stamp's edge
                StartCoroutine(PopBlot(blot.rectTransform, size));
            }

            // Droplets that spray out and arc down.
            var droplets = new List<Droplet>();
            for (int i = 0; i < inkDroplets; i++)
            {
                Vector2 start = RandomPointOnEdge(half * 0.9f);
                Vector2 outward = OutwardFrom(start, half);
                Vector2 direction = (outward + Random.insideUnitCircle * 0.6f).normalized;
                float r = Random.value;
                float size = Mathf.Lerp(3f, 16f, r * r); // mostly fine specks, a few bigger drops
                droplets.Add(new Droplet
                {
                    image = NewInk(layer, start, size, ink),
                    velocity = direction * inkSpeed * Random.Range(0.45f, 1.2f),
                    life = Random.Range(0.3f, 0.55f),
                    size = size,
                    stays = Random.value < inkThatStays
                });
                droplets[droplets.Count - 1].rt = droplets[droplets.Count - 1].image.rectTransform;
            }
            StartCoroutine(FlyDroplets(droplets, ink));
        }

        IEnumerator FlyDroplets(List<Droplet> droplets, Color ink)
        {
            const float gravity = -1800f;
            const float drag = 2.5f;
            bool anyAlive = true;
            while (anyAlive)
            {
                anyAlive = false;
                float dt = Time.unscaledDeltaTime;
                foreach (Droplet d in droplets)
                {
                    if (d.rt == null || d.age >= d.life) continue;
                    anyAlive = true;
                    d.age += dt;
                    d.velocity.y += gravity * dt;
                    d.velocity *= Mathf.Exp(-drag * dt);
                    d.rt.anchoredPosition += d.velocity * dt;

                    // Stretch along the direction of travel so fast drops read as streaks.
                    float speed = d.velocity.magnitude;
                    d.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.velocity.y, d.velocity.x) * Mathf.Rad2Deg);
                    d.rt.localScale = new Vector3(1f + speed / 900f, Mathf.Max(0.55f, 1f - speed / 3000f), 1f);

                    float t = d.age / d.life;
                    Color c = ink;
                    c.a = d.stays ? ink.a : ink.a * (1f - t * t);
                    d.image.color = c;

                    if (d.age >= d.life)
                    {
                        if (d.stays)
                        {
                            // Land as a round splotch.
                            d.rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                            d.rt.localScale = Vector3.one * Random.Range(1f, 1.4f);
                        }
                        else
                        {
                            Destroy(d.rt.gameObject);
                        }
                    }
                }
                yield return null;
            }
        }

        IEnumerator PopBlot(RectTransform blot, float size)
        {
            if (blot == null) yield break;
            yield return Tween(0.12f, t =>
            {
                if (blot != null) blot.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, EaseOutBack(t));
            });
        }

        Image NewInk(RectTransform layer, Vector2 position, float size, Color color)
        {
            var go = new GameObject("Ink", typeof(RectTransform));
            go.transform.SetParent(layer, false);
            var image = go.AddComponent<Image>();
            image.sprite = InkSprites()[Random.Range(0, InkSprites().Length)];
            image.color = color;
            image.raycastTarget = false;
            RectTransform rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = position;
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            return image;
        }

        void ClearInk()
        {
            if (inkLayer != null) Destroy(inkLayer);
            inkLayer = null;
        }

        static Vector2 RandomPointOnEdge(Vector2 half)
        {
            // Pick a side weighted by its length, then a point along it.
            float perimeter = 4f * (half.x + half.y);
            float p = Random.value * perimeter;
            if (p < 2f * half.x) return new Vector2(Random.Range(-half.x, half.x), half.y);
            p -= 2f * half.x;
            if (p < 2f * half.x) return new Vector2(Random.Range(-half.x, half.x), -half.y);
            p -= 2f * half.x;
            if (p < 2f * half.y) return new Vector2(-half.x, Random.Range(-half.y, half.y));
            return new Vector2(half.x, Random.Range(-half.y, half.y));
        }

        static Vector2 OutwardFrom(Vector2 point, Vector2 half)
        {
            // Away from the stamp's centre, flattened so sides push sideways and top/bottom push up/down.
            Vector2 n = new Vector2(point.x / Mathf.Max(1f, half.x), point.y / Mathf.Max(1f, half.y));
            return n.sqrMagnitude > 0.0001f ? n.normalized : Vector2.up;
        }

        /// <summary>A few lumpy ink-blot shapes, drawn once in code.</summary>
        static Sprite[] InkSprites()
        {
            if (inkSprites != null && inkSprites[0] != null) return inkSprites;
            const int size = 32;
            var random = new System.Random(5);
            inkSprites = new Sprite[3];
            for (int s = 0; s < inkSprites.Length; s++)
            {
                float p1 = (float)random.NextDouble() * 6.28f, p2 = (float)random.NextDouble() * 6.28f, p3 = (float)random.NextDouble() * 6.28f;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Ink Blot " + s
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - 15.5f, dy = y - 15.5f;
                        float angle = Mathf.Atan2(dy, dx);
                        float radius = 11.5f + 1.6f * Mathf.Sin(3f * angle + p1) + 1.1f * Mathf.Sin(5f * angle + p2) + 0.7f * Mathf.Sin(9f * angle + p3);
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = Mathf.Clamp01(radius - distance + 0.5f); // 1-pixel soft edge
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                    }
                }
                texture.SetPixels32(pixels);
                texture.Apply();
                inkSprites[s] = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                inkSprites[s].name = texture.name;
            }
            return inkSprites;
        }
    }
}
