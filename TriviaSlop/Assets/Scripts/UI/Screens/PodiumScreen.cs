using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// The winner moment: flash → sting → WINNER banner → podium blocks rise → avatars drop onto
    /// them → confetti rain. Host can start another game with the same room.
    /// </summary>
    public class PodiumScreen : UIScreen
    {
        RectTransform _stage, _rest, _banner, _buttons;
        TextMeshProUGUI _bannerText, _waiting;
        JuicyButton _again, _menu;
        readonly List<GameObject> _spawned = new();
        Coroutine _run;

        protected override void Build()
        {
            _banner = UIKit.Rect("Banner", Root);
            _banner.Place(0.5f, 1f, new Vector2(0, -105), new Vector2(1600, 180));
            _bannerText = UIKit.Text(_banner, "WINNER!", 170, Palette.Lemon);
            _bannerText.rectTransform.Stretch();
            _bannerText.textWrappingMode = TextWrappingModes.NoWrap;
            UIKit.Outlined(_bannerText, 0.3f);

            _stage = UIKit.Rect("Stage", Root);
            // anchored to the bottom like the chips below it, so wide screens can't slide them into the blocks
            _stage.Place(0.5f, 0f, new Vector2(0, 580), new Vector2(1200, 600)); // blocks stand 280 up from the bottom

            _rest = UIKit.Rect("Rest", Root);
            _rest.Place(0.5f, 0f, new Vector2(0, 222), new Vector2(1700, 80));

            _buttons = UIKit.Rect("Buttons", Root);
            _buttons.Place(0.5f, 0f, new Vector2(0, 90), new Vector2(1200, 120));
            _again = UIKit.Button(_buttons, "PLAY AGAIN", Palette.Tangerine, () => Net.I.Send(new Cmd { t = "again" }), 50);
            _again.GetComponent<RectTransform>().Place(0.5f, 0.5f, new Vector2(-230, 0), new Vector2(420, 110));
            _menu = UIKit.Button(_buttons, "LEAVE", Palette.InkSoft, () => App.LeaveRoom(), 44);
            _menu.GetComponent<RectTransform>().Place(0.5f, 0.5f, new Vector2(230, 0), new Vector2(320, 110));
            _waiting = UIKit.Text(_buttons, "waiting for the host…", 36, Palette.Cream.A(0.7f));
            _waiting.rectTransform.Place(0.5f, 0.5f, new Vector2(-230, 0), new Vector2(520, 60));
        }

        public override void OnHide()
        {
            Sfx.DuckMusic(1f);
        }

        public override void OnState(NetState s, bool phaseChanged)
        {
            bool host = Net.I.IsHost;
            _again.gameObject.SetActive(host);
            _waiting.gameObject.SetActive(!host);
            if (!phaseChanged) return;
            if (_run != null) StopCoroutine(_run);
            _run = StartCoroutine(Celebrate(s));
        }

        IEnumerator Celebrate(NetState s)
        {
            foreach (var g in _spawned) if (g) Destroy(g);
            _spawned.Clear();
            var ranked = s.players.OrderByDescending(p => p.score).ToList();
            var winner = ranked.FirstOrDefault();
            bool tie = ranked.Count > 1 && ranked[1].score == ranked[0].score;
            bool iWon = winner != null && winner.id == Net.I.LocalId;
            _bannerText.text = winner == null ? "GAME OVER" : tie ? "IT'S A TIE!" : iWon ? "YOU WIN!" : $"{winner.name.ToUpperInvariant()} WINS!";
            _bannerText.fontSize = _bannerText.text.Length > 12 ? 120 : 170;

            var meP = s.Find(Net.I.LocalId);
            // solo games don't count as wins, or the unlocks would be free
            var unlocked = meP == null ? new List<string>()
                : Career.Record(ranked.Count > 1 && meP.score == winner.score && meP.score > 0, meP.bestStreak);
            _banner.localScale = Vector3.zero;
            _buttons.localScale = Vector3.zero;

            yield return new WaitForSecondsRealtime(0.2f);
            // flash + sting + banner
            App.Flash(Palette.Tangerine, 0.6f, 0.1f);
            Sfx.DuckMusic(0.35f);
            Sfx.Play(Sfx.Id.Sting);
            yield return new WaitForSecondsRealtime(0.05f);
            Fx.ScaleTo(_banner, 1f, 0.35f, Ease.OutBack);
            Confetti.I.Burst(new Vector2(0, 300), 50, 1.1f, Palette.Players, 80f);

            // podium blocks: 2nd, 1st, 3rd
            int[] order = { 1, 0, 2 };
            float[] heights = { 220, 290, 180 };
            float[] xs = { -360, 0, 360 };
            Color[] blockColors = { Palette.Sky, Palette.Lemon, Palette.Bubblegum };
            for (int k = 0; k < 3; k++)
            {
                int place = order[k];
                if (place >= ranked.Count) continue;
                var p = ranked[place];
                var block = UIKit.Rect("Place " + (place + 1), _stage);
                _spawned.Add(block.gameObject);
                block.anchorMin = block.anchorMax = new Vector2(0.5f, 0f);
                block.pivot = new Vector2(0.5f, 0f);
                block.anchoredPosition = new Vector2(xs[k], 0);
                block.sizeDelta = new Vector2(320, heights[k]);
                var fill = UIKit.Card(block, blockColors[place], "Card", 7f, 12f);
                fill.transform.parent.GetComponent<RectTransform>().Stretch();
                // block face: big rank number, then name and score
                var num = UIKit.Text(fill.transform, (place + 1).ToString(), 96, Palette.Cream);
                num.rectTransform.Place(0.5f, 1f, new Vector2(0, -58), new Vector2(300, 110));
                UIKit.Outlined(num, 0.3f);
                var name = UIKit.Text(fill.transform, p.name, 36, Palette.Ink, false);
                name.rectTransform.Place(0.5f, 0f, new Vector2(0, 62), new Vector2(290, 44));
                name.fontStyle = FontStyles.Bold;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.enableAutoSizing = true;
                name.fontSizeMin = 18;
                name.fontSizeMax = 36;
                var sc = UIKit.Text(fill.transform, p.score.ToString("N0") + " pts", 28, Palette.Ink.A(0.75f), false);
                sc.rectTransform.Place(0.5f, 0f, new Vector2(0, 26), new Vector2(290, 36));

                // rise from below
                block.localScale = new Vector3(1, 0, 1);
                Fx.Play(block, "rise", Ease.Tween(0.5f, t => block.localScale = new Vector3(1, t, 1), Ease.OutBack, block, true, 0.25f + k * 0.15f));

                // avatar drops onto the block
                float avSize = place == 0 ? 160 : 130;
                var av = Avatar.Create(_stage, avSize, p.color, p.face);
                _spawned.Add(av.gameObject);
                var art = av.GetComponent<RectTransform>();
                art.anchorMin = art.anchorMax = new Vector2(0.5f, 0f);
                art.pivot = new Vector2(0.5f, 0f);
                float landY = heights[k] + 6f;
                art.anchoredPosition = new Vector2(xs[k], 900);
                av.SetMood(place == 0 ? Avatar.Mood.Happy : Avatar.Mood.Idle);
                Fx.Run(Drop(av, art, new Vector2(xs[k], landY), 0.8f + k * 0.2f));

                if (place == 0)
                {
                    av.SetCrown(true, 1.6f); // crowned once the winner lands
                }
            }

            // streak awards on either side of the podium
            var hot = s.players.OrderByDescending(p => p.bestStreak).ThenByDescending(p => p.score).FirstOrDefault();
            if (hot != null && hot.bestStreak >= 2)
                Award(new Vector2(-760, 40), "HOTTEST STREAK", Palette.Tangerine, hot, $"x{hot.bestStreak} in a row", true, 1.9f);
            var cold = s.players.OrderByDescending(p => p.worstMiss).ThenBy(p => p.score).FirstOrDefault();
            if (cold != null && cold.worstMiss >= 2)
                Award(new Vector2(760, 40), "COLDEST STREAK", Palette.Sky, cold, $"x{cold.worstMiss} misses", false, 2.1f);

            // everyone else
            for (int i = 3; i < ranked.Count; i++)
            {
                var p = ranked[i];
                var chip = UIKit.Rect("Rank " + (i + 1), _rest);
                _spawned.Add(chip.gameObject);
                float x = (i - 3 - (ranked.Count - 4) / 2f) * 330f;
                chip.Place(0.5f, 0.5f, new Vector2(x, 0), new Vector2(300, 72));
                var f = UIKit.Card(chip, Palette.InkSoft, "Card", 4f, 6f);
                f.transform.parent.GetComponent<RectTransform>().Stretch();
                var t = UIKit.Text(f.transform, $"{i + 1}. {p.name}  <size=70%>{p.score:N0}</size>", 34, Palette.Cream, false);
                t.rectTransform.Stretch(16, 16, 4, 8);
                t.enableAutoSizing = true;
                t.fontSizeMin = 18;
                t.fontSizeMax = 34;
                chip.localScale = Vector3.zero;
                Fx.ScaleTo(chip, 1f, 0.35f, Ease.OutBack, 1.6f + (i - 3) * 0.08f);
            }

            yield return new WaitForSecondsRealtime(1.5f);
            Confetti.I.Rain(120);
            Fx.ScaleTo(_buttons, 1f, 0.4f, Ease.OutBack);
            if (unlocked.Count > 0)
            {
                Sfx.Play(Sfx.Id.Correct);
                App.Toast($"New hat unlocked: {string.Join(", ", unlocked)}!");
            }
            yield return new WaitForSecondsRealtime(1.2f);
            Sfx.DuckMusic(1f);
            _run = null;
        }

        /// <summary>Award card: title, the player's avatar (on fire or crying), name and the stat.</summary>
        void Award(Vector2 pos, string title, Color accent, PlayerInfo p, string stat, bool fire, float delay)
        {
            var card = UIKit.Rect("Award " + title, Root);
            _spawned.Add(card.gameObject);
            card.Place(0.5f, 0.5f, pos, new Vector2(330, 300));
            var f = UIKit.Card(card, Palette.Cream, "Card", 6f, 10f);
            f.transform.parent.GetComponent<RectTransform>().Stretch();
            Widgets.Pill(f.transform, title, accent, fire ? Palette.Cream : Palette.Ink, 26, out var head);
            head.Place(0.5f, 1f, new Vector2(0, -6), new Vector2(290, 54));
            var av = Avatar.Create(f.transform, 100, p.color, p.face);
            var art = av.GetComponent<RectTransform>();
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0f);
            art.pivot = new Vector2(0.5f, 0f);
            art.anchoredPosition = new Vector2(0, 78);
            art.sizeDelta = new Vector2(100, 100);
            if (fire) av.SetStreaks(Mathf.Max(Avatar.FireAt, p.bestStreak), 0);
            else av.SetStreaks(0, Mathf.Max(Avatar.CryAt, p.worstMiss));
            var name = UIKit.Text(f.transform, p.name, 34, Palette.Ink, false);
            name.rectTransform.Place(0.5f, 0f, new Vector2(0, 58), new Vector2(300, 40));
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 18;
            name.fontSizeMax = 34;
            var st = UIKit.Text(f.transform, stat, 30, accent.Darken(0.2f));
            st.rectTransform.Place(0.5f, 0f, new Vector2(0, 24), new Vector2(300, 34));
            card.localScale = Vector3.zero;
            card.localRotation = Quaternion.Euler(0, 0, fire ? -4f : 4f);
            Fx.ScaleTo(card, 1f, 0.45f, Ease.OutBack, delay);
            Fx.Run(AwardSound(delay, fire));
        }

        IEnumerator AwardSound(float delay, bool fire)
        {
            yield return new WaitForSecondsRealtime(delay);
            Sfx.Play(fire ? Sfx.Id.Correct : Sfx.Id.Wrong, 0.5f, fire ? 1.2f : 0.9f);
        }

        IEnumerator Drop(Avatar av, RectTransform rt, Vector2 land, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            var from = rt.anchoredPosition;
            Sfx.Play(Sfx.Id.Whoosh, 0.6f, 1.4f);
            yield return Ease.Tween(0.4f, k => rt.anchoredPosition = Vector2.Lerp(from, land, k), Ease.InCubic, rt);
            // landing squash
            yield return Ease.Tween(0.12f, k => rt.localScale = new Vector3(1f + 0.25f * (1 - k), 1f - 0.3f * (1 - k), 1), Ease.OutCubic, rt);
            rt.localScale = Vector3.one;
            Sfx.Play(Sfx.Id.Blip, 0.8f, 0.7f);
            if (av) av.Bounce();
        }

        void Update()
        {
            if (_banner && !Fx.IsBusy(_banner) && _banner.localScale.x > 0.9f)
            {
                float t = Time.unscaledTime;
                _banner.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2f) * 2f);
                _banner.localScale = Vector3.one * (1f + Mathf.Sin(t * 4f) * 0.02f);
            }
        }
    }
}
