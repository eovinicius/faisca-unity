using UnityEngine;
using UnityEngine.UI;

namespace Faisca
{
    /// <summary>
    /// Fábrica de elementos de interface criados por código, usando a fonte
    /// pixelada própria do jogo (Resources/Fonts/FaiscaPixel).
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color Yellow = new Color32(255, 205, 117, 255);
        public static readonly Color Amber = new Color32(250, 163, 27, 255);
        public static readonly Color Cyan = new Color32(115, 239, 247, 255);
        public static readonly Color White = new Color32(244, 244, 244, 255);
        public static readonly Color Green = new Color32(167, 240, 112, 255);
        public static readonly Color Red = new Color32(228, 59, 68, 255);
        public static readonly Color Ink = new Color32(26, 28, 44, 255);
        public static readonly Color Dim = new Color32(148, 176, 194, 255);
        public static readonly Color PanelColor = new Color32(26, 28, 44, 235);

        static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<Font>("Fonts/FaiscaPixel");
                    if (_font == null)
                    {
                        // Fallback para a fonte embutida (nome mudou na Unity 2022.2+).
                        try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                        catch { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
                    }
                }
                return _font;
            }
        }

        public static Sprite LoadSprite(string name) => Resources.Load<Sprite>("UI/" + name);

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = true;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Text CreateText(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pivot,
            Vector2 pos, TextAnchor align = TextAnchor.MiddleCenter, float width = 1200f, bool shadow = true)
        {
            var rt = CreateRect("Text", parent, anchor, pivot, pos, new Vector2(width, size * 1.6f));
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.color = color;
            t.text = text;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0, 0, 0, 0.85f);
                s.effectDistance = new Vector2(size / 10f, -size / 10f);
            }
            return t;
        }

        public static Text CreateParagraph(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box,
            TextAnchor align = TextAnchor.UpperCenter)
        {
            var t = CreateText(parent, text, size, color, anchor, new Vector2(0.5f, 1f), pos, align, box.x);
            t.rectTransform.sizeDelta = box;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.lineSpacing = 1.25f;
            return t;
        }

        public static Image CreateImage(Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color? color = null)
        {
            var rt = CreateRect("Image", parent, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color ?? Color.white;
            img.raycastTarget = false;
            img.preserveAspect = sprite != null;
            return img;
        }

        public static Image CreatePanel(Transform parent, Vector2 size, Color? color = null)
        {
            var img = CreateImage(parent, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, color ?? PanelColor);
            img.gameObject.name = "Panel";
            // borda
            var border = CreateImage(img.transform, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size + new Vector2(12, 12), Yellow);
            border.transform.SetAsFirstSibling();
            border.gameObject.name = "Border";
            var inner = CreateImage(img.transform, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, color ?? PanelColor);
            inner.transform.SetSiblingIndex(1);
            img.color = Color.clear;
            return img;
        }

        public static Image CreateFullscreen(Transform parent, Color color)
        {
            var img = CreateImage(parent, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, color);
            Stretch(img.rectTransform);
            return img;
        }
    }
}
