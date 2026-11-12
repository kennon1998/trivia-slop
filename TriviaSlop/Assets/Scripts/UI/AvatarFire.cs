using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// "On fire" effect for a hot streak: layered flickering flame tongues rising from the top of the
    /// head, a pulsing heat glow and drifting embers. Intensity grows with the streak length.
    /// Lives behind the avatar's body so the flames look like they burn out of the head.
    /// </summary>
    public class AvatarFire : MonoBehaviour
    {
        class Tongue
        {
            public RectTransform rt;
            public float baseH, baseW, seed, sway, x;
        }

        class Ember
        {
            public RectTransform rt;
            public Image img;
            public Vector2 vel;
            public float life, max;
        }

        readonly List<Tongue> _tongues = new();
        readonly List<Ember> _embers = new();
        RectTransform _root;
        Image _glow;
        float _size, _intensity = 1f, _shown, _nextEmber;
        bool _on;

        public bool On => _on;

        public static AvatarFire Create(RectTransform body, float size)
        {
            var rt = UIKit.Rect("Fire", body);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, -size * 0.32f); // flames start inside the head's top
            rt.sizeDelta = new Vector2(size, size);
            rt.SetAsFirstSibling(); // behind the body
            var f = rt.gameObject.AddComponent<AvatarFire>();
            f.Build(rt, size);
            return f;
        }

        void Build(RectTransform root, float size)
        {
            _root = root;
            _size = size;
            _glow = UIKit.Img(root, UIKit.Soft, Palette.Tangerine.A(0.5f), "Glow");
            _glow.rectTransform.anchorMin = _glow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            _glow.rectTransform.sizeDelta = new Vector2(size * 1.8f, size * 1.5f);
            _glow.rectTransform.anchoredPosition = new Vector2(0, size * 0.35f);

            // outer → inner layers: bubblegum-red, tangerine, lemon, cream core
            AddLayer(Palette.Bubblegum, new[] { -0.38f, -0.13f, 0.14f, 0.4f }, 0.38f, 0.95f);
            AddLayer(Palette.Tangerine, new[] { -0.27f, 0f, 0.27f }, 0.38f, 0.84f);
            AddLayer(Palette.Lemon, new[] { -0.12f, 0.1f }, 0.33f, 0.64f);
            AddLayer(Palette.Cream, new[] { 0f }, 0.26f, 0.44f);

            for (int i = 0; i < 10; i++)
            {
                var img = UIKit.Img(root, UIKit.Circle, Palette.Lemon, "Ember");
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                img.gameObject.SetActive(false);
                _embers.Add(new Ember { rt = img.rectTransform, img = img });
            }
            root.localScale = Vector3.zero;
            gameObject.SetActive(false);
        }

        void AddLayer(Color c, float[] xs, float width, float height)
        {
            foreach (var x in xs)
            {
                var img = UIKit.Img(_root, UIKit.Flame, c, "Tongue");
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                // the middle tongue of each layer is the tallest
                float h = height * (1f - Mathf.Abs(x) * 0.9f);
                _tongues.Add(new Tongue
                {
                    rt = rt, x = x, baseW = width * _size, baseH = h * _size,
                    seed = Random.value * 100f, sway = Random.Range(6f, 12f),
                });
            }
        }

        /// <summary>streak 3 = small fire, grows up to streak 7+.</summary>
        public void Set(bool on, int streak)
        {
            _intensity = Mathf.Lerp(0.9f, 1.3f, Mathf.InverseLerp(Avatar.FireAt, Avatar.FireAt + 4, streak));
            if (on == _on) return;
            _on = on;
            if (on)
            {
                gameObject.SetActive(true);
                Fx.ScaleTo(_root, 1f, 0.45f, Ease.OutElastic);
            }
            else Fx.ScaleTo(_root, 0f, 0.25f, Ease.InCubic);
        }

        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (!_on && _root.localScale.x < 0.01f && !Fx.IsBusy(_root))
            {
                gameObject.SetActive(false);
                return;
            }
            _shown = Mathf.MoveTowards(_shown, _intensity, dt * 2f);

            foreach (var tg in _tongues)
            {
                float n = Mathf.PerlinNoise(tg.seed, t * 4.5f);
                float n2 = Mathf.PerlinNoise(tg.seed + 31f, t * 3f);
                float h = tg.baseH * _shown * (0.75f + 0.5f * n);
                float w = tg.baseW * (0.9f + 0.2f * n2);
                tg.rt.sizeDelta = new Vector2(w, h);
                tg.rt.anchoredPosition = new Vector2(tg.x * _size + (n2 - 0.5f) * _size * 0.05f, 0);
                tg.rt.localRotation = Quaternion.Euler(0, 0, (n2 - 0.5f) * 2f * tg.sway - tg.x * 25f);
            }
            _glow.color = Palette.Tangerine.A(0.32f + 0.15f * Mathf.PerlinNoise(3.3f, t * 5f));

            if (t >= _nextEmber && _on)
            {
                _nextEmber = t + Random.Range(0.08f, 0.22f) / _shown;
                foreach (var e in _embers)
                {
                    if (e.rt.gameObject.activeSelf) continue;
                    e.rt.gameObject.SetActive(true);
                    e.rt.anchoredPosition = new Vector2(Random.Range(-0.25f, 0.25f) * _size, _size * 0.2f);
                    float s = Random.Range(0.035f, 0.07f) * _size;
                    e.rt.sizeDelta = new Vector2(s, s);
                    e.vel = new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.7f, 1.2f)) * _size;
                    e.life = 0;
                    e.max = Random.Range(0.5f, 0.9f);
                    e.img.color = Random.value < 0.5f ? Palette.Lemon : Palette.Tangerine;
                    break;
                }
            }
            foreach (var e in _embers)
            {
                if (!e.rt.gameObject.activeSelf) continue;
                e.life += dt;
                e.rt.anchoredPosition += (e.vel + new Vector2(Mathf.Sin((e.life + e.max) * 12f) * _size * 0.3f, 0)) * dt;
                float k = e.life / e.max;
                e.rt.localScale = Vector3.one * (1f - k);
                if (k >= 1f) e.rt.gameObject.SetActive(false);
            }
        }
    }
}
