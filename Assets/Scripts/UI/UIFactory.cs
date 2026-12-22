using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>用代码搭 uGUI 的小工具，统一锚点、字体和按钮样式。</summary>
    public static class UIFactory
    {
        static readonly Dictionary<string, Sprite> SlicedCache = new Dictionary<string, Sprite>();

        public static void ClearCache() => SlicedCache.Clear();

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one;
            return rt;
        }

        /// <summary>居中锚点（anchorMin=anchorMax=pivot=0.5）。pos 是相对父物体中心的偏移。</summary>
        public static RectTransform CenterRect(Transform parent, string name, Vector2 pos, Vector2 size)
            => Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

        public static Image Image(Transform parent, string name, Sprite sprite, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, bool raycast = false)
        {
            var rt = Rect(parent, name, anchorMin, anchorMax, pivot, anchoredPos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            img.preserveAspect = false;
            return img;
        }

        /// <summary>铺满父物体的图片。</summary>
        public static Image FullImage(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>居中锚点的图片。</summary>
        public static Image CenterImage(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size, bool raycast = false)
            => Image(parent, name, sprite, color, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, raycast);

        public static Text Text(Transform parent, string name, string content, int fontSize, Color color, TextAnchor align,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, Font font,
            bool shadow = false, FontStyle style = FontStyle.Normal, float lineSpacing = 1.15f, bool story = false)
        {
            var rt = Rect(parent, name, anchorMin, anchorMax, pivot, anchoredPos, size);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = align;
            text.fontStyle = style;
            text.lineSpacing = lineSpacing;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = true;
            text.raycastTarget = false;
            if (story)
            {
                var fmStory = rt.gameObject.AddComponent<FontMarker>();
                fmStory.story = true;
            }
            else
            {
                rt.gameObject.AddComponent<FontMarker>();
            }
            if (shadow)
            {
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
                sh.effectDistance = new Vector2(2f, -2f);
            }
            return text;
        }

        /// <summary>居中锚点的文字。</summary>
        public static Text CenterText(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor align, Vector2 pos, Vector2 size, Font font, bool shadow = false, FontStyle style = FontStyle.Normal,
            float lineSpacing = 1.15f)
            => Text(parent, name, content, fontSize, color, align,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, font, shadow, style, lineSpacing);

        /// <summary>撑满父物体的文字，padding = (左, 下, 右, 上)。</summary>
        public static Text StretchText(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor align, Font font, Vector4 padding, bool shadow = false, FontStyle style = FontStyle.Normal,
            float lineSpacing = 1.15f)
        {
            var text = Text(parent, name, content, fontSize, color, align,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, font, shadow, style, lineSpacing);
            text.rectTransform.offsetMin = new Vector2(padding.x, padding.y);
            text.rectTransform.offsetMax = new Vector2(-padding.z, -padding.w);
            return text;
        }

        public static Sprite Sliced(string path, Vector4 border)
        {
            // 九宫格边框已经写在图片的导入设置里（见 PixelArtImporter），这里直接读 Sprite 资源即可，
            // 这样烘焙进场景的 Image 也能保存对同一张 Sprite 的引用。
            if (SlicedCache.TryGetValue(path, out var cached)) return cached;
            var sprite = Resources.Load<Sprite>("Art/" + path);
            if (sprite == null)
            {
                Debug.LogWarning("[山海经录] 找不到九宫格图片: Resources/Art/" + path);
                return null;
            }
            SlicedCache[path] = sprite;
            return sprite;
        }

        public static Button Button(Transform parent, string name, string label, Vector2 size, Vector2 anchor, Vector2 pos,
            Font font, int fontSize, Color textColor, Action onClick, bool primary = false, bool shadow = false)
        {
            var path = primary ? "UI/btn_primary" : "UI/btn";
            var sprite = Sliced(path, new Vector4(10, 10, 10, 10));
            var img = Image(parent, name, sprite, Color.white,
                anchor, anchor, new Vector2(0.5f, 0.5f), pos, size, raycast: true);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.84f, 1f);
            colors.pressedColor = new Color(0.80f, 0.75f, 0.66f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.62f, 0.60f, 0.56f, 0.65f);
            colors.fadeDuration = 0.08f;
            colors.colorMultiplier = 1f;
            btn.colors = colors;
            btn.onClick.AddListener(() => AudioService.PlaySfx("sfx_click", 0.7f));
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var textRt = Rect(img.transform, "Label", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            textRt.offsetMin = new Vector2(8f, 4f);
            textRt.offsetMax = new Vector2(-8f, -4f);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = label;
            text.fontSize = fontSize;
            text.color = textColor;
            text.alignment = TextAnchor.MiddleCenter;
            text.fontStyle = FontStyle.Bold;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            textRt.gameObject.AddComponent<FontMarker>();
            if (shadow)
            {
                var sh = textRt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.4f);
                sh.effectDistance = new Vector2(2f, -2f);
            }
            return btn;
        }

        public static InputField Input(Transform parent, string name, string value, string placeholder,
            Vector2 size, Vector2 anchor, Vector2 pos, Font font, int fontSize)
        {
            var bgSprite = Sliced("UI/input", new Vector4(8, 8, 8, 8));
            var bg = Image(parent, name, bgSprite, Color.white, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size, raycast: true);
            bg.type = UnityEngine.UI.Image.Type.Sliced;

            var field = bg.gameObject.AddComponent<InputField>();

            var textRt = Rect(bg.transform, "Text", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            textRt.offsetMin = new Vector2(22f, 6f);
            textRt.offsetMax = new Vector2(-22f, -6f);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = Palette.Ink;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            text.raycastTarget = false;
            textRt.gameObject.AddComponent<FontMarker>();

            var phRt = Rect(bg.transform, "Placeholder", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            phRt.offsetMin = new Vector2(22f, 6f);
            phRt.offsetMax = new Vector2(-22f, -6f);
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = font;
            ph.fontSize = fontSize;
            ph.fontStyle = FontStyle.Italic;
            ph.color = Palette.WithAlpha(Palette.InkLight, 0.55f);
            ph.text = placeholder;
            ph.alignment = TextAnchor.MiddleLeft;
            ph.horizontalOverflow = HorizontalWrapMode.Overflow;
            ph.verticalOverflow = VerticalWrapMode.Truncate;
            ph.supportRichText = false;
            ph.raycastTarget = false;
            phRt.gameObject.AddComponent<FontMarker>();

            field.targetGraphic = bg;
            field.textComponent = text;
            field.placeholder = ph;
            field.characterLimit = 12;
            field.lineType = InputField.LineType.SingleLine;
            field.contentType = InputField.ContentType.Standard;
            field.caretColor = Palette.Ink;
            field.customCaretColor = true;
            field.selectionColor = new Color(0.72f, 0.57f, 0.29f, 0.35f);
            field.text = value;
            return field;
        }
    }
}
