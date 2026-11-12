using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>Composite widgets: inputs, sliders, pills, circle buttons, check marks.</summary>
    public static class Widgets
    {
        /// <summary>A rounded pill label (category, round counter, HOST tag…).</summary>
        public static TextMeshProUGUI Pill(Transform parent, string text, Color fill, Color textColor, float fontSize, out RectTransform root)
        {
            root = UIKit.Rect("Pill", parent);
            var f = UIKit.Card(root, fill, "Body", 4f, 6f);
            f.transform.parent.GetComponent<RectTransform>().Stretch();
            var t = UIKit.Text(f.transform, text, fontSize, textColor);
            t.rectTransform.Stretch(18, 18, 2, 6);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMax = fontSize;
            t.fontSizeMin = 14;
            return t;
        }

        public static TMP_InputField Input(Transform parent, string placeholder, float fontSize, int charLimit, out RectTransform root)
        {
            root = UIKit.Rect("Input", parent);
            root.gameObject.SetActive(false); // configure before TMP_InputField enables
            var fill = UIKit.Card(root, Palette.Cream, "Body", 6f, 8f);
            fill.transform.parent.GetComponent<RectTransform>().Stretch();

            var viewport = UIKit.Rect("Viewport", fill.transform).Stretch(24, 24, 6, 10);
            viewport.gameObject.AddComponent<RectMask2D>();

            var ph = UIKit.Text(viewport, placeholder, fontSize, Palette.Ink.A(0.35f), false, TextAlignmentOptions.Left, "Placeholder");
            ph.rectTransform.Stretch();
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            ph.alignment = TextAlignmentOptions.MidlineLeft;

            var text = UIKit.Text(viewport, "", fontSize, Palette.Ink, false, TextAlignmentOptions.Left, "Text");
            text.rectTransform.Stretch();
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.MidlineLeft;

            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Palette.Clear;

            var input = root.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = viewport;
            input.textComponent = text;
            input.placeholder = ph;
            input.fontAsset = UIKit.Body;
            input.pointSize = fontSize;
            input.characterLimit = charLimit;
            input.caretColor = Palette.Ink;
            input.caretWidth = 3;
            input.customCaretColor = true;
            input.selectionColor = Palette.Sky.A(0.4f);
            input.targetGraphic = fill;
            input.lineType = TMP_InputField.LineType.SingleLine;
            var colors = input.colors;
            colors.normalColor = Palette.Cream;
            colors.highlightedColor = Palette.Cream;
            colors.selectedColor = Palette.White;
            colors.pressedColor = Palette.Cream;
            input.colors = colors;
            root.gameObject.SetActive(true);
            return input;
        }

        /// <summary>Circle button (color swatches, arrows, steppers).</summary>
        public static JuicyButton CircleButton(Transform parent, Color fill, float size, Action onClick, string label = "", Color? labelColor = null)
        {
            var root = UIKit.Rect("CircleButton", parent);
            root.sizeDelta = new Vector2(size, size);
            var hit = root.gameObject.AddComponent<Image>();
            hit.sprite = UIKit.Circle;
            hit.color = Palette.Clear;
            var visual = UIKit.Rect("Visual", root).Stretch();
            var shadow = UIKit.Img(visual, UIKit.Circle, Palette.Ink.A(0.5f), "Shadow");
            shadow.rectTransform.Stretch(-4, -4, 4, -12);
            var outline = UIKit.Img(visual, UIKit.Circle, Palette.Ink, "Outline");
            outline.rectTransform.Stretch(-5, -5, -5, -5);
            var f = UIKit.Img(visual, UIKit.Circle, fill, "Fill");
            f.rectTransform.Stretch();
            var t = UIKit.Text(f.transform, label, size * 0.5f, labelColor ?? Palette.Cream);
            t.rectTransform.Stretch(0, 0, 0, size * 0.06f);
            var b = root.gameObject.AddComponent<JuicyButton>();
            b.Setup(f, t, fill, onClick);
            return b;
        }

        public static Slider Slider(Transform parent, float value, Action<float> onChange, out RectTransform root)
        {
            root = UIKit.Rect("Slider", parent);
            root.gameObject.SetActive(false);
            var bg = UIKit.Img(root, UIKit.Rounded, Palette.InkSoft, "Track");
            bg.rectTransform.anchorMin = new Vector2(0, 0.3f);
            bg.rectTransform.anchorMax = new Vector2(1, 0.7f);
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = UIKit.Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0, 0.3f);
            fillArea.anchorMax = new Vector2(1, 0.7f);
            fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
            var fill = UIKit.Img(fillArea, UIKit.Rounded, Palette.Tangerine, "Fill");
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = UIKit.Rect("Handle Area", root).Stretch(20, 20);
            var handleRt = UIKit.Rect("Handle", handleArea);
            handleRt.sizeDelta = new Vector2(52, 0);
            var hOutline = UIKit.Img(handleRt, UIKit.Circle, Palette.Ink, "Outline");
            hOutline.rectTransform.anchorMin = hOutline.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            hOutline.rectTransform.sizeDelta = new Vector2(56, 56);
            var handle = UIKit.Img(handleRt, UIKit.Circle, Palette.Cream, "Knob");
            handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            handle.rectTransform.sizeDelta = new Vector2(44, 44);
            handle.raycastTarget = true;

            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Palette.Clear;

            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handleRt;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0;
            s.maxValue = 1;
            s.value = value;
            s.onValueChanged.AddListener(v => onChange(v));
            root.gameObject.SetActive(true);
            return s;
        }

        /// <summary>A chunky check mark built from two rounded bars.</summary>
        public static RectTransform Check(Transform parent, float size, Color color)
        {
            var root = UIKit.Rect("Check", parent);
            root.sizeDelta = new Vector2(size, size);
            var bg = UIKit.Img(root, UIKit.Circle, Palette.Ink, "Outline");
            bg.rectTransform.Stretch(-3, -3, -3, -3);
            var c = UIKit.Img(root, UIKit.Circle, color, "Fill");
            c.rectTransform.Stretch();
            var a = UIKit.Img(c.transform, UIKit.Rounded, Palette.Ink, "Short");
            a.type = Image.Type.Simple;
            a.rectTransform.Place(0.5f, 0.5f, new Vector2(-size * 0.14f, -size * 0.05f), new Vector2(size * 0.14f, size * 0.36f));
            a.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var b = UIKit.Img(c.transform, UIKit.Rounded, Palette.Ink, "Long");
            b.type = Image.Type.Simple;
            b.rectTransform.Place(0.5f, 0.5f, new Vector2(size * 0.08f, size * 0.04f), new Vector2(size * 0.14f, size * 0.6f));
            b.rectTransform.localRotation = Quaternion.Euler(0, 0, -40);
            return root;
        }

        /// <summary>Little crown for the host / leader, built from primitives.</summary>
        public static RectTransform Crown(Transform parent, float size)
        {
            var root = UIKit.Rect("Crown", parent);
            root.sizeDelta = new Vector2(size, size * 0.7f);
            var outline = UIKit.Img(root, UIKit.Rounded, Palette.Ink, "Base Outline");
            outline.type = Image.Type.Simple;
            outline.rectTransform.Place(0.5f, 0.2f, Vector2.zero, new Vector2(size * 1.0f, size * 0.36f));
            var band = UIKit.Img(root, UIKit.Rounded, Palette.Lemon, "Base");
            band.type = Image.Type.Simple;
            band.rectTransform.Place(0.5f, 0.2f, Vector2.zero, new Vector2(size * 0.88f, size * 0.26f));
            for (int i = -1; i <= 1; i++)
            {
                var o = UIKit.Img(root, UIKit.Circle, Palette.Ink, "Point Outline");
                o.rectTransform.Place(0.5f + i * 0.36f, 0.72f, Vector2.zero, new Vector2(size * 0.3f, size * 0.3f));
                var p = UIKit.Img(root, UIKit.Circle, Palette.Lemon, "Point");
                p.rectTransform.Place(0.5f + i * 0.36f, 0.72f, Vector2.zero, new Vector2(size * 0.2f, size * 0.2f));
                var post = UIKit.Img(root, UIKit.Rounded, Palette.Lemon, "Post");
                post.type = Image.Type.Simple;
                post.rectTransform.Place(0.5f + i * 0.36f, 0.45f, Vector2.zero, new Vector2(size * 0.1f, size * 0.36f));
            }
            return root;
        }
    }
}
