using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>Title: bouncing logo, Host / Join / Settings / Quit, a row of dancing avatars you can poke.</summary>
    public class TitleScreen : UIScreen
    {
        readonly List<RectTransform> _letters = new();
        readonly List<Avatar> _crowd = new();
        RectTransform _menu;
        TextMeshProUGUI _credits;

        protected override void Build()
        {
            // logo: each letter its own label so they can wave
            var logo = UIKit.Rect("Logo", Root);
            logo.Place(0.5f, 0.5f, new Vector2(0, 250), new Vector2(1400, 420));
            Word(logo, "TRIVIA", new Vector2(0, 90), 200, 0);
            Word(logo, "SLOP!", new Vector2(0, -100), 230, 3);

            var tag = UIKit.Text(Root, "party trivia for up to 8 friends", 40, Palette.Cream.A(0.85f), false);
            tag.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 8), new Vector2(1000, 60));
            UIKit.Shadowed(tag);

            _menu = UIKit.Rect("Menu", Root);
            _menu.Place(0.5f, 0.5f, new Vector2(0, -235), new Vector2(560, 360));
            var host = UIKit.Button(_menu, "HOST GAME", Palette.Tangerine, () => { App.Profile.Mode = ProfileScreen.ModeKind.Host; App.Show(App.Profile); }, 56);
            host.GetComponent<RectTransform>().Place(0.5f, 1f, new Vector2(0, -60), new Vector2(540, 120));
            var join = UIKit.Button(_menu, "JOIN GAME", Palette.Sky, () => { App.Profile.Mode = ProfileScreen.ModeKind.Join; App.Show(App.Profile); }, 56, Palette.Ink);
            join.GetComponent<RectTransform>().Place(0.5f, 1f, new Vector2(0, -200), new Vector2(540, 120));
            var settings = UIKit.Button(_menu, "SETTINGS", Palette.InkSoft, () => App.Settings.Open(), 34);
            settings.GetComponent<RectTransform>().Place(0.5f, 1f, new Vector2(-138, -320), new Vector2(264, 84));
            var quit = UIKit.Button(_menu, "QUIT", Palette.InkSoft, Quit, 34);
            quit.GetComponent<RectTransform>().Place(0.5f, 1f, new Vector2(138, -320), new Vector2(264, 84));

            // the crowd
            var crowd = UIKit.Rect("Crowd", Root);
            crowd.Place(0.5f, 0f, new Vector2(0, 50), new Vector2(1800, 160));
            for (int i = 0; i < 8; i++)
            {
                float x = (i - 3.5f) * 215f + (i < 4 ? -230f : 230f);
                var a = Avatar.Create(crowd, 120, i, i);
                a.GetComponent<RectTransform>().Place(0.5f, 0f, new Vector2(x, 60), new Vector2(120, 120));
                var hit = a.gameObject.AddComponent<UnityEngine.UI.Image>();
                hit.color = Palette.Clear;
                var poke = a.gameObject.AddComponent<Poke>();
                poke.avatar = a;
                _crowd.Add(a);
            }

            _credits = UIKit.Text(Root, "", 20, Palette.Cream.A(0.45f), false);
            _credits.rectTransform.Place(0.5f, 0f, new Vector2(0, 18), new Vector2(1800, 30));
        }

        void Word(RectTransform parent, string word, Vector2 center, float size, int colorOffset)
        {
            Color[] cols = { Palette.Bubblegum, Palette.Tangerine, Palette.Lemon, Palette.Mint, Palette.Sky };
            float advance = size * 0.66f;
            float start = -(word.Length - 1) * advance / 2f;
            for (int i = 0; i < word.Length; i++)
            {
                var t = UIKit.Text(parent, word[i].ToString(), size, cols[(i + colorOffset) % cols.Length]);
                t.rectTransform.Place(0.5f, 0.5f, center + new Vector2(start + i * advance, 0), new Vector2(advance * 1.3f, size * 1.2f));
                t.textWrappingMode = TextWrappingModes.NoWrap;
                UIKit.Outlined(t, 0.28f);
                _letters.Add(t.rectTransform);
            }
        }

        public override void OnShow()
        {
            Sfx.MusicTempo(1f);
            Sfx.DuckMusic(1f);
            App.Backdrop.Tint(Palette.White, 0);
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
            for (int i = 0; i < _crowd.Count; i++)
            {
                var a = _crowd[i];
                Fx.Run(DelayedHop(a, 0.6f + i * 0.07f));
            }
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
                l.localRotation = Quaternion.Euler(0, 0, wave * 4f);
                l.localScale = new Vector3(1f + wave * 0.03f, 1f - wave * 0.03f, 1f);
            }
            // a random crowd member hops now and then
            if (Random.value < Time.unscaledDeltaTime * 0.9f && _crowd.Count > 0)
            {
                var a = _crowd[Random.Range(0, _crowd.Count)];
                a.Bounce();
            }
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
