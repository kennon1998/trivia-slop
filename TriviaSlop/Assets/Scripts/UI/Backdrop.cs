using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// Two living backgrounds that cross-fade:
    /// • Sky (main menu, Design/reference/main-menu-mockup.png): flat turquoise with huge lighter rounded
    ///   shapes breathing in the corners and colored dots bobbing near the edges.
    /// • Stage (in a room): grape gradient, slow-scrolling diagonal stripes, a top spotlight and
    ///   answer-colored glow blobs drifting at fractional speeds (2D parallax).
    /// </summary>
    public class Backdrop : MonoBehaviour
    {
        public enum Theme { Stage, Sky }

        RawImage _stripes;
        Image _spot;
        CanvasGroup _stage, _sky;
        Theme _theme = Theme.Stage;
        readonly List<(RectTransform rt, Vector2 home, float speed, float phase, float radius)> _blobs = new();
        readonly List<(RectTransform rt, Vector2 home, float phase, float amp)> _skyBits = new();
        Color _tint = Palette.White;
        public float pulse; // set >0 to briefly brighten (e.g. on correct answer)

        public static Backdrop Create(Transform parent)
        {
            var rt = UIKit.Rect("Backdrop", parent).Stretch();
            var b = rt.gameObject.AddComponent<Backdrop>();
            b.Build(rt);
            return b;
        }

        void Build(RectTransform root)
        {
            // ---------------- stage ----------------
            var stage = UIKit.Rect("Stage", root).Stretch();
            _stage = stage.Group();
            var grad = UIKit.Rect("Gradient", stage).Stretch().gameObject.AddComponent<RawImage>();
            grad.texture = UIKit.Gradient;
            grad.raycastTarget = false;

            // drifting glow blobs, back layer (slow, big) to front layer (faster, smaller)
            Color[] cols = { Palette.Bubblegum, Palette.Sky, Palette.Lemon, Palette.Mint, Palette.Tangerine, Palette.Sky, Palette.Bubblegum };
            for (int i = 0; i < cols.Length; i++)
            {
                float layer = i / (float)(cols.Length - 1);
                var img = UIKit.Img(stage, UIKit.Soft, cols[i].A(Mathf.Lerp(0.16f, 0.24f, layer)), "Blob");
                float size = Mathf.Lerp(900f, 420f, layer);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(size, size);
                var home = new Vector2(Random.Range(-900f, 900f), Random.Range(-480f, 480f));
                _blobs.Add((img.rectTransform, home, Mathf.Lerp(0.05f, 0.14f, layer), Random.value * 10f, Mathf.Lerp(120f, 260f, layer)));
            }

            _stripes = UIKit.Rect("Stripes", stage).Stretch().gameObject.AddComponent<RawImage>();
            _stripes.texture = UIKit.Stripes;
            _stripes.color = Palette.White.A(0.022f);
            _stripes.raycastTarget = false;

            _spot = UIKit.Img(stage, UIKit.Soft, Palette.StageGlow.Lighten(0.25f).A(0.35f), "Spotlight");
            _spot.rectTransform.anchorMin = _spot.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _spot.rectTransform.sizeDelta = new Vector2(1800, 900);
            _spot.rectTransform.anchoredPosition = new Vector2(0, -60);

            // ---------------- sky ----------------
            var sky = UIKit.Rect("Sky", root).Stretch();
            _sky = sky.Group();
            var baseImg = UIKit.Img(sky, null, Palette.Turquoise, "Base");
            baseImg.rectTransform.Stretch();
            // big soft-edged lighter shapes hugging the corners, like the mockup
            (Vector2 anchor, Vector2 pos, float size)[] shapes =
            {
                (new Vector2(0f, 1f), new Vector2(-120, 60), 1100f),   // top-left sweep
                (new Vector2(0f, 0f), new Vector2(120, -640), 1500f),  // bottom-left hill
                (new Vector2(1f, 0f), new Vector2(-60, -560), 1400f),  // bottom-right hill
                (new Vector2(1f, 1f), new Vector2(160, -180), 900f),   // top-right lobe
            };
            foreach (var (anchor, pos, size) in shapes)
            {
                var img = UIKit.Img(sky, UIKit.Circle, Palette.TurquoiseLight.A(0.55f), "Shape");
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = anchor;
                img.rectTransform.sizeDelta = new Vector2(size, size);
                img.rectTransform.anchoredPosition = pos;
                _skyBits.Add((img.rectTransform, pos, Random.value * 6f, 14f));
            }
            // little colored dots near the corners
            (Vector2 anchor, Vector2 pos, float size, Color c)[] dots =
            {
                (new Vector2(0f, 1f), new Vector2(125, -85), 90f, Palette.Lemon),
                (new Vector2(0f, 1f), new Vector2(70, -165), 64f, Palette.PlayerColor(6)),
                (new Vector2(1f, 1f), new Vector2(-105, -88), 100f, Palette.Coral),
                (new Vector2(1f, 1f), new Vector2(-65, -185), 54f, Palette.Lemon),
            };
            foreach (var (anchor, pos, size, c) in dots)
            {
                var img = UIKit.Img(sky, UIKit.Circle, c, "Dot");
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = anchor;
                img.rectTransform.sizeDelta = new Vector2(size, size);
                img.rectTransform.anchoredPosition = pos;
                _skyBits.Add((img.rectTransform, pos, Random.value * 6f, 10f));
            }
            _sky.alpha = 0f;
        }

        /// <summary>Cross-fades between the menu sky and the in-room stage.</summary>
        public void SetTheme(Theme theme, bool instant = false)
        {
            _theme = theme;
            float target = theme == Theme.Sky ? 1f : 0f;
            if (instant) _sky.alpha = target;
            else Fx.Fade(_sky, target, 0.35f);
        }

        /// <summary>Shift the stage glow toward a color (e.g. the correct answer's).</summary>
        public void Tint(Color c, float amount)
        {
            _tint = Color.Lerp(Palette.White, c, amount);
        }

        void Update()
        {
            float t = Time.unscaledTime;
            if (_sky.alpha > 0.001f)
            {
                foreach (var b in _skyBits)
                {
                    b.rt.anchoredPosition = b.home + new Vector2(Mathf.Sin(t * 0.5f + b.phase) * b.amp, Mathf.Cos(t * 0.7f + b.phase) * b.amp);
                    float s = 1f + Mathf.Sin(t * 0.9f + b.phase) * 0.03f;
                    b.rt.localScale = new Vector3(s, s, 1);
                }
            }
            if (_sky.alpha >= 0.999f) return; // the stage is fully covered

            var aspect = Mathf.Max(1f, Screen.width / (float)Mathf.Max(1, Screen.height));
            float scale = 1080f / 64f;
            _stripes.uvRect = new Rect(t * 0.02f, t * 0.01f, aspect * scale / 2f, scale / 2f);

            foreach (var b in _blobs)
            {
                var p = b.home + new Vector2(Mathf.Sin(t * b.speed + b.phase) * b.radius, Mathf.Cos(t * b.speed * 0.8f + b.phase * 1.3f) * b.radius * 0.6f);
                b.rt.anchoredPosition = p;
                float s = 1f + Mathf.Sin(t * b.speed * 2f + b.phase) * 0.08f + pulse * 0.25f;
                b.rt.localScale = new Vector3(s, s, 1);
            }

            pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 1.5f);
            var spot = Palette.StageGlow.Lighten(0.25f) * _tint;
            _spot.color = spot.A(0.32f + Mathf.Sin(t * 0.7f) * 0.04f + pulse * 0.25f);
        }
    }
}
