using System;
using System.Collections;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>Easing curves (standard formulas, easings.net) and a coroutine tween helper.</summary>
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float InCubic(float t) => t * t * t;
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static float OutElastic(float t)
        {
            const float c4 = 2f * Mathf.PI / 3f;
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        /// <summary>
        /// Runs apply(eased t) every frame for duration seconds. Unscaled time by default so UI motion
        /// survives timeScale 0. Stops early if guard is destroyed.
        /// </summary>
        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease,
            UnityEngine.Object guard = null, bool unscaled = true, float delay = 0f)
        {
            bool guarded = guard != null;
            if (delay > 0f)
            {
                for (float d = 0f; d < delay; d += unscaled ? Time.unscaledDeltaTime : Time.deltaTime)
                    yield return null;
            }
            if (duration <= 0f)
            {
                if (!guarded || guard) apply(ease(1f));
                yield break;
            }
            for (float t = 0f; t < 1f; t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) / duration)
            {
                if (guarded && !guard) yield break;
                apply(ease(t));
                yield return null;
            }
            if (!guarded || guard) apply(ease(1f));
        }
    }
}
