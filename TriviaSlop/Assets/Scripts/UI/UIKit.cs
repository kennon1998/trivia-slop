using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// Procedural sprites and UI builders. Every panel is a palette-colored rounded card with an
    /// ink outline and drop shadow — the default uGUI skin never appears.
    /// </summary>
    public static class UIKit
    {
        public static Sprite Rounded;   // 9-sliced rounded rect, radius 32
        public static Sprite Circle;
        public static Sprite Soft;      // radial soft glow
        public static Sprite Semi;      // bottom half circle (smile)
        public static Sprite Ring;      // circle outline
        public static Texture2D Stripes;
        public static Texture2D Gradient;

        public static TMP_FontAsset Display; // Lilita One — titles, buttons, numbers
        public static TMP_FontAsset Body;    // Fredoka — questions, names

        static bool _ready;

        // the project enters Play mode without a domain reload, so statics must be reset by hand
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _ready = false;

        public static void Init()
        {
            if (_ready) return;
            _ready = true;
            Rounded = MakeRounded(128, 32);
            Circle = MakeCircle(128, false);
            Ring = MakeCircle(128, true);
            Soft = MakeSoft(128);
            Semi = MakeSemi(128);
            Stripes = MakeStripes(64);
            Gradient = MakeGradient(4, 256);
            Display = Resources.Load<TMP_FontAsset>("Fonts/LilitaOne SDF");
            Body = Resources.Load<TMP_FontAsset>("Fonts/Fredoka SDF");
            if (!Display) Display = TMP_Settings.defaultFontAsset;
            if (!Body) Body = Display;
        }

        // ---------------- procedural sprites ----------------

        static float Cov(float d) => Mathf.Clamp01(0.5f - d); // 1px anti-aliased coverage from signed distance

        static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            return t;
        }

        static Sprite MakeRounded(int size, int r)
        {
            var t = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, size - r);
                float cy = Mathf.Clamp(y + 0.5f, r, size - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - r;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Cov(d) * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r + 2, r + 2, r + 2, r + 2));
        }

        static Sprite MakeCircle(int size, bool ring)
        {
            var t = NewTex(size, size);
            var px = new Color32[size * size];
            float rad = size / 2f - 1;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) - rad;
                float a = ring ? Cov(Mathf.Abs(d + 6) - 6) : Cov(d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeSemi(int size)
        {
            var t = NewTex(size, size / 2);
            var px = new Color32[size * size / 2];
            float rad = size / 2f - 1;
            for (int y = 0; y < size / 2; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) - rad;
                float top = (y + 0.5f) - size / 2f; // flat edge along the top
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Cov(Mathf.Max(d, top)) * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size / 2), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeSoft(int size)
        {
            var t = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Texture2D MakeStripes(int size)
        {
            var t = NewTex(size, size);
            t.wrapMode = TextureWrapMode.Repeat;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = ((x + y) % size) / (float)size;
                float a = v < 0.5f ? 1f : 0f;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static Texture2D MakeGradient(int w, int h)
        {
            var t = NewTex(w, h);
            for (int y = 0; y < h; y++)
            {
                float k = y / (h - 1f);
                var c = k > 0.5f
                    ? Color.Lerp(Palette.Stage, Palette.StageGlow, (k - 0.5f) * 2f)
                    : Color.Lerp(Palette.StageDeep, Palette.Stage, k * 2f);
                for (int x = 0; x < w; x++) t.SetPixel(x, y, c);
            }
            t.Apply();
            return t;
        }

        // ---------------- builders ----------------

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Anchors at (ax, ay) in 0..1, positioned at pos with size.</summary>
        public static RectTransform Place(this RectTransform rt, float ax, float ay, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Img(Transform parent, Sprite sprite, Color color, string name = "Image")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sprite == Rounded ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color, bool display = true,
            TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "Text")
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = display ? Display : Body;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>Drop shadow + ink outline + fill. Returns the fill image; content goes inside it.</summary>
        public static Image Card(Transform parent, Color fill, string name = "Card", float outline = 6f, float shadow = 10f)
        {
            var root = Rect(name, parent);
            var sh = Img(root, Rounded, Palette.Ink.A(0.55f), "Shadow");
            sh.rectTransform.Stretch(-outline, -outline, -outline + shadow, -outline - shadow);
            var border = Img(root, Rounded, Palette.Ink, "Outline");
            border.rectTransform.Stretch(-outline, -outline, -outline, -outline);
            var f = Img(root, Rounded, fill, "Fill");
            f.rectTransform.Stretch();
            // top highlight for a candy sheen
            // thin candy sheen along the top edge (fixed height so big panels don't get a slab)
            var shine = Img(f.transform, Rounded, Palette.White.A(fill.grayscale > 0.5f ? 0.28f : 0.07f), "Shine");
            shine.rectTransform.anchorMin = new Vector2(0, 1);
            shine.rectTransform.anchorMax = Vector2.one;
            shine.rectTransform.pivot = new Vector2(0.5f, 1f);
            shine.rectTransform.offsetMin = new Vector2(14, -30);
            shine.rectTransform.offsetMax = new Vector2(-14, -7);
            return f;
        }

        public static JuicyButton Button(Transform parent, string label, Color fill, Action onClick, float fontSize = 44f, Color? textColor = null)
        {
            var root = Rect("Button " + label, parent);
            var fillImg = Card(root, fill, "Body");
            fillImg.transform.parent.GetComponent<RectTransform>().Stretch();
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Palette.Clear;
            hit.raycastTarget = true;
            var text = Text(fillImg.transform, label, fontSize, textColor ?? Palette.Cream);
            text.rectTransform.Stretch(16, 16, 4, 8);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = 18;
            Shadowed(text);
            var b = root.gameObject.AddComponent<JuicyButton>();
            b.Setup(fillImg, text, fill, onClick);
            return b;
        }

        /// <summary>Gives a TMP label a soft ink underlay (drop shadow) via a material instance.</summary>
        public static void Shadowed(TMP_Text t, float offset = -0.8f, float softness = 0.2f)
        {
            if (!t.font) return;
            var mat = new Material(t.font.material);
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", Palette.Ink.A(0.8f));
            mat.SetFloat("_UnderlayOffsetY", offset);
            mat.SetFloat("_UnderlayOffsetX", 0.2f);
            mat.SetFloat("_UnderlaySoftness", softness);
            mat.SetFloat("_UnderlayDilate", 0.2f);
            t.fontMaterial = mat;
        }

        /// <summary>Thick ink outline on display text (title logos, big numbers).</summary>
        public static void Outlined(TMP_Text t, float width = 0.25f)
        {
            if (!t.font) return;
            var mat = new Material(t.font.material);
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetColor("_OutlineColor", Palette.Ink);
            mat.SetFloat("_OutlineWidth", width);
            mat.SetFloat("_FaceDilate", width * 0.6f);
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", Palette.Ink.A(0.9f));
            mat.SetFloat("_UnderlayOffsetY", -0.9f);
            mat.SetFloat("_UnderlayDilate", width);
            t.fontMaterial = mat;
        }

        public static CanvasGroup Group(this RectTransform rt)
        {
            var g = rt.GetComponent<CanvasGroup>();
            return g ? g : rt.gameObject.AddComponent<CanvasGroup>();
        }
    }
}

