using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>
    /// Main menu, matching Design/reference/main-menu-mockup.png: turquoise sky, the cream "TriviaSlop"
    /// logo with ink outline and colored burst dashes, and two character pairs in the bottom corners
    /// (a big waving character with excitement lines plus a little buddy). Everything moves: letters
    /// wave, bursts pulse, characters breathe, blink, wave and hop. Click a character to poke it.
    /// </summary>
    public class TitleScreen : UIScreen
    {
        readonly List<RectTransform> _letters = new();
        readonly List<(RectTransform rt, float phase)> _bursts = new();
        readonly List<Avatar> _crowd = new();
        RectTransform _menu, _logo;
        TextMeshProUGUI _credits, _tag;

        // character colors from the mockup: yellow, pink, coral, lavender
        const int Yellow = 2, Pink = 7, Coral = 0, Lavender = 6;

        protected override void Build()
        {
            // ---------------- logo ----------------
            _logo = UIKit.Rect("Logo", Root);
            _logo.Place(0.5f, 1f, new Vector2(0, -150), new Vector2(1100, 220));
            const string word = "TriviaSlop";
            // per-letter advance tuned for Fredoka Bold (narrow i / l, wide o / p)
            float[] adv = { 0.6f, 0.44f, 0.3f, 0.56f, 0.3f, 0.58f, 0.6f, 0.3f, 0.62f, 0.62f };
            float size = 170f, total = 0;
            foreach (var a in adv) total += a * size;
            float x = -total / 2f;
            for (int i = 0; i < word.Length; i++)
            {
                float w = adv[i] * size;
                var t = UIKit.Text(_logo, word[i].ToString(), size, Palette.Cream);
                t.font = UIKit.Logo;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.rectTransform.Place(0.5f, 0.5f, new Vector2(x + w / 2f, 0), new Vector2(w * 1.6f, size * 1.25f));
                LogoMaterial(t);
                _letters.Add(t.rectTransform);
                x += w;
            }
            // burst dashes either side of the logo (coral, lemon, lavender)
            Color[] burst = { Palette.Coral, Palette.Lemon, Palette.PlayerColor(Lavender) };
            float[] angles = { 40f, 0f, -40f };
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 3; i++)
            {
                var root = UIKit.Rect("Burst", _logo);
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
                root.anchoredPosition = new Vector2(side * (total / 2f + 30f), 6f);
                root.localRotation = Quaternion.Euler(0, 0, side < 0 ? 180f - angles[i] : angles[i]);
                Dash(root, burst[i], new Vector2(74, 26), 44f);
                _bursts.Add((root, i * 0.4f + (side > 0 ? 0.2f : 0f)));
            }

            _tag = UIKit.Text(Root, "party trivia for up to 8 friends", 38, Palette.Ink.A(0.75f), false);
            _tag.rectTransform.Place(0.5f, 1f, new Vector2(0, -282), new Vector2(1000, 54));
            _tag.fontStyle = FontStyles.Bold;

            // ---------------- menu ----------------
            _menu = UIKit.Rect("Menu", Root);
            _menu.Place(0.5f, 0.5f, new Vector2(0, -110), new Vector2(560, 400));
            var host = UIKit.Button(_menu, "HOST GAME", Palette.Coral, () => { App.Profile.Mode = ProfileScreen.ModeKind.Host; App.Show(App.Profile); }, 58);
            host.GetComponent<RectTransform>().Place(0.5f, 1f, new Vector2(0, -60), new Vector2(540, 120));
            var join = UIKit.Button(_menu, "JOIN GAME", Palette.Lemon, () => { App.Profile.Mode = ProfileScreen.ModeKind.Join; App.Show(App.Profile); }, 58, Palette.Ink);
            join.GetComponent<RectTransform>().Place(0.5f, 1f, new Vector2(0, -200), new Vector2(540, 120));
            var settings = UIKit.Button(_menu, "SETTINGS", Palette.Cream, () => App.Settings.Open(), 34, Palette.Ink);
            settings.GetComponent<RectTransform>().Place(0.5f, 1f, new Vector2(-138, -322), new Vector2(264, 86));
            var quit = UIKit.Button(_menu, "QUIT", Palette.Cream, Quit, 34, Palette.Ink);
            quit.GetComponent<RectTransform>().Place(0.5f, 1f, new Vector2(138, -322), new Vector2(264, 86));
            foreach (var b in new[] { join, settings, quit })
                b.Label.fontMaterial = b.Label.font.material; // flat dark labels on light buttons

            // ---------------- characters ----------------
            // left: big yellow waving its right hand, little pink buddy in front
            Character(new Vector2(0f, 0f), new Vector2(175, 42), 380, Yellow, 0, Avatar.Mood.Idle, 1, Palette.Lemon);
            Character(new Vector2(0f, 0f), new Vector2(370, 40), 175, Pink, 0, Avatar.Mood.Idle, 1, default);
            // right: big coral with happy squinty eyes waving its left hand, little lavender buddy
            Character(new Vector2(1f, 0f), new Vector2(-175, 42), 380, Coral, 0, Avatar.Mood.Happy, -1, Palette.Coral);
            Character(new Vector2(1f, 0f), new Vector2(-370, 40), 175, Lavender, 0, Avatar.Mood.Idle, -1, default);

            _credits = UIKit.Text(Root, "", 20, Palette.Ink.A(0.55f), false);
            _credits.rectTransform.Place(0.5f, 0f, new Vector2(0, 18), new Vector2(1100, 30));
        }

        /// <summary>A rounded, ink-outlined dash that starts a little way out from its root.</summary>
        static void Dash(RectTransform root, Color c, Vector2 size, float gap)
        {
            var fill = UIKit.Card(root, c, "Dash", 4f, 0f);
            var rt = (RectTransform)fill.transform.parent;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = new Vector2(gap, 0);
            var shine = fill.transform.Find("Shine");
            if (shine) shine.gameObject.SetActive(false); // too small for a sheen strip
        }

        /// <summary>Cream letters with a thick navy outline and a deep-teal drop shadow.</summary>
        static void LogoMaterial(TMP_Text t)
        {
            var mat = new Material(t.font.material);
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetColor("_OutlineColor", Palette.Ink);
            mat.SetFloat("_OutlineWidth", 0.32f);
            mat.SetFloat("_FaceDilate", 0.22f);
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", Palette.TurquoiseDeep);
            mat.SetFloat("_UnderlayOffsetX", 0.35f);
            mat.SetFloat("_UnderlayOffsetY", -1f);
            mat.SetFloat("_UnderlayDilate", 0.6f);
            t.fontMaterial = mat;
        }

        void Character(Vector2 anchor, Vector2 pos, float size, int color, int face, Avatar.Mood mood, int wave, Color lines)
        {
            var a = Avatar.Create(Root, size, color, face);
            var rt = a.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            a.SetMood(mood);
            if (size > 300) a.Wave(wave); // the big ones wave toward the middle
            var hit = a.gameObject.AddComponent<UnityEngine.UI.Image>();
            hit.color = Palette.Clear;
            a.gameObject.AddComponent<Poke>().avatar = a;
            if (lines.a > 0) ExcitementLines(a.transform, size, lines, wave);
            _crowd.Add(a);
        }

        /// <summary>Three little dashes over the head ("!!!") that pop in and out.</summary>
        void ExcitementLines(Transform parent, float size, Color c, int side)
        {
            float[] angles = { 38f, 0f, -38f };
            for (int i = 0; i < 3; i++)
            {
                var root = UIKit.Rect("Excite", parent);
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
                root.anchoredPosition = new Vector2(-side * size * 0.08f, size * 0.9f);
                root.localRotation = Quaternion.Euler(0, 0, 90f + angles[i]);
                Dash(root, c, new Vector2(size * 0.12f, size * 0.042f), size * 0.12f);
                _bursts.Add((root, i * 0.25f + 1.1f));
            }
        }

        public override void OnShow()
        {
            Sfx.MusicTempo(1f);
            Sfx.DuckMusic(1f);
            App.Backdrop.SetTheme(Backdrop.Theme.Sky);
            _credits.text = "Questions: " + QuestionBank.Attribution() + "    ·    " + QuestionBank.All.Count.ToString("N0") + " questions loaded";
            // letters drop in, staggered
            for (int i = 0; i < _letters.Count; i++)
            {
                var l = _letters[i];
                l.localScale = Vector3.zero;
                Fx.ScaleTo(l, 1f, 0.5f, Ease.OutBack, 0.05f + i * 0.05f);
            }
            _menu.localScale = Vector3.one * 0.8f;
            Fx.ScaleTo(_menu, 1f, 0.45f, Ease.OutBack, 0.5f);
            for (int i = 0; i < _crowd.Count; i++) Fx.Run(DelayedHop(_crowd[i], 0.55f + i * 0.12f));
        }

        public override void OnHide()
        {
            App.Backdrop.SetTheme(Backdrop.Theme.Stage);
        }

        System.Collections.IEnumerator DelayedHop(Avatar a, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (a) a.Bounce();
        }

        void Update()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < _letters.Count; i++)
            {
                var l = _letters[i];
                if (Fx.IsBusy(l)) continue;
                float wave = Mathf.Sin(t * 2.4f - i * 0.55f);
                l.anchoredPosition = new Vector2(l.anchoredPosition.x, wave * 8f);
                l.localRotation = Quaternion.Euler(0, 0, wave * 3f);
                l.localScale = new Vector3(1f + wave * 0.025f, 1f - wave * 0.025f, 1f);
            }
            // burst dashes pulse outward like they're popping off the logo / head
            foreach (var (rt, phase) in _bursts)
            {
                float k = Mathf.Repeat(t * 0.8f + phase, 1f);
                float s = k < 0.3f ? Ease.OutBack(k / 0.3f) : 1f - 0.12f * Mathf.Sin((k - 0.3f) / 0.7f * Mathf.PI);
                rt.localScale = new Vector3(s, s, 1f);
            }
            // now and then a character hops
            if (Random.value < Time.unscaledDeltaTime * 0.45f && _crowd.Count > 0)
                _crowd[Random.Range(0, _crowd.Count)].Bounce();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
