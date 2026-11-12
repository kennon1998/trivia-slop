using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// Crying effect for a losing streak: tears well up under both eyes and stream down the
    /// cheeks, with a splash puddle at the bottom. Sits in front of the face.
    /// </summary>
    public class AvatarTears : MonoBehaviour
    {
        class Drop
        {
            public RectTransform rt;
            public Image img;
            public float y0, x, vel, life;
        }

        readonly List<Drop> _drops = new();
        RectTransform _root;
        RectTransform _poolL, _poolR;
        Vector2 _eyeL, _eyeR;
        float _size, _nextL, _nextR;
        bool _on;

        static readonly Color TearColor = Palette.Sky.Lighten(0.35f);

        public static AvatarTears Create(RectTransform face, float size, Vector2 eyeL, Vector2 eyeR)
        {
            var rt = UIKit.Rect("Tears", face).Stretch();
            var t = rt.gameObject.AddComponent<AvatarTears>();
            t._root = rt;
            t._size = size;
            t._eyeL = eyeL;
            t._eyeR = eyeR;
            t.Build();
            return t;
        }

        void Build()
        {
            _poolL = Puddle(_eyeL);
            _poolR = Puddle(_eyeR);
            for (int i = 0; i < 12; i++)
            {
                var img = UIKit.Img(_root, UIKit.Flame, TearColor, "Tear");
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.pivot = new Vector2(0.5f, 0.3f);
                img.gameObject.SetActive(false);
                _drops.Add(new Drop { rt = img.rectTransform, img = img });
            }
            gameObject.SetActive(false);
        }

        RectTransform Puddle(Vector2 eye)
        {
            // the "welling up" blob sitting on the lower lid
            var img = UIKit.Img(_root, UIKit.Circle, TearColor.A(0.9f), "Welling");
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = eye + new Vector2(0, -_size * 0.1f);
            rt.sizeDelta = new Vector2(_size * 0.2f, _size * 0.08f);
            return rt;
        }

        public void Set(bool on)
        {
            if (on == _on) return;
            _on = on;
            if (on)
            {
                gameObject.SetActive(true);
                _nextL = Time.unscaledTime;
                _nextR = Time.unscaledTime + 0.17f;
            }
        }

        void Spawn(Vector2 eye)
        {
            foreach (var d in _drops)
            {
                if (d.rt.gameObject.activeSelf) continue;
                d.rt.gameObject.SetActive(true);
                d.x = eye.x + Random.Range(-0.03f, 0.03f) * _size + Mathf.Sign(eye.x) * _size * 0.03f;
                d.y0 = eye.y - _size * 0.1f;
                d.vel = Random.Range(0.1f, 0.25f) * _size;
                d.life = 0;
                d.rt.anchoredPosition = new Vector2(d.x, d.y0);
                float s = _size * Random.Range(0.08f, 0.11f);
                d.rt.sizeDelta = new Vector2(s, s * 1.4f);
                d.img.color = TearColor;
                return;
            }
        }

        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            bool anyAlive = false;
            if (_on)
            {
                if (t >= _nextL) { Spawn(_eyeL); _nextL = t + Random.Range(0.22f, 0.4f); }
                if (t >= _nextR) { Spawn(_eyeR); _nextR = t + Random.Range(0.22f, 0.4f); }
                float wob = 1f + Mathf.Sin(t * 10f) * 0.12f;
                _poolL.localScale = _poolR.localScale = new Vector3(wob, 1f / wob, 1f);
            }
            _poolL.gameObject.SetActive(_on);
            _poolR.gameObject.SetActive(_on);

            foreach (var d in _drops)
            {
                if (!d.rt.gameObject.activeSelf) continue;
                anyAlive = true;
                d.life += dt;
                d.vel += _size * 2.2f * dt; // gravity
                var p = d.rt.anchoredPosition;
                p.y -= d.vel * dt;
                d.rt.anchoredPosition = p;
                float fall = d.y0 - p.y;
                float fade = Mathf.Clamp01(1f - (fall - _size * 0.3f) / (_size * 0.15f));
                d.img.color = TearColor.A(fade);
                d.rt.localScale = new Vector3(1f, 1f + Mathf.Min(0.6f, d.vel / _size * 0.3f), 1f);
                if (fade <= 0f) d.rt.gameObject.SetActive(false);
            }
            if (!_on && !anyAlive) gameObject.SetActive(false);
        }
    }
}
