using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// The post-question brawl (about 3 s). Everyone drops onto a floating island; players who got it
    /// right dash at the ones who didn't, bonk them with a POW!, and send them spinning off the map
    /// with a star twinkle and a ding. Nobody right: everyone slips on banana peels. Everybody right:
    /// a victory dance. The host decides who hits whom, so every screen plays the same fight.
    /// </summary>
    public class BrawlScreen : UIScreen
    {
        const float AvatarSize = 150f;
        const float GroundY = -150f;     // top of the island, in canvas space
        RectTransform _arena, _island, _cast, _fxLayer;
        TextMeshProUGUI _banner, _sub;
        readonly Dictionary<ulong, (Avatar av, RectTransform rt)> _fighters = new();
        Coroutine _run;

        static readonly string[] PowWords = { "POW!", "BONK!", "WHAM!", "BOOP!", "KAPOW!", "SMACK!" };

        protected override void Build()
        {
            _arena = UIKit.Rect("Arena", Root).Stretch();

            // floating island: grassy mint top, layered earth underneath, little rocks dangling
            _island = UIKit.Rect("Island", _arena);
            _island.Place(0.5f, 0.5f, new Vector2(0, GroundY - 70f), new Vector2(1500, 150));
            var under = UIKit.Img(_island, UIKit.Rounded, Palette.Ink, "UnderInk");
            under.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -60), new Vector2(1340, 170));
            var dirt = UIKit.Img(_island, UIKit.Rounded, Palette.Earth, "Dirt");
            dirt.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -60), new Vector2(1324, 156));
            for (int i = 0; i < 5; i++)
            {
                var rock = UIKit.Img(_island, UIKit.Circle, Palette.EarthDark, "Rock");
                rock.rectTransform.Place(0.5f, 0.5f, new Vector2(-480 + i * 240, -150 - (i % 2) * 30), new Vector2(70 - (i % 2) * 20, 70 - (i % 2) * 20));
            }
            var top = UIKit.Card(_island, Palette.Mint, "Grass", 7f, 10f);
            var topRt = (RectTransform)top.transform.parent;
            topRt.Place(0.5f, 1f, new Vector2(0, -40), new Vector2(1500, 80));

            _cast = UIKit.Rect("Cast", _arena).Stretch();
            _fxLayer = UIKit.Rect("Fx", _arena).Stretch();

            _banner = UIKit.Text(Root, "BRAWL!", 170, Palette.Coral);
            _banner.rectTransform.Place(0.5f, 1f, new Vector2(0, -150), new Vector2(1400, 200));
            _banner.textWrappingMode = TextWrappingModes.NoWrap;
            UIKit.Outlined(_banner, 0.3f);
            _sub = UIKit.Text(Root, "", 44, Palette.Cream);
            _sub.rectTransform.Place(0.5f, 1f, new Vector2(0, -265), new Vector2(1400, 60));
            UIKit.Shadowed(_sub);
        }

        public override void OnState(NetState s, bool phaseChanged)
        {
            if (!phaseChanged) return;
            StopAllCoroutines(); // every effect runs on this screen, so a new fight cancels the old one cleanly
            _run = StartCoroutine(Fight(s));
        }

        public override void OnHide()
        {
            StopAllCoroutines();
            _run = null;
        }

        // ---------------------------------------------------------------- the fight

        IEnumerator Fight(NetState s)
        {
            foreach (var f in _fighters.Values) if (f.rt) Destroy(f.rt.gameObject);
            _fighters.Clear();
            foreach (Transform c in _fxLayer) Destroy(c.gameObject);

            var players = s.players.Where(p => p.connected).ToList();
            int n = players.Count;
            float spacing = Mathf.Min(170f, 1250f / Mathf.Max(1, n));
            for (int i = 0; i < n; i++)
            {
                var p = players[i];
                var av = Avatar.Create(_cast, AvatarSize, p.color, p.face, p.name);
                var rt = av.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2((i - (n - 1) / 2f) * spacing, 900f);
                av.SetStreaks(p.streak, p.missStreak);
                av.SetMood(p.correct ? Avatar.Mood.Happy : Avatar.Mood.Idle);
                _fighters[p.id] = (av, rt);
            }

            bool anyRight = players.Any(p => p.correct), anyWrong = players.Any(p => !p.correct);
            _banner.text = !anyRight ? "WIPEOUT!" : !anyWrong ? "FLAWLESS!" : "BRAWL!";
            _banner.color = !anyRight ? Palette.Sky : !anyWrong ? Palette.Mint : Palette.Coral;
            _sub.text = !anyRight ? "nobody got it... everybody slips!" : !anyWrong ? "everyone got it right!" : "the right answers get to throw hands";

            // 0.0 s: banner slams, everyone drops onto the island
            _banner.rectTransform.localScale = Vector3.one * 2.6f;
            Fx.ScaleTo(_banner.rectTransform, 1f, 0.3f, Ease.OutBack);
            _sub.alpha = 0f;
            Fx.Play(_sub, "fade", Ease.Tween(0.25f, k => _sub.alpha = k, Ease.OutCubic, _sub, true, 0.25f));
            App.Flash(_banner.color, 0.35f, 0.12f);
            Sfx.Play(Sfx.Id.Reveal, 0.8f, 1.3f);
            int idx = 0;
            foreach (var (av, rt) in _fighters.Values)
            {
                var land = new Vector2(rt.anchoredPosition.x, GroundY);
                StartCoroutine(DropIn(av, rt, land, 0.05f + idx++ * 0.05f));
            }
            yield return Wait(0.75f);

            if (!anyRight) { yield return Wipeout(); yield break; }
            if (!anyWrong) { yield return Dance(); yield break; }

            // hits: each attacker takes its victims in order; attackers act at the same time
            var byAttacker = s.brawl.Where(h => _fighters.ContainsKey(h.a) && _fighters.ContainsKey(h.v))
                .GroupBy(h => h.a).ToList();
            float longest = 0f;
            foreach (var g in byAttacker)
            {
                var victims = g.Select(h => h.v).ToList();
                longest = Mathf.Max(longest, victims.Count * 0.55f);
                StartCoroutine(Attack(g.Key, victims));
            }
            yield return Wait(longest + 0.6f);
            // winners cheer
            foreach (var p in players.Where(p => p.correct))
                if (_fighters.TryGetValue(p.id, out var f)) f.av.Bounce();
            _run = null;
        }

        IEnumerator DropIn(Avatar av, RectTransform rt, Vector2 land, float delay)
        {
            yield return Wait(delay);
            var from = rt.anchoredPosition;
            yield return Ease.Tween(0.32f, k => rt.anchoredPosition = Vector2.LerpUnclamped(from, land, k), Ease.InCubic, rt);
            yield return Ease.Tween(0.12f, k => rt.localScale = new Vector3(1f + 0.25f * (1 - k), 1f - 0.25f * (1 - k), 1), Ease.OutCubic, rt);
            rt.localScale = Vector3.one;
            Sfx.Play(Sfx.Id.Blip, 0.35f, 0.6f);
        }

        IEnumerator Attack(ulong attackerId, List<ulong> victims)
        {
            var (av, rt) = _fighters[attackerId];
            var home = rt.anchoredPosition;
            foreach (var vid in victims)
            {
                if (!_fighters.TryGetValue(vid, out var vf) || !vf.rt) continue;
                var target = vf.rt.anchoredPosition;
                float dir = target.x >= rt.anchoredPosition.x ? 1f : -1f;
                var strike = target - new Vector2(dir * AvatarSize * 0.55f, 0);

                // wind up: lean back and squash
                av.SetMood(Avatar.Mood.Happy);
                vf.av.SetMood(Avatar.Mood.Shocked);
                yield return Ease.Tween(0.12f, k =>
                {
                    rt.localScale = new Vector3(1f + 0.15f * k, 1f - 0.15f * k, 1);
                    rt.localRotation = Quaternion.Euler(0, 0, dir * 12f * k);
                }, Ease.OutCubic, rt);
                // dash in with a little hop
                Sfx.Play(Sfx.Id.Whoosh, 0.5f, 1.5f);
                var from = rt.anchoredPosition;
                yield return Ease.Tween(0.18f, k =>
                {
                    rt.anchoredPosition = Vector2.LerpUnclamped(from, strike, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 40f);
                    rt.localScale = new Vector3(1.12f, 0.9f, 1);
                    rt.localRotation = Quaternion.Euler(0, 0, -dir * 18f);
                }, Ease.InCubic, rt);
                // BONK
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;
                Pow(target + new Vector2(0, AvatarSize * 0.6f));
                Sfx.Play(Sfx.Id.Punch, 1f);
                Fx.Shake(_arena, 16f, 0.25f);
                StartCoroutine(Launch(vf.av, vf.rt, dir));
                yield return Wait(0.2f);
                // hop back toward home
                var back = rt.anchoredPosition;
                yield return Ease.Tween(0.2f, k => rt.anchoredPosition = Vector2.Lerp(back, home, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 30f), Ease.OutCubic, rt);
            }
            av.SetMood(Avatar.Mood.Happy);
        }

        /// <summary>Victim flies off the map in a spinning arc, then twinkles out with a ding.</summary>
        IEnumerator Launch(Avatar av, RectTransform rt, float dir)
        {
            av.SetMood(Avatar.Mood.Shocked);
            var start = rt.anchoredPosition;
            float vx = dir * Random.Range(1300f, 1700f), vy = Random.Range(900f, 1200f);
            float spin = -dir * Random.Range(900f, 1300f);
            float t = 0f;
            bool twinkled = false;
            while (t < 1.4f && rt)
            {
                t += Time.unscaledDeltaTime;
                var p = start + new Vector2(vx * t, vy * t - 1100f * t * t * 0.5f);
                rt.anchoredPosition = p;
                rt.localRotation = Quaternion.Euler(0, 0, spin * t);
                float s = Mathf.Lerp(1f, 0.45f, t / 1.4f);
                rt.localScale = new Vector3(s, s, 1);
                if (!twinkled && (Mathf.Abs(p.x) > 900f || p.y > 520f))
                {
                    twinkled = true;
                    var edge = new Vector2(Mathf.Clamp(p.x, -900f, 900f), Mathf.Clamp(p.y, -480f, 480f));
                    Twinkle(edge);
                    Sfx.Play(Sfx.Id.Ding, 0.7f, Random.Range(0.95f, 1.15f));
                    rt.gameObject.SetActive(false);
                    break;
                }
                yield return null;
            }
        }

        IEnumerator Wipeout()
        {
            int i = 0;
            foreach (var (av, rt) in _fighters.Values)
            {
                StartCoroutine(Slip(av, rt, i % 2 == 0 ? 1f : -1f, i * 0.12f));
                i++;
            }
            yield return Wait(1.2f + i * 0.12f);
            _run = null;
        }

        IEnumerator Slip(Avatar av, RectTransform rt, float dir, float delay)
        {
            // a banana peel slides in under each player
            var peel = UIKit.Img(_fxLayer, UIKit.Semi, Palette.Lemon, "Peel");
            peel.rectTransform.anchorMin = peel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            peel.rectTransform.sizeDelta = new Vector2(60, 26);
            var at = rt.anchoredPosition + new Vector2(dir * 70f, 14f);
            peel.rectTransform.anchoredPosition = at + new Vector2(dir * 500f, 0);
            yield return Wait(delay);
            var pf = peel.rectTransform.anchoredPosition;
            yield return Ease.Tween(0.25f, k => { if (peel) peel.rectTransform.anchoredPosition = Vector2.Lerp(pf, at, k); }, Ease.OutCubic, peel);
            av.SetMood(Avatar.Mood.Shocked);
            Sfx.Play(Sfx.Id.Slip, 0.6f, Random.Range(0.9f, 1.1f));
            var home = rt.anchoredPosition;
            // feet fly up, flop onto the back
            yield return Ease.Tween(0.35f, k =>
            {
                rt.anchoredPosition = home + new Vector2(dir * 40f * k, Mathf.Sin(k * Mathf.PI) * 90f + AvatarSize * 0.4f * k); // ends lying on top of the grass
                rt.localRotation = Quaternion.Euler(0, 0, -dir * 95f * k);
            }, Ease.OutCubic, rt);
            Sfx.Play(Sfx.Id.Punch, 0.5f, 0.7f);
            Fx.Shake(_arena, 6f, 0.2f);
            av.SetMood(Avatar.Mood.Sad);
            DizzyStars(rt.anchoredPosition + new Vector2(dir * AvatarSize * 0.55f, AvatarSize * 0.35f));
        }

        IEnumerator Dance()
        {
            // everyone hops in a wave, twice, with confetti
            Confetti.I.Burst(new Vector2(0, GroundY + 100f), 40, 0.9f, Palette.Players);
            Sfx.Play(Sfx.Id.Correct, 0.7f, 1.2f);
            for (int round = 0; round < 2; round++)
            {
                int i = 0;
                foreach (var (av, _) in _fighters.Values)
                {
                    StartCoroutine(DelayedBounce(av, i++ * 0.08f));
                }
                Sfx.Play(Sfx.Id.Boing, 0.5f, 1f + round * 0.2f);
                yield return Wait(0.6f);
            }
            _run = null;
        }

        IEnumerator DelayedBounce(Avatar av, float delay)
        {
            yield return Wait(delay);
            if (av) av.Bounce();
        }

        // ---------------------------------------------------------------- effects

        /// <summary>Comic-book impact: a spiky burst with a word on it.</summary>
        void Pow(Vector2 at)
        {
            var root = UIKit.Rect("Pow", _fxLayer);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = at;
            root.sizeDelta = new Vector2(220, 220);
            root.localRotation = Quaternion.Euler(0, 0, Random.Range(-15f, 15f));
            var ink = UIKit.Img(root, UIKit.Star, Palette.Ink, "Ink");
            ink.rectTransform.Stretch(-14, -14, -14, -14);
            var burst = UIKit.Img(root, UIKit.Star, Palette.Lemon, "Burst");
            burst.rectTransform.Stretch();
            var inner = UIKit.Img(root, UIKit.Star, Palette.Coral, "Inner");
            inner.rectTransform.Stretch(40, 40, 40, 40);
            inner.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var word = UIKit.Text(root, PowWords[Random.Range(0, PowWords.Length)], 52, Palette.Cream);
            word.rectTransform.Stretch(-60, -60, 0, 0);
            word.textWrappingMode = TextWrappingModes.NoWrap;
            UIKit.Outlined(word, 0.28f);
            root.localScale = Vector3.zero;
            StartCoroutine(PowLife(root));
            for (int i = 0; i < 6; i++) SparkBit(at, Palette.Answer[i % 4]);
        }

        IEnumerator PowLife(RectTransform root)
        {
            yield return Ease.Tween(0.14f, k => root.localScale = Vector3.one * k, Ease.OutBack, root);
            yield return Wait(0.35f);
            yield return Ease.Tween(0.15f, k => root.localScale = Vector3.one * (1f - k), Ease.InCubic, root);
            if (root) Destroy(root.gameObject);
        }

        void SparkBit(Vector2 at, Color c)
        {
            var img = UIKit.Img(_fxLayer, UIKit.Circle, c, "Spark");
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at;
            rt.sizeDelta = new Vector2(18, 18);
            var dirV = Random.insideUnitCircle.normalized * Random.Range(160f, 280f);
            Fx.Play(rt, "spark", Ease.Tween(0.35f, k =>
            {
                rt.anchoredPosition = at + dirV * k;
                rt.localScale = Vector3.one * (1f - k);
            }, Ease.OutCubic, rt));
            Destroy(img.gameObject, 0.4f);
        }

        /// <summary>The far-away star twinkle when someone is knocked off the map.</summary>
        void Twinkle(Vector2 at)
        {
            var img = UIKit.Img(_fxLayer, UIKit.Star, Palette.Cream, "KO Star");
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at;
            rt.sizeDelta = new Vector2(90, 90);
            Fx.Play(rt, "twinkle", Ease.Tween(0.5f, k =>
            {
                rt.localScale = Vector3.one * Mathf.Sin(k * Mathf.PI) * 1.4f;
                rt.localRotation = Quaternion.Euler(0, 0, k * 180f);
            }, Ease.Linear, rt));
            Destroy(img.gameObject, 0.55f);
        }

        /// <summary>Little stars circling a dazed player's head.</summary>
        void DizzyStars(Vector2 at)
        {
            var root = UIKit.Rect("Dizzy", _fxLayer);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = at;
            var stars = new List<RectTransform>();
            for (int i = 0; i < 3; i++)
            {
                var s = UIKit.Img(root, UIKit.Star, Palette.Lemon, "Star");
                s.rectTransform.sizeDelta = new Vector2(34, 34);
                stars.Add(s.rectTransform);
            }
            Fx.Play(root, "dizzy", Ease.Tween(1.6f, k =>
            {
                for (int i = 0; i < stars.Count; i++)
                {
                    float a = k * Mathf.PI * 6f + i * Mathf.PI * 2f / 3f;
                    stars[i].anchoredPosition = new Vector2(Mathf.Cos(a) * 50f, Mathf.Sin(a) * 16f);
                }
            }, Ease.Linear, root));
        }

        static IEnumerator Wait(float s)
        {
            if (s > 0) yield return new WaitForSecondsRealtime(s);
        }
    }
}
