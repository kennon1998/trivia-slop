using UnityEngine;

namespace TriviaSlop
{
    /// <summary>Makes a small flame icon flicker (squash/stretch and sway driven by noise).</summary>
    public class Flicker : MonoBehaviour
    {
        float _seed;

        void Awake() => _seed = Random.value * 50f;

        void Update()
        {
            float t = Time.unscaledTime;
            float n = Mathf.PerlinNoise(_seed, t * 6f);
            float m = Mathf.PerlinNoise(_seed + 9f, t * 4f);
            transform.localScale = new Vector3(0.92f + 0.12f * m, 0.85f + 0.3f * n, 1f);
            transform.localRotation = Quaternion.Euler(0, 0, (m - 0.5f) * 14f);
        }
    }
}
