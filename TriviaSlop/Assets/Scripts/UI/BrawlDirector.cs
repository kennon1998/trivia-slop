using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// Plays the post-question brawl right on the game screen, using the characters already standing
    /// in the bottom player strip (no separate arena). Players who got it right dash at the ones who
    /// didn't, bonk them with a POW!, and send them spinning off the screen with a star twinkle.
    /// Nobody right: everyone slips on banana peels. Everybody right: a victory hop wave.
    /// The host decides who hits whom, so every screen plays the same fight.
    ///
    /// Fighters are borrowed from their seats into this full-screen layer for the fight (so they can
    /// fly anywhere) and handed back by Restore() before the next question.
    /// </summary>
    public class BrawlDirector : MonoBehaviour
    {
        public struct Fighter
        {
            public ulong id;
            public Avatar av;
            public bool correct;
        }

        static readonly string[] PowWords = { "POW!", "BONK!", "WHAM!", "BOOP!", "KAPOW!", "SMACK!" };

        RectTransform _layer, _fx;
        readonly List<(RectTransform rt, Transform parent, Vector3 pos, int sibling)> _borrowed = new();
        readonly Dictionary<ulong, (Avatar av, RectTransform rt)> _fighters = new();
        float _size = 96f;

        public static BrawlDirector Create(Transform parent)
        {
            var rt = UIKit.Rect("Brawl", parent).Stretch();
            var d = rt.gameObject.AddComponent<BrawlDirector>();
            d._layer = rt;
            d._fx = UIKit.Rect("Fx", rt).Stretch();
            return d;
        }

        /// <summary>Starts the fight with the given strip characters.</summary>
        public void Play(List<Fighter> fighters, List<BrawlHit> hits)
        {
            Restore();
            foreach (var f in fighters)
            {
                if (!f.av) continue;
                var rt = (RectTransform)f.av.transform;
                _borrowed.Add((rt, rt.parent, rt.localPosition, rt.GetSiblingIndex()));
                rt.SetParent(_layer, true);
                rt.SetAsLastSibling();
                _fighters[f.id] = (f.av, rt);
                _size = f.av.Size;
            }
            _fx.SetAsLastSibling();
            StartCoroutine(Fight(fighters, hits));
        }

        /// <summary>Puts every borrowed character back in its seat, upright, and clears the effects.</summary>
        public void Restore()
        {
            StopAllCoroutines();
            foreach (var (rt, parent, pos, sibling) in _borrowed)
            {
                if (!rt || !parent) continue;
                rt.SetParent(parent, false);
                rt.SetSiblingIndex(sibling);
                rt.localPosition = pos;
                rt.localRotation = Quaternion.identity;
                rt.localScale = Vector3.one;
                rt.gameObject.SetActive(true);
            }
            _borrowed.Clear();
            _fighters.Clear();
            foreach (Transform c in _fx) Destroy(c.gameObject);
        }

        // ---------------------------------------------------------------- the fight

        IEnumerator Fight(List<Fighter> fighters, List<BrawlHit> hits)
        {
            bool anyRight = fighters.Any(f => f.correct), anyWrong = fighters.Any(f => !f.correct);
            Sfx.Play(Sfx.Id.Reveal, 0.7f, 1.35f);
            yield return Wait(0.15f);

            if (!anyRight) yield return Wipeout();
            else if (!anyWrong) yield return Dance();
            else
            {
                var groups = hits.Where(h => _fighters.ContainsKey(h.a) && _fighters.ContainsKey(h.v)).GroupBy(h => h.a).ToList();
                float longest = 0f;
                foreach (var g in groups)
                {
                    var victims = g.Select(h => h.v).ToList();
                    longest = Mathf.Max(longest, 0.12f + victims.Count * 0.36f + 0.2f);
                    StartCoroutine(Attack(g.Key, victims));
                }
                yield return Wait(longest);
                foreach (var f in fighters.Where(f => f.correct))
                    if (f.av) f.av.Bounce();
            }
        }

        IEnumerator Attack(ulong attackerId, List<ulong> victims)
        {
            var (av, rt) = _fighters[attackerId];
            var home = rt.localPosition;
            av.SetMood(Avatar.Mood.Happy);
            // wind up once: lean back and squash
            float firstDir = _fighters.TryGetValue(victims[0], out var v0) && v0.rt.localPosition.x < home.x ? -1f : 1f;
            yield return Ease.Tween(0.1f, k =>
            {
                rt.localScale = new Vector3(1f + 0.15f * k, 1f - 0.15f * k, 1);
                rt.localRotation = Quaternion.Euler(0, 0, firstDir * 12f * k);
            }, Ease.OutCubic, rt);

            foreach (var vid in victims)
            {
                if (!_fighters.TryGetValue(vid, out var vf) || !vf.rt || !vf.rt.gameObject.activeSelf) continue;
                var target = vf.rt.localPosition;
                float dir = target.x >= rt.localPosition.x ? 1f : -1f;
                var strike = target - new Vector3(dir * _size * 0.6f, 0, 0);
                vf.av.SetMood(Avatar.Mood.Shocked);

                // dash in with a little hop
                Sfx.Play(Sfx.Id.Whoosh, 0.45f, 1.6f);
                var from = rt.localPosition;
                yield return Ease.Tween(0.14f, k =>
                {
                    rt.localPosition = Vector3.LerpUnclamped(from, strike, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * _size * 0.35f);
                    rt.localScale = new Vector3(1.12f, 0.9f, 1);
                    rt.localRotation = Quaternion.Euler(0, 0, -dir * 18f);
                }, Ease.InCubic, rt);

                // BONK
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;
                Pow(target + new Vector3(0, _size * 0.25f, 0));
                Sfx.Play(Sfx.Id.Punch, 1f);
                StartCoroutine(Shake(10f, 0.2f));
                StartCoroutine(Launch(vf.av, vf.rt, dir));
                yield return Wait(0.18f);
            }
            // hop back to the seat spot
            var back = rt.localPosition;
            yield return Ease.Tween(0.2f, k => rt.localPosition = Vector3.Lerp(back, home, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * _size * 0.3f), Ease.OutCubic, rt);
            rt.localPosition = home;
            av.SetMood(Avatar.Mood.Happy);
        }

        /// <summary>Victim flies up and away off the screen, spinning, then twinkles out with a ding.</summary>
        IEnumerator Launch(Avatar av, RectTransform rt, float dir)
        {
            av.SetMood(Avatar.Mood.Shocked);
            var start = rt.localPosition;
            float vx = dir * Random.Range(900f, 1300f), vy = Random.Range(1500f, 1900f);
            float spin = -dir * Random.Range(900f, 1400f);
            for (float t = 0f; t < 1.6f && rt; t += Time.unscaledDeltaTime)
            {
                var p = start + new Vector3(vx * t, vy * t - 1300f * t * t * 0.5f, 0);
                rt.localPosition = p;
                rt.localRotation = Quaternion.Euler(0, 0, spin * t);
                float s = Mathf.Lerp(1f, 0.5f, t / 1.6f);
                rt.localScale = new Vector3(s, s, 1);
                if (Mathf.Abs(p.x) > 930f || p.y > 520f)
                {
                    Twinkle(new Vector3(Mathf.Clamp(p.x, -900f, 900f), Mathf.Clamp(p.y, -480f, 470f), 0));
                    Sfx.Play(Sfx.Id.Ding, 0.7f, Random.Range(0.95f, 1.15f));
                    rt.gameObject.SetActive(false);
                    yield break;
                }
                yield return null;
            }
        }

        IEnumerator Wipeout()
        {
            int i = 0;
            foreach (var (av, rt) in _fighters.Values)
            {
                StartCoroutine(Slip(av, rt, i % 2 == 0 ? 1f : -1f, i * 0.08f));
                i++;
            }
            yield return Wait(0.9f + i * 0.08f);
        }

        IEnumerator Slip(Avatar av, RectTransform rt, float dir, float delay)
        {
            var home = rt.localPosition;
            var floor = home + new Vector3(0, -_size * 0.42f, 0);
            var peel = UIKit.Img(_fx, UIKit.Semi, Palette.Lemon, "Peel");
            peel.rectTransform.sizeDelta = new Vector2(_size * 0.45f, _size * 0.18f);
            var at = floor + new Vector3(dir * _size * 0.35f, 0, 0);
            peel.rectTransform.localPosition = at + new Vector3(dir * 400f, 0, 0);
            yield return Wait(delay);
            var pf = peel.rectTransform.localPosition;
            yield return Ease.Tween(0.2f, k => { if (peel) peel.rectTransform.localPosition = Vector3.Lerp(pf, at, k); }, Ease.OutCubic, peel);
            av.SetMood(Avatar.Mood.Shocked);
            Sfx.Play(Sfx.Id.Slip, 0.6f, Random.Range(0.9f, 1.1f));
            // feet fly up, flop onto the back
            yield return Ease.Tween(0.3f, k =>
            {
                rt.localPosition = home + new Vector3(dir * _size * 0.25f * k, Mathf.Sin(k * Mathf.PI) * _size * 0.6f - _size * 0.12f * k, 0);
                rt.localRotation = Quaternion.Euler(0, 0, -dir * 95f * k);
            }, Ease.OutCubic, rt);
            Sfx.Play(Sfx.Id.Punch, 0.4f, 0.7f);
            StartCoroutine(Shake(5f, 0.15f));
            av.SetMood(Avatar.Mood.Sad);
            DizzyStars(rt.localPosition + new Vector3(dir * _size * 0.5f, _size * 0.15f, 0));
        }

        IEnumerator Dance()
        {
            Confetti.I.Burst(new Vector2(0, -380f), 36, 0.9f, Palette.Players);
            Sfx.Play(Sfx.Id.Correct, 0.6f, 1.2f);
            for (int round = 0; round < 2; round++)
            {
                int i = 0;
                foreach (var (av, _) in _fighters.Values) StartCoroutine(DelayedBounce(av, i++ * 0.07f));
                Sfx.Play(Sfx.Id.Boing, 0.45f, 1f + round * 0.2f);
                yield return Wait(0.5f);
            }
        }

        IEnumerator DelayedBounce(Avatar av, float delay)
        {
            yield return Wait(delay);
            if (av) av.Bounce();
        }

        IEnumerator Shake(float amount, float time)
        {
            var root = (RectTransform)_layer.parent;
            var basePos = root.anchoredPosition;
            for (float t = 0; t < time; t += Time.unscaledDeltaTime)
            {
                root.anchoredPosition = basePos + Vector2.right * (Mathf.Sin(t / time * Mathf.PI * 8f) * amount * (1f - t / time));
                yield return null;
            }
            root.anchoredPosition = basePos;
        }

        // ---------------------------------------------------------------- effects

        /// <summary>Comic-book impact: a spiky burst with a word on it, plus sparks.</summary>
        void Pow(Vector3 at)
        {
            float s = Mathf.Max(130f, _size * 1.5f);
            var root = UIKit.Rect("Pow", _fx);
            root.localPosition = at;
            root.sizeDelta = new Vector2(s, s);
            root.localRotation = Quaternion.Euler(0, 0, Random.Range(-15f, 15f));
            var ink = UIKit.Img(root, UIKit.Star, Palette.Ink, "Ink");
            ink.rectTransform.Stretch(-10, -10, -10, -10);
            var burst = UIKit.Img(root, UIKit.Star, Palette.Lemon, "Burst");
            burst.rectTransform.Stretch();
            var inner = UIKit.Img(root, UIKit.Star, Palette.Coral, "Inner");
            inner.rectTransform.Stretch(s * 0.18f, s * 0.18f, s * 0.18f, s * 0.18f);
            inner.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var word = UIKit.Text(root, PowWords[Random.Range(0, PowWords.Length)], s * 0.26f, Palette.Cream);
            word.rectTransform.Stretch(-s * 0.3f, -s * 0.3f, 0, 0);
            word.textWrappingMode = TextWrappingModes.NoWrap;
            UIKit.Outlined(word, 0.28f);
            root.localScale = Vector3.zero;
            StartCoroutine(PowLife(root));
            for (int i = 0; i < 6; i++) Spark(at, Palette.Answer[i % 4]);
        }

        IEnumerator PowLife(RectTransform root)
        {
            yield return Ease.Tween(0.12f, k => root.localScale = Vector3.one * k, Ease.OutBack, root);
            yield return Wait(0.3f);
            yield return Ease.Tween(0.14f, k => root.localScale = Vector3.one * (1f - k), Ease.InCubic, root);
            if (root) Destroy(root.gameObject);
        }

        void Spark(Vector3 at, Color c)
        {
            var img = UIKit.Img(_fx, UIKit.Circle, c, "Spark");
            var rt = img.rectTransform;
            rt.localPosition = at;
            rt.sizeDelta = new Vector2(14, 14);
            var dirV = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(120f, 220f));
            StartCoroutine(Ease.Tween(0.3f, k => { rt.localPosition = at + dirV * k; rt.localScale = Vector3.one * (1f - k); }, Ease.OutCubic, rt));
            Destroy(img.gameObject, 0.35f);
        }

        /// <summary>The far-away star twinkle when someone is knocked off the screen.</summary>
        void Twinkle(Vector3 at)
        {
            var img = UIKit.Img(_fx, UIKit.Star, Palette.Cream, "KO Star");
            var rt = img.rectTransform;
            rt.localPosition = at;
            rt.sizeDelta = new Vector2(90, 90);
            StartCoroutine(Ease.Tween(0.45f, k =>
            {
                rt.localScale = Vector3.one * Mathf.Sin(k * Mathf.PI) * 1.4f;
                rt.localRotation = Quaternion.Euler(0, 0, k * 180f);
            }, Ease.Linear, rt));
            Destroy(img.gameObject, 0.5f);
        }

        /// <summary>Little stars circling a dazed player's head.</summary>
        void DizzyStars(Vector3 at)
        {
            var root = UIKit.Rect("Dizzy", _fx);
            root.localPosition = at;
            var stars = new List<RectTransform>();
            for (int i = 0; i < 3; i++)
            {
                var s = UIKit.Img(root, UIKit.Star, Palette.Lemon, "Star");
                s.rectTransform.sizeDelta = new Vector2(26, 26);
                stars.Add(s.rectTransform);
            }
            StartCoroutine(Ease.Tween(1.4f, k =>
            {
                for (int i = 0; i < stars.Count; i++)
                {
                    float a = k * Mathf.PI * 6f + i * Mathf.PI * 2f / 3f;
                    stars[i].localPosition = new Vector3(Mathf.Cos(a) * 36f, Mathf.Sin(a) * 12f, 0);
                }
            }, Ease.Linear, root));
        }

        static IEnumerator Wait(float s)
        {
            if (s > 0) yield return new WaitForSecondsRealtime(s);
        }
    }
}
