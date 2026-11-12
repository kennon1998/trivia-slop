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
        public static Sprite Flame;     // teardrop pointing up (flame tongues, tears)
        public static Sprite CrownArt;  // gold crown with jewels and ink outline
        public static Sprite Star;      // four-point twinkle
        public static Sprite Arc;       // thick round-capped arc (brows, happy eyes, gloss)
        public static Sprite ShadeMoon; // bottom crescent for character shading
        public static Sprite Cone;      // rounded triangle pointing up (party / wizard hats)
        public static Sprite Dome;      // top half circle, flat bottom (caps, beanies, helmets)
        public static Texture2D Stripes;
        public static Texture2D Gradient;

        public static TMP_FontAsset Display; // Lilita One — titles, buttons, numbers
        public static TMP_FontAsset Body;    // Fredoka — questions, names
        public static TMP_FontAsset Logo;    // Fredoka Bold — the TriviaSlop logo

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
            Flame = MakeFlame(64, 96);
            CrownArt = MakeCrown(256, 190);
            Star = MakeStar(64);
            Arc = MakeArc(128, 80);
            ShadeMoon = MakeShadeMoon(128);
            Cone = MakeCone(96, 128);
            Dome = MakeDome(128);
            Stripes = MakeStripes(64);
            Gradient = MakeGradient(4, 256);
            Display = Resources.Load<TMP_FontAsset>("Fonts/LilitaOne SDF");
            Body = Resources.Load<TMP_FontAsset>("Fonts/Fredoka SDF");
            if (!Display) Display = TMP_Settings.defaultFontAsset;
            if (!Body) Body = Display;
            Logo = Resources.Load<TMP_FontAsset>("Fonts/FredokaBold SDF");
            if (!Logo) Logo = Display;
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

        /// <summary>Teardrop: round bottom, tapering to a point at the top.</summary>
        static Sprite MakeFlame(int w, int h)
        {
            var t = NewTex(w, h);
            var px = new Color32[w * h];
            float r = w * 0.44f, cx = w / 2f, cy = r + 1f, tip = h - 1f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float d;
                if (fy <= cy) d = Vector2.Distance(new Vector2(fx, fy), new Vector2(cx, cy)) - r;
                else
                {
                    float k = Mathf.Clamp01((fy - cy) / (tip - cy));
                    float half = r * Mathf.Pow(1f - k, 1.35f);
                    d = Mathf.Abs(fx - cx) - half;
                    if (fy > tip) d = Mathf.Max(d, fy - tip);
                }
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Cov(d) * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0f));
        }

        /// <summary>An upward arc (like ∩) with round caps, 128 x 80.</summary>
        static Sprite MakeArc(int w, int h)
        {
            var t = NewTex(w, h);
            var px = new Color32[w * h];
            var c = new Vector2(w / 2f, -40f);
            const float R = 104f, thick = 15f;
            float a0 = 58f * Mathf.Deg2Rad, a1 = 122f * Mathf.Deg2Rad;
            var e0 = c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * R;
            var e1 = c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * R;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                var v = p - c;
                float ang = Mathf.Atan2(v.y, v.x);
                float d = ang >= a0 && ang <= a1
                    ? Mathf.Abs(v.magnitude - R) - thick / 2f
                    : Mathf.Min(Vector2.Distance(p, e0), Vector2.Distance(p, e1)) - thick / 2f;
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Cov(d) * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Circle minus an upward-shifted circle: the shaded crescent on a sphere's underside.</summary>
        static Sprite MakeShadeMoon(int size)
        {
            var t = NewTex(size, size);
            var px = new Color32[size * size];
            float r = size / 2f - 1;
            var c = new Vector2(size / 2f, size / 2f);
            var c2 = c + new Vector2(-size * 0.04f, size * 0.13f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float inMain = Cov(Vector2.Distance(p, c) - r);
                float outShift = Mathf.Clamp01((Vector2.Distance(p, c2) - r * 0.97f) / 6f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(inMain * outShift * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Isosceles triangle, base at the bottom, softly rounded corners.</summary>
        static Sprite MakeCone(int w, int h)
        {
            var t = NewTex(w, h);
            var px = new Color32[w * h];
            var a = new Vector2(4, 4); var b = new Vector2(w - 4, 4); var c = new Vector2(w / 2f, h - 4);
            var tri = new[] { a, b, c };
            const float round = 3f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(SegDist(p, a, b), Mathf.Min(SegDist(p, b, c), SegDist(p, c, a)));
                d = (InPoly(p, tri) ? -d : d) - round;
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Cov(d) * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0f));
        }

        /// <summary>Upper half of a circle with a flat bottom edge.</summary>
        static Sprite MakeDome(int size)
        {
            int h = size / 2;
            var t = NewTex(size, h);
            var px = new Color32[size * h];
            float r = size / 2f - 1;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Max(Vector2.Distance(p, new Vector2(size / 2f, 0)) - r, 1f - p.y);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Cov(d) * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, h), new Vector2(0.5f, 0f));
        }

        static Sprite MakeStar(int size)
        {
            var t = NewTex(size, size);
            var px = new Color32[size * size];
            float c = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - c) / c, dy = Mathf.Abs(y + 0.5f - c) / c;
                // astroid-like four point star: |x|^0.5 + |y|^0.5 <= 1
                float v = Mathf.Sqrt(dx) + Mathf.Sqrt(dy);
                float a = Mathf.Clamp01((1f - v) * size * 0.25f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * k);
        }

        static bool InPoly(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        /// <summary>Gold crown: three spikes topped with balls, a jeweled band, chunky ink outline.</summary>
        static Sprite MakeCrown(int w, int h)
        {
            var t = NewTex(w, h);
            var px = new Color32[w * h];
            const float ink = 8f;
            // body outline (y up), drawn inside a margin so the ink outline fits
            var poly = new[]
            {
                new Vector2(36, 22), new Vector2(220, 22), new Vector2(234, 136), new Vector2(178, 92),
                new Vector2(128, 152), new Vector2(78, 92), new Vector2(22, 136),
            };
            var balls = new[] { new Vector2(22, 140), new Vector2(128, 158), new Vector2(234, 140) };
            const float ballR = 15f;
            var jewels = new[] { (new Vector2(80, 44), 10f, Palette.Bubblegum), (new Vector2(128, 46), 13f, Palette.Sky), (new Vector2(176, 44), 10f, Palette.Mint) };
            Color goldTop = Palette.Lemon.Lighten(0.25f), goldBot = Palette.Lemon, band = Palette.Tangerine.Lighten(0.15f);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float edge = float.MaxValue;
                for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++) edge = Mathf.Min(edge, SegDist(p, poly[j], poly[i]));
                float d = InPoly(p, poly) ? -edge : edge;
                foreach (var b in balls) d = Mathf.Min(d, Vector2.Distance(p, b) - ballR);

                float outer = Cov(d - ink);  // ink silhouette
                if (outer <= 0f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                float inner = Cov(d);        // gold fill
                Color gold = Color.Lerp(goldBot, goldTop, y / (float)h);
                if (y < 62 && d < 0) gold = band;                       // the band
                if (d < 0 && d > -7 && p.x < 128 && y > 62) gold = Color.Lerp(gold, Palette.Cream, 0.45f); // left-edge shine
                foreach (var b in balls)
                {
                    float sd = Vector2.Distance(p, b + new Vector2(-5, 5));
                    if (sd < 5f) gold = Color.Lerp(gold, Palette.Cream, 0.8f);  // specular on tip balls
                }
                Color c = Color.Lerp(Palette.Ink, gold, inner);
                foreach (var (jc, jr, jcol) in jewels)
                {
                    float jd = Vector2.Distance(p, jc) - jr;
                    if (jd < 3f)
                    {
                        Color jewel = Vector2.Distance(p, jc + new Vector2(-jr * 0.35f, jr * 0.35f)) < jr * 0.35f ? Color.Lerp(jcol, Palette.Cream, 0.7f) : jcol;
                        c = Color.Lerp(c, Palette.Ink, Cov(jd - 3f));
                        c = Color.Lerp(c, jewel, Cov(jd));
                    }
                }
                c.a = outer;
                px[y * w + x] = c;
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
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

