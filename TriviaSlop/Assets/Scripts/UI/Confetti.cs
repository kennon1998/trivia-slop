using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// UI-space confetti (overlay canvases don't render particle systems). Pooled paper bits with
    /// gravity, drag, spin and a 3D-ish flutter (x-scale wobble).
    /// </summary>
    public class Confetti : MonoBehaviour
    {
        class Bit
        {
            public RectTransform rt;
            public Image img;
            public Vector2 vel;
            public float spin, flutter, flutterSpeed, life, maxLife;
            public bool alive;
        }

        readonly List<Bit> _bits = new();
        RectTransform _root;
        public static Confetti I { get; private set; }

        public static Confetti Create(Transform parent)
        {
            var rt = UIKit.Rect("Confetti", parent).Stretch();
            I = rt.gameObject.AddComponent<Confetti>();
            I._root = rt;
            for (int i = 0; i < 220; i++) I.MakeBit();
            return I;
        }

        Bit MakeBit()
        {
            var img = UIKit.Img(_root, UIKit.Rounded, Palette.White, "Bit");
            img.type = Image.Type.Simple;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.gameObject.SetActive(false);
            var b = new Bit { rt = img.rectTransform, img = img };
            _bits.Add(b);
            return b;
        }

        /// <summary>Burst from a canvas-space point (center origin), upward cone.</summary>
        public void Burst(Vector2 at, int count, float power = 1f, Color[] colors = null, float spread = 70f)
        {
            colors ??= Palette.Answer;
            for (int i = 0; i < count; i++)
            {
                var b = Get();
                float ang = (90f + Random.Range(-spread, spread)) * Mathf.Deg2Rad;
                float speed = Random.Range(700f, 1400f) * power;
                Spawn(b, at, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed, colors[Random.Range(0, colors.Length)]);
            }
        }

        /// <summary>Rain from the top edge across the screen.</summary>
        public void Rain(int count, Color[] colors = null)
        {
            colors ??= Palette.Players;
            for (int i = 0; i < count; i++)
            {
                var b = Get();
                var at = new Vector2(Random.Range(-1000f, 1000f), 600f + Random.Range(0f, 500f));
                Spawn(b, at, new Vector2(Random.Range(-150f, 150f), Random.Range(-200f, 0f)), colors[Random.Range(0, colors.Length)]);
                b.maxLife = 4.5f;
            }
        }

        void Spawn(Bit b, Vector2 at, Vector2 vel, Color c)
        {
            b.alive = true;
            b.rt.gameObject.SetActive(true);
            b.rt.anchoredPosition = at;
            b.rt.sizeDelta = Random.value < 0.3f ? new Vector2(16, 16) : new Vector2(Random.Range(10f, 16f), Random.Range(20f, 30f));
            b.img.sprite = b.rt.sizeDelta.x == b.rt.sizeDelta.y ? UIKit.Circle : UIKit.Rounded;
            b.img.color = c;
            b.vel = vel;
            b.spin = Random.Range(-540f, 540f);
            b.flutter = Random.value * 6f;
            b.flutterSpeed = Random.Range(6f, 14f);
            b.life = 0;
            b.maxLife = Random.Range(2.2f, 3.2f);
            b.rt.SetAsLastSibling();
        }

        Bit Get()
        {
            foreach (var b in _bits) if (!b.alive) return b;
            // recycle the oldest
            Bit oldest = _bits[0];
            foreach (var b in _bits) if (b.life > oldest.life) oldest = b;
            return oldest;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var b in _bits)
            {
                if (!b.alive) continue;
                b.life += dt;
                b.vel += Vector2.down * 1500f * dt;
                b.vel *= 1f - 2.2f * dt;                     // air drag
                b.vel.y = Mathf.Max(b.vel.y, -380f);          // terminal velocity: it floats
                b.flutter += b.flutterSpeed * dt;
                b.rt.anchoredPosition += (b.vel + new Vector2(Mathf.Sin(b.flutter) * 60f, 0)) * dt;
                b.rt.localRotation = Quaternion.Euler(0, 0, b.rt.localEulerAngles.z + b.spin * dt);
                b.rt.localScale = new Vector3(Mathf.Cos(b.flutter), 1f, 1f);
                float fade = Mathf.Clamp01((b.maxLife - b.life) / 0.5f);
                var c = b.img.color;
                c.a = fade;
                b.img.color = c;
                if (b.life >= b.maxLife || b.rt.anchoredPosition.y < -700f)
                {
                    b.alive = false;
                    b.rt.gameObject.SetActive(false);
                }
            }
        }
    }
}
