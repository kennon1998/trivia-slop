using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>A few four-point stars that pop in and out around an object (crowns, trophies).</summary>
    public class Twinkle : MonoBehaviour
    {
        RectTransform[] _stars;
        float[] _phase;
        float _size;

        public void Build(float size)
        {
            _size = size;
            var root = (RectTransform)transform;
            Vector2[] spots = { new(-0.55f, 0.45f), new(0.58f, 0.3f), new(0.15f, 0.62f) };
            _stars = new RectTransform[spots.Length];
            _phase = new float[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var img = UIKit.Img(root, UIKit.Star, Palette.Cream, "Star");
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.anchoredPosition = new Vector2(spots[i].x * size, spots[i].y * size);
                img.rectTransform.sizeDelta = Vector2.one * size * (i == 2 ? 0.2f : 0.26f);
                _stars[i] = img.rectTransform;
                _phase[i] = i * 0.37f + Random.value * 0.2f;
            }
        }

        void Update()
        {
            if (_stars == null) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _stars.Length; i++)
            {
                // each star flashes briefly once per ~1.6 s cycle
                float c = Mathf.Repeat(t * 0.62f + _phase[i], 1f);
                float s = c < 0.25f ? Mathf.Sin(c / 0.25f * Mathf.PI) : 0f;
                _stars[i].localScale = Vector3.one * s;
                _stars[i].localRotation = Quaternion.Euler(0, 0, c * 90f);
            }
        }
    }
}
