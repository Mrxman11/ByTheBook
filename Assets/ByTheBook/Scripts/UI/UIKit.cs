using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ByTheBook
{
    /// <summary>The default colors the scene builder uses. After building, change colors on the objects themselves.</summary>
    public static class Palette
    {
        public static readonly Color Background = Hex("1E1B24");
        public static readonly Color TopBar = Hex("141218");
        public static readonly Color Booth = Hex("3A3446");
        public static readonly Color BoothCard = Hex("4A4358");
        public static readonly Color Desk = Hex("5A4632");
        public static readonly Color Codex = Hex("D9CBA8");
        public static readonly Color Paper = Hex("EFE3C8");
        public static readonly Color SealCover = Hex("3B2F5C");
        public static readonly Color WritPaper = Hex("E9DDBF");
        public static readonly Color WritBand = Hex("6B2F2F");
        public static readonly Color OathPaper = Hex("F4ECD8");
        public static readonly Color ParallelPanel = Hex("D6E0E6");
        public static readonly Color Ink = Hex("1F1A14");
        public static readonly Color FadedInk = Hex("6B6052");
        public static readonly Color LightText = Hex("ECE6DA");
        public static readonly Color MutedText = Hex("A9A3B5");
        public static readonly Color Gold = Hex("D9B45A");
        public static readonly Color Approve = Hex("2E7D4F");
        public static readonly Color Deny = Hex("A33A32");
        public static readonly Color Neutral = Hex("5E5670");
        public static readonly Color TabIdle = Hex("7A6452");
        public static readonly Color TabActive = Hex("EFE3C8");
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.72f);

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }
    }

    /// <summary>Small helpers that build uGUI elements from code.</summary>
    public static class UIKit
    {
        /// <summary>An empty RectTransform. Anchors are 0-1 fractions of the parent; offsets are in pixels (1920x1080 reference).</summary>
        public static RectTransform MakeBox(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2? offsetMin = null, Vector2? offsetMax = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin ?? Vector2.zero;
            rt.offsetMax = offsetMax ?? Vector2.zero;
            return rt;
        }

        public static RectTransform Fill(Transform parent, string name, float padding = 0f)
        {
            return MakeBox(parent, name, Vector2.zero, Vector2.one, new Vector2(padding, padding), new Vector2(-padding, -padding));
        }

        /// <summary>A solid colored rectangle. blocksClicks = true stops clicks reaching things underneath.</summary>
        public static Image MakePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax,
            bool blocksClicks = false, Vector2? offsetMin = null, Vector2? offsetMax = null)
        {
            RectTransform rt = MakeBox(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = blocksClicks;
            return image;
        }

        public static TextMeshProUGUI MakeText(Transform parent, string text, float size, Color color,
            TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax,
            Vector2? offsetMin = null, Vector2? offsetMax = null, string name = "Text")
        {
            RectTransform rt = MakeBox(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        /// <summary>Shrinks the text to fit its box if it is too long.</summary>
        public static TextMeshProUGUI AutoSize(this TextMeshProUGUI tmp, float min)
        {
            tmp.fontSizeMax = tmp.fontSize;
            tmp.fontSizeMin = min;
            tmp.enableAutoSizing = true;
            return tmp;
        }

        public static Button MakeButton(Transform parent, string label, Color background, Color textColor, float textSize,
            Vector2 anchorMin, Vector2 anchorMax, Action onClick, Vector2? offsetMin = null, Vector2? offsetMax = null)
        {
            Image image = MakePanel(parent, "Button " + label, background, anchorMin, anchorMax, true, offsetMin, offsetMax);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            if (onClick != null)
                button.onClick.AddListener(() => onClick());

            MakeText(image.transform, label, textSize, textColor, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(8, 4), new Vector2(-8, -4), "Label");
            return button;
        }

        public static Image MakeImage(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax,
            Vector2? offsetMin = null, Vector2? offsetMax = null)
        {
            RectTransform rt = MakeBox(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A vertical scrolling list. Returns the Content object; add children to it with MakeListText.</summary>
        public static RectTransform MakeScrollList(Transform parent, Color background, Vector2 anchorMin, Vector2 anchorMax)
        {
            Image root = MakePanel(parent, "Scroll List", background, anchorMin, anchorMax, true);
            var scroll = root.gameObject.AddComponent<ScrollRect>();

            RectTransform viewport = Fill(root.transform, "Viewport", 20f);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = MakeBox(viewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f));
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 18f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        public static TextMeshProUGUI MakeListText(RectTransform content, string text, float size, Color color)
        {
            var go = new GameObject("Entry", typeof(RectTransform));
            go.transform.SetParent(content, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static string ColorTag(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);
    }
}
