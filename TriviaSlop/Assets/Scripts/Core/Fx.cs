using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>
    /// Shared tween runner plus the juice recipes. One tween per (target, channel) so a new pop on
    /// a button cancels the previous one instead of fighting it.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        static Fx _instance;
        readonly Dictionary<(Object, string), Coroutine> _running = new();

        // ---- Tunables (visible in the inspector on the Fx object) ----
        public float popScale = 1.18f;
        public float popTime = 0.18f;
        public float hoverScale = 1.06f;
        public float pressScale = 0.92f;
        public float slideTime = 0.35f;

        public static Fx I
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("Fx");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<Fx>();
                }
                return _instance;
            }
        }

        public static Coroutine Run(IEnumerator routine) => I.StartCoroutine(routine);

        /// <summary>Runs a tween on a named channel of a target, replacing any tween already on that channel.</summary>
        public static void Play(Object target, string channel, IEnumerator routine)
        {
            if (target == null) return;
            var key = (target, channel);
            if (I._running.TryGetValue(key, out var old) && old != null) I.StopCoroutine(old);
            I._running[key] = I.StartCoroutine(Wrap(key, routine));
        }

        /// <summary>True while a scale or hop tween owns this transform (idle animation should yield).</summary>
        public static bool IsBusy(Object target)
        {
            if (target == null || _instance == null) return false;
            var id = target;
            return _instance._running.ContainsKey((id, "scale")) || _instance._running.ContainsKey((id, "hop"));
        }

        public static void Stop(Object target, string channel)
        {
            if (target == null || _instance == null) return;
            var key = (target, channel);
            if (I._running.TryGetValue(key, out var old) && old != null) I.StopCoroutine(old);
            I._running.Remove(key);
        }

        static IEnumerator Wrap((Object, string) key, IEnumerator routine)
        {
            yield return routine;
            I._running.Remove(key);
        }

        // ---------------- recipes ----------------

        /// <summary>Scale pop: base → base*amount → base, OutBack.</summary>
        public static void Pop(Transform t, float amount = 0f, float time = 0f)
        {
            if (!t) return;
            amount = amount > 0 ? amount : I.popScale;
            time = time > 0 ? time : I.popTime;
            Play(t, "scale", PopRoutine(t, amount, time));
        }

        static IEnumerator PopRoutine(Transform t, float amount, float time)
        {
            var baseScale = Vector3.one;
            yield return Ease.Tween(time * 0.4f, k => t.localScale = Vector3.LerpUnclamped(baseScale, baseScale * amount, k), Ease.OutCubic, t);
            yield return Ease.Tween(time * 0.6f, k => t.localScale = Vector3.LerpUnclamped(baseScale * amount, baseScale, k), Ease.OutBack, t);
        }

        public static void ScaleTo(Transform t, float target, float time, System.Func<float, float> ease = null, float delay = 0f)
        {
            if (!t) return;
            var from = t.localScale;
            var to = Vector3.one * target;
            Play(t, "scale", Ease.Tween(time, k => t.localScale = Vector3.LerpUnclamped(from, to, k), ease ?? Ease.OutBack, t, true, delay));
        }

        /// <summary>Squash-and-stretch hop (used for avatars when they answer / join).</summary>
        public static void Hop(RectTransform t, float height = 40f, float time = 0.45f)
        {
            if (!t) return;
            var basePos = RestPosition(t, "hop");
            Play(t, "hop", HopRoutine(t, height, time, basePos));
        }

        /// <summary>
        /// Where a bouncing/shaking object really rests. If the same effect is restarted while the
        /// object is still mid-air (e.g. clicking through hats quickly), the new run must start from
        /// the original rest spot, not the current offset, or the object creeps away each time.
        /// </summary>
        static Vector2 RestPosition(RectTransform t, string channel)
        {
            var key = (t as Object, channel);
            if (I._running.ContainsKey(key) && I._rest.TryGetValue(key, out var rest)) return rest;
            I._rest[key] = t.anchoredPosition;
            return t.anchoredPosition;
        }

        readonly Dictionary<(Object, string), Vector2> _rest = new();

        static IEnumerator HopRoutine(RectTransform t, float height, float time, Vector2 basePos)
        {
            t.anchoredPosition = basePos;
            // anticipation squash
            yield return Ease.Tween(0.08f, k => t.localScale = new Vector3(1f + 0.15f * k, 1f - 0.18f * k, 1f), Ease.OutCubic, t);
            yield return Ease.Tween(time, k =>
            {
                float arc = 4f * k * (1f - k);
                t.anchoredPosition = basePos + Vector2.up * (height * arc);
                float stretch = 1f + 0.12f * (1f - Mathf.Abs(2f * k - 1f));
                t.localScale = new Vector3(1f / stretch, stretch, 1f);
            }, Ease.Linear, t);
            t.anchoredPosition = basePos;
            // landing squash
            yield return Ease.Tween(0.1f, k => t.localScale = new Vector3(1f + 0.12f * (1 - k), 1f - 0.15f * (1 - k), 1f), Ease.OutCubic, t);
            t.localScale = Vector3.one;
        }

        /// <summary>Horizontal shake for wrong answers / errors.</summary>
        public static void Shake(RectTransform t, float amount = 18f, float time = 0.4f)
        {
            if (!t) return;
            var basePos = RestPosition(t, "shake");
            Play(t, "shake", ShakeRoutine(t, amount, time, basePos));
        }

        static IEnumerator ShakeRoutine(RectTransform t, float amount, float time, Vector2 basePos)
        {
            yield return Ease.Tween(time, k =>
            {
                float damp = 1f - k;
                t.anchoredPosition = basePos + Vector2.right * (Mathf.Sin(k * Mathf.PI * 8f) * amount * damp);
            }, Ease.Linear, t);
            t.anchoredPosition = basePos;
        }

        public static void Fade(CanvasGroup g, float to, float time, float delay = 0f)
        {
            if (!g) return;
            float from = g.alpha;
            Play(g, "fade", Ease.Tween(time, k => g.alpha = Mathf.Lerp(from, to, k), Ease.OutCubic, g, true, delay));
        }

        public static void MoveTo(RectTransform t, Vector2 to, float time, System.Func<float, float> ease = null, float delay = 0f)
        {
            if (!t) return;
            var from = t.anchoredPosition;
            Play(t, "move", Ease.Tween(time, k => t.anchoredPosition = Vector2.LerpUnclamped(from, to, k), ease ?? Ease.OutCubic, t, true, delay));
        }

        /// <summary>Counts a number up/down on a TMP label.</summary>
        public static void Count(TMPro.TMP_Text label, int from, int to, float time, string format = "{0:N0}", float delay = 0f)
        {
            if (!label) return;
            Play(label, "count", Ease.Tween(time, k => label.text = string.Format(format, Mathf.RoundToInt(Mathf.Lerp(from, to, k))), Ease.OutCubic, label, true, delay));
        }
    }
}
