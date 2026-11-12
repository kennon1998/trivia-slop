using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// Between questions: rows start in the old order, bars grow and scores count up, then rows
    /// slide into the new ranking (the classic overtake moment).
    /// </summary>
    public class ScoreScreen : UIScreen
    {
        class Row
        {
            public RectTransform root;
            public TextMeshProUGUI rank, name, score, gained;
            public RectTransform bar, gainedRt, crown, streakRt;
            public TextMeshProUGUI streak;
            public Image barFill;
            public Avatar avatar;
        }

        const float RowH = 96f, Top = 300f;
        readonly List<Row> _rows = new();
        RectTransform _list;
        TextMeshProUGUI _title, _footer;
        Coroutine _run;

        protected override void Build()
        {
            _title = UIKit.Text(Root, "SCOREBOARD", 110, Palette.Tangerine);
            _title.rectTransform.Place(0.5f, 1f, new Vector2(0, -100), new Vector2(1400, 140));
            UIKit.Outlined(_title, 0.26f);
            _list = UIKit.Rect("List", Root);
            _list.Place(0.5f, 0.5f, new Vector2(0, -30), new Vector2(1400, 820));
            _footer = UIKit.Text(Root, "", 38, Palette.Cream.A(0.8f));
            _footer.rectTransform.Place(0.5f, 0f, new Vector2(0, 60), new Vector2(1400, 60));
        }

        public override void OnShow()
        {
            _title.rectTransform.localScale = Vector3.one * 1.5f;
            Fx.ScaleTo(_title.rectTransform, 1f, 0.4f, Ease.OutBack);
        }

        public override void OnState(NetState s, bool phaseChanged)
        {
            if (!phaseChanged) return;
            bool last = s.round >= s.rounds;
            _footer.text = last ? "FINAL RESULTS NEXT!" : $"next question coming up…  ({s.round} of {s.rounds} done)";
            if (_run != null) StopCoroutine(_run);
            _run = StartCoroutine(Animate(s));
        }

        Row MakeRow(PlayerInfo p)
        {
            var rt = UIKit.Rect("Row " + p.name, _list);
            rt.Place(0.5f, 0.5f, Vector2.zero, new Vector2(1400, RowH - 10));
            var fill = UIKit.Card(rt, p.id == Net.I.LocalId ? Palette.Cream : Palette.Cream.Darken(0.08f), "Card", 5f, 7f);
            fill.transform.parent.GetComponent<RectTransform>().Stretch();

            var rank = UIKit.Text(fill.transform, "1", 54, Palette.InkSoft);
            rank.rectTransform.Place(0f, 0.5f, new Vector2(56, 0), new Vector2(90, 80));
            var av = Avatar.Create(fill.transform, 74, p.color, p.face);
            av.GetComponent<RectTransform>().Place(0f, 0.5f, new Vector2(150, 0), new Vector2(74, 74));
            var name = UIKit.Text(fill.transform, p.name, 40, Palette.Ink, false, TextAlignmentOptions.MidlineLeft);
            name.rectTransform.Place(0f, 0.5f, new Vector2(330, 0), new Vector2(230, 70));
            name.fontStyle = FontStyles.Bold;
            name.enableAutoSizing = true;
            name.fontSizeMin = 20;
            name.fontSizeMax = 40;
            name.textWrappingMode = TextWrappingModes.NoWrap;

            var track = UIKit.Img(fill.transform, UIKit.Rounded, Palette.Ink.A(0.1f), "Track");
            track.rectTransform.Place(0f, 0.5f, new Vector2(790, 0), new Vector2(430, 40));
            var bar = UIKit.Img(track.transform, UIKit.Rounded, Palette.PlayerColor(p.color), "Bar");
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = new Vector2(0, 1);
            bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;

            var score = UIKit.Text(fill.transform, "0", 52, Palette.Ink, true, TextAlignmentOptions.MidlineRight);
            score.rectTransform.Place(1f, 0.5f, new Vector2(-268, 0), new Vector2(220, 80));

            var gained = Widgets.Pill(fill.transform, "+0", Palette.Mint, Palette.Ink, 30, out var gainedRt);
            gainedRt.Place(1f, 0.5f, new Vector2(-84, 0), new Vector2(140, 56));

            var crown = Widgets.Crown(fill.transform, 54);
            crown.Place(0f, 1f, new Vector2(150, 2), new Vector2(54, 38));
            crown.localRotation = Quaternion.Euler(0, 0, -12);
            crown.gameObject.SetActive(false);

            var streak = Widgets.FlameBadge(fill.transform, out var streakRt);
            streakRt.Place(0f, 0.5f, new Vector2(500, 0), new Vector2(86, 42));
            streakRt.gameObject.SetActive(false);

            return new Row { root = rt, rank = rank, name = name, score = score, gained = gained, gainedRt = gainedRt, bar = bar.rectTransform, barFill = bar, avatar = av, crown = crown, streak = streak, streakRt = streakRt };
        }

        static float YFor(int index) => Top - index * RowH;

        IEnumerator Animate(NetState s)
        {
            foreach (var r in _rows) Destroy(r.root.gameObject);
            _rows.Clear();

            var players = s.players.ToList();
            var before = players.OrderByDescending(p => p.prevScore).ToList();
            var after = players.OrderByDescending(p => p.score).ToList();
            int maxScore = Mathf.Max(1, after.Count > 0 ? after[0].score : 1);
            var rows = new Dictionary<ulong, Row>();

            // 1. rows fly in, in the old order
            for (int i = 0; i < before.Count; i++)
            {
                var p = before[i];
                var row = MakeRow(p);
                rows[p.id] = row;
                _rows.Add(row);
                row.rank.text = (i + 1).ToString();
                row.score.text = p.prevScore.ToString("N0");
                row.bar.anchorMax = new Vector2(p.prevScore / (float)maxScore, 1);
                row.gainedRt.gameObject.SetActive(false);
                row.root.anchoredPosition = new Vector2(-1800, YFor(i));
                Fx.MoveTo(row.root, new Vector2(0, YFor(i)), 0.45f, Ease.OutBack, i * 0.06f);
            }
            Sfx.Play(Sfx.Id.Whoosh);
            yield return new WaitForSecondsRealtime(0.6f + before.Count * 0.06f);

            // 2. gains pop and scores count up
            foreach (var p in before)
            {
                var row = rows[p.id];
                if (p.gained > 0)
                {
                    row.gainedRt.gameObject.SetActive(true);
                    row.gained.text = $"+{p.gained}";
                    row.gainedRt.localScale = Vector3.zero;
                    Fx.ScaleTo(row.gainedRt, 1f, 0.35f, Ease.OutBack);
                    row.avatar.SetMood(Avatar.Mood.Happy);
                    row.avatar.Bounce();
                }
                else row.avatar.SetMood(Avatar.Mood.Sad);
                // streaks: flame badge for hot runs, tears for cold ones (no flames here; rows are tight)
                row.avatar.SetStreaks(0, p.missStreak);
                if (p.streak >= 2)
                {
                    row.streakRt.gameObject.SetActive(true);
                    row.streak.text = $"x{p.streak}";
                    row.streakRt.localScale = Vector3.zero;
                    Fx.ScaleTo(row.streakRt, 1f, 0.4f, Ease.OutBack, 0.15f);
                }
                Fx.Count(row.score, p.prevScore, p.score, 0.9f);
                float from = p.prevScore / (float)maxScore, to = p.score / (float)maxScore;
                var bar = row.bar;
                Fx.Play(bar, "bar", Ease.Tween(0.9f, k => bar.anchorMax = new Vector2(Mathf.Lerp(from, to, k), 1), Ease.OutCubic, bar));
            }
            for (int i = 0; i < 6; i++)
            {
                Sfx.Play(Sfx.Id.CountTick, 0.5f, 1f + i * 0.08f);
                yield return new WaitForSecondsRealtime(0.12f);
            }
            yield return new WaitForSecondsRealtime(0.4f);

            // 3. re-rank: rows slide to their new places
            bool moved = false;
            for (int i = 0; i < after.Count; i++)
            {
                var row = rows[after[i].id];
                int oldIndex = before.IndexOf(after[i]);
                if (oldIndex != i) moved = true;
                Fx.MoveTo(row.root, new Vector2(0, YFor(i)), 0.5f, Ease.OutBack);
                row.rank.text = (i + 1).ToString();
                if (oldIndex > i) // climbed!
                {
                    row.root.SetAsLastSibling();
                    Fx.Pop(row.root, 1.06f, 0.4f);
                }
            }
            if (moved) Sfx.Play(Sfx.Id.Whoosh, 0.8f, 1.3f);
            yield return new WaitForSecondsRealtime(0.5f);

            if (after.Count > 0 && after[0].score > 0)
            {
                var lead = rows[after[0].id];
                lead.crown.gameObject.SetActive(true);
                lead.crown.localScale = Vector3.zero;
                Fx.ScaleTo(lead.crown, 1f, 0.5f, Ease.OutElastic);
                lead.rank.color = Palette.Tangerine;
                Sfx.Play(Sfx.Id.Join, 0.7f);
            }
            _run = null;
        }
    }
}
