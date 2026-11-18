using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// Intro banner → question card + timer + answer tiles → reveal. The bottom strip shows every
    /// player; they hop and get a check when they lock in, then grin or frown at the reveal.
    /// </summary>
    public class GameScreen : UIScreen
    {
        class Tile
        {
            public RectTransform root;
            public JuicyButton button;
            public TextMeshProUGUI letter;
            public RectTransform stamp;
            public RectTransform pickers;
            public CanvasGroup group;
            public Color color;
        }

        class StripSeat
        {
            public RectTransform root;
            public Avatar avatar;
            public TextMeshProUGUI name;
            public RectTransform check;
            public TextMeshProUGUI floater;
            public RectTransform streakPill;
            public TextMeshProUGUI streakText;
            public int shownStreak;
            public ulong id;
            public bool answeredShown;
        }

        static readonly string[] Letters = { "A", "B", "C", "D" };

        RectTransform _banner, _card, _tilesRoot, _strip, _timerBadge, _result;
        TextMeshProUGUI _bannerTitle, _bannerSub, _prompt, _roundPill, _catPill, _diffPill, _timerText, _resultTitle, _resultSub;
        RectTransform _roundPillRt, _catPillRt, _diffPillRt;
        Image _timerFill, _timerTrack, _resultFill, _timerRing;
        readonly List<Tile> _tiles = new();
        readonly List<StripSeat> _seats = new();
        NetState _s;
        BrawlDirector _brawl;
        Phase _phase = (Phase)(-1);
        int _myChoice = -1;
        int _lastTickSecond = -1;
        bool _revealed;

        protected override void Build()
        {
            // top pills
            _roundPill = Widgets.Pill(Root, "ROUND 1 / 10", Palette.InkSoft, Palette.Cream, 34, out _roundPillRt);
            _roundPillRt.Place(0f, 1f, new Vector2(200, -60), new Vector2(300, 72));
            _catPill = Widgets.Pill(Root, "CATEGORY", Palette.Lemon, Palette.Ink, 34, out _catPillRt);
            _catPillRt.Place(0.5f, 1f, new Vector2(0, -60), new Vector2(560, 72));
            _diffPill = Widgets.Pill(Root, "MEDIUM", Palette.Sky, Palette.Ink, 30, out _diffPillRt);
            _diffPillRt.Place(1f, 1f, new Vector2(-180, -60), new Vector2(240, 72));

            // question card
            _card = UIKit.Rect("QuestionCard", Root);
            _card.Place(0.5f, 0.5f, new Vector2(0, 265), new Vector2(1560, 270));
            var cf = UIKit.Card(_card, Palette.Cream, "Card", 7f, 12f);
            cf.transform.parent.GetComponent<RectTransform>().Stretch();
            _prompt = UIKit.Text(cf.transform, "", 58, Palette.Ink, false);
            _prompt.rectTransform.Stretch(60, 150, 22, 82);
            _prompt.enableAutoSizing = true;
            _prompt.fontSizeMin = 30;
            _prompt.fontSizeMax = 60;
            _prompt.fontStyle = FontStyles.Bold;

            // timer bar along the bottom of the card
            _timerTrack = UIKit.Img(cf.transform, UIKit.Rounded, Palette.Ink.A(0.12f), "TimerTrack");
            _timerTrack.rectTransform.anchorMin = new Vector2(0, 0);
            _timerTrack.rectTransform.anchorMax = new Vector2(1, 0);
            _timerTrack.rectTransform.offsetMin = new Vector2(40, 18);
            _timerTrack.rectTransform.offsetMax = new Vector2(-150, 42);
            _timerFill = UIKit.Img(_timerTrack.transform, UIKit.Rounded, Palette.Mint, "TimerFill");
            _timerFill.rectTransform.anchorMin = Vector2.zero;
            _timerFill.rectTransform.anchorMax = Vector2.one;
            _timerFill.rectTransform.offsetMin = _timerFill.rectTransform.offsetMax = Vector2.zero;

            // countdown badge hanging off the card's right edge
            _timerBadge = UIKit.Rect("TimerBadge", _card);
            _timerBadge.Place(1f, 0.5f, new Vector2(-40, 0), new Vector2(170, 170));
            var bo = UIKit.Img(_timerBadge, UIKit.Circle, Palette.Ink, "Outline");
            bo.rectTransform.Stretch(-7, -7, -7, -7);
            _timerRing = UIKit.Img(_timerBadge, UIKit.Circle, Palette.Tangerine, "Fill");
            _timerRing.rectTransform.Stretch();
            _timerText = UIKit.Text(_timerBadge, "20", 84, Palette.Cream);
            _timerText.rectTransform.Stretch(0, 0, 0, 10);
            UIKit.Outlined(_timerText, 0.2f);

            // answer tiles
            _tilesRoot = UIKit.Rect("Tiles", Root);
            _tilesRoot.Place(0.5f, 0.5f, new Vector2(0, -130), new Vector2(1560, 360));
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var color = Palette.Answer[i];
                var b = UIKit.Button(_tilesRoot, "", color, () => Answer(idx), 46, Palette.Ink);
                var rt = b.GetComponent<RectTransform>();
                var label = b.Label;
                label.font = UIKit.Body;
                label.fontStyle = FontStyles.Bold;
                label.fontSizeMax = 46;
                label.fontSizeMin = 22;
                label.textWrappingMode = TextWrappingModes.Normal;
                label.rectTransform.Stretch(130, 30, 8, 14);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.fontMaterial = label.font.material; // no shadow on dark text

                var badge = UIKit.Img(b.Fill.transform, UIKit.Circle, Palette.Ink, "Badge");
                badge.rectTransform.Place(0f, 0.5f, new Vector2(68, 2), new Vector2(84, 84));
                var letter = UIKit.Text(badge.transform, Letters[i], 54, color);
                letter.rectTransform.Stretch(0, 0, 0, 6);

                var stamp = UIKit.Rect("Stamp", b.Fill.transform);
                stamp.Place(1f, 1f, new Vector2(-120, -6), new Vector2(210, 60));
                Widgets.Pill(stamp, "LOCKED IN", Palette.Ink, Palette.Cream, 28, out var pillRt);
                pillRt.Stretch();
                stamp.localRotation = Quaternion.Euler(0, 0, -6);

                var pickers = UIKit.Rect("Pickers", b.Fill.transform);
                pickers.Place(1f, 0f, new Vector2(-30, 10), new Vector2(10, 64));

                _tiles.Add(new Tile { root = rt, button = b, letter = letter, stamp = stamp, pickers = pickers, group = rt.Group(), color = color });
            }

            // player strip
            _strip = UIKit.Rect("Strip", Root);
            _strip.Place(0.5f, 0f, new Vector2(0, 80), new Vector2(1800, 140));

            // intro banner
            _banner = UIKit.Rect("Banner", Root);
            _banner.Place(0.5f, 0.5f, new Vector2(0, 60), new Vector2(1400, 420));
            _bannerTitle = UIKit.Text(_banner, "ROUND 1", 230, Palette.Lemon);
            _bannerTitle.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 60), new Vector2(1400, 260));
            _bannerTitle.textWrappingMode = TextWrappingModes.NoWrap;
            UIKit.Outlined(_bannerTitle, 0.3f);
            _bannerSub = UIKit.Text(_banner, "", 64, Palette.Cream);
            _bannerSub.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -110), new Vector2(1400, 90));
            UIKit.Shadowed(_bannerSub);

            // local result banner (correct / wrong)
            _result = UIKit.Rect("Result", Root);
            _result.Place(0.5f, 0.5f, new Vector2(0, 98), new Vector2(720, 82));
            _resultFill = UIKit.Card(_result, Palette.Mint, "Card", 7f, 12f);
            _resultFill.transform.parent.GetComponent<RectTransform>().Stretch();
            _resultTitle = UIKit.Text(_resultFill.transform, "CORRECT!", 50, Palette.Ink);
            _resultTitle.rectTransform.Place(0.5f, 1f, new Vector2(0, -29), new Vector2(680, 50));
            _resultTitle.textWrappingMode = TextWrappingModes.NoWrap;
            _resultTitle.enableAutoSizing = true;
            _resultTitle.fontSizeMin = 28;
            _resultTitle.fontSizeMax = 50;
            _resultSub = UIKit.Text(_resultFill.transform, "+845", 40, Palette.Ink, false);
            _resultSub.rectTransform.Place(0.5f, 0f, new Vector2(0, 17), new Vector2(660, 30));
            _resultSub.textWrappingMode = TextWrappingModes.NoWrap;
            _resultSub.overflowMode = TextOverflowModes.Ellipsis;
            _resultSub.enableAutoSizing = true;
            _resultSub.fontSizeMin = 20;
            _resultSub.fontSizeMax = 32;
            _resultSub.fontStyle = FontStyles.Bold;

            // the post-question brawl plays on top of everything, using the strip characters
            _brawl = BrawlDirector.Create(Root);
        }

        public override void OnShow()
        {
            _phase = (Phase)(-1);
            foreach (var seat in _seats) Destroy(seat.root.gameObject);
            _seats.Clear();
            _banner.gameObject.SetActive(false);
            _result.gameObject.SetActive(false);
        }

        public override void OnHide()
        {
            _brawl.Restore();
            Sfx.MusicTempo(1f);
            App.Backdrop.Tint(Palette.White, 0);
        }

        // ---------------- state ----------------

        public override void OnState(NetState s, bool phaseChanged)
        {
            _s = s;
            SyncStrip(s);
            if (phaseChanged || s.phase != _phase)
            {
                var prev = _phase;
                _phase = s.phase;
                switch (s.phase)
                {
                    case Phase.Intro: EnterIntro(s); break;
                    case Phase.Question: EnterQuestion(s, prev != Phase.Intro); break;
                    case Phase.Reveal: EnterReveal(s); break;
                    case Phase.Brawl: EnterBrawl(s); break;
                }
            }
            UpdateAnswered(s);
        }

        void SetHeader(NetState s)
        {
            _roundPill.text = s.doublePoints ? $"ROUND {s.round} / {s.rounds}  ·  x2" : $"ROUND {s.round} / {s.rounds}";
            _catPill.text = QuestionBank.ShortName(s.category).ToUpperInvariant();
            string d = string.IsNullOrEmpty(s.difficulty) ? "medium" : s.difficulty;
            _diffPill.text = d.ToUpperInvariant();
            var diffColor = d == "hard" ? Palette.Bubblegum : d == "easy" ? Palette.Mint : Palette.Sky;
            foreach (var img in _diffPillRt.GetComponentsInChildren<Image>())
                if (img.name == "Fill") img.color = diffColor;
        }

        void EnterIntro(NetState s)
        {
            _brawl.Restore();
            _myChoice = -1;
            _revealed = false;
            SetHeader(s);
            _card.gameObject.SetActive(false);
            _tilesRoot.gameObject.SetActive(false);
            _result.gameObject.SetActive(false);
            foreach (var seat in _seats) { seat.avatar.SetMood(Avatar.Mood.Idle); seat.answeredShown = false; seat.check.gameObject.SetActive(false); }
            App.Backdrop.Tint(Palette.White, 0);
            Sfx.MusicTempo(1f);
            Sfx.DuckMusic(1f);

            foreach (var p in new[] { _roundPillRt, _catPillRt, _diffPillRt })
            {
                p.localScale = Vector3.zero;
                Fx.ScaleTo(p, 1f, 0.4f, Ease.OutBack, 0.5f);
            }

            bool last = s.round == s.rounds;
            _bannerTitle.text = last ? "FINAL ROUND!" : s.doublePoints ? "BONUS ROUND!" : $"ROUND {s.round}";
            _bannerTitle.fontSize = last || s.doublePoints ? 170 : 230;
            _bannerSub.text = s.doublePoints
                ? $"DOUBLE POINTS!  ·  {QuestionBank.ShortName(s.category)}"
                : QuestionBank.ShortName(s.category);
            _banner.gameObject.SetActive(true);
            Fx.Run(IntroRoutine());
        }

        IEnumerator IntroRoutine()
        {
            var title = _bannerTitle.rectTransform;
            var sub = _bannerSub.rectTransform;
            title.localScale = Vector3.one * 3f;
            sub.localScale = Vector3.zero;
            _banner.Group().alpha = 1f;
            Sfx.Play(Sfx.Id.Whoosh);
            yield return Ease.Tween(0.3f, k => title.localScale = Vector3.one * Mathf.LerpUnclamped(3f, 1f, k), Ease.OutBack, title);
            Sfx.Play(Sfx.Id.Reveal, 0.8f);
            App.Flash(Palette.Lemon, 0.25f, 0.15f);
            Fx.Shake(title, 22f, 0.3f);
            yield return Ease.Tween(0.35f, k => sub.localScale = Vector3.one * k, Ease.OutBack, sub);
            Fx.Pop(sub, 1.1f, 0.3f);
        }

        void EnterQuestion(NetState s, bool skippedIntro)
        {
            SetHeader(s);
            _banner.gameObject.SetActive(false);
            _myChoice = -1;
            _lastTickSecond = -1;
            _prompt.text = s.prompt;

            _card.gameObject.SetActive(true);
            _card.localScale = Vector3.one * 0.5f;
            _card.localRotation = Quaternion.Euler(0, 0, -3);
            Fx.ScaleTo(_card, 1f, 0.45f, Ease.OutBack);
            Fx.Play(_card, "rot", Ease.Tween(0.5f, k => _card.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-3f, 0f, k)), Ease.OutElastic, _card));
            Sfx.Play(Sfx.Id.Whoosh, 0.8f, 1.2f);

            _tilesRoot.gameObject.SetActive(true);
            int n = s.choices.Length;
            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                bool on = i < n;
                t.root.gameObject.SetActive(on);
                if (!on) continue;
                t.button.SetLabel(s.choices[i]);
                t.button.SetColor(t.color);
                t.button.Interactable = true;
                t.group.alpha = 1f;
                t.stamp.gameObject.SetActive(false);
                foreach (Transform c in t.pickers) Destroy(c.gameObject);
                // layout: 2x2 grid, or a single wide row for true/false
                Vector2 pos = n == 2
                    ? new Vector2(i == 0 ? -395 : 395, 0)
                    : new Vector2(i % 2 == 0 ? -395 : 395, i < 2 ? 92 : -92);
                Vector2 size = n == 2 ? new Vector2(760, 200) : new Vector2(760, 164);
                t.root.Place(0.5f, 0.5f, pos, size);
                t.root.localScale = Vector3.zero;
                Fx.ScaleTo(t.root, 1f, 0.4f, Ease.OutBack, 0.15f + i * 0.07f);
            }
            Fx.Run(TileSounds(n));
        }

        IEnumerator TileSounds(int n)
        {
            for (int i = 0; i < n; i++)
            {
                yield return new WaitForSecondsRealtime(i == 0 ? 0.15f : 0.07f);
                Sfx.Play(Sfx.Id.Blip, 0.35f, 1f + i * 0.12f);
            }
        }

        void Answer(int i)
        {
            if (_s == null || _phase != Phase.Question || _myChoice >= 0) return;
            if (i >= _s.choices.Length) return;
            _myChoice = i;
            float elapsed = Mathf.Max(0f, _s.duration - Net.I.Remaining);
            Net.I.Send(new Cmd { t = "answer", choice = i, elapsed = elapsed });
            Sfx.Play(Sfx.Id.Lock);
            for (int k = 0; k < _tiles.Count; k++)
            {
                var t = _tiles[k];
                if (!t.root.gameObject.activeSelf) continue;
                t.button.Interactable = false;
                t.button.Fill.color = t.color; // locked, not wrong: keep the tile colors until the reveal
                if (k == i)
                {
                    t.stamp.gameObject.SetActive(true);
                    t.stamp.localScale = Vector3.one * 2f;
                    Fx.ScaleTo(t.stamp, 1f, 0.25f, Ease.OutBack);
                    Fx.Pop(t.root, 1.08f, 0.3f);
                }
                else Fx.Play(t.group, "fade", Ease.Tween(0.2f, a => t.group.alpha = Mathf.Lerp(1f, 0.45f, a), Ease.OutCubic, t.group));
            }
        }

        void EnterReveal(NetState s)
        {
            if (_revealed) return;
            _revealed = true;
            _banner.gameObject.SetActive(false);
            if (!_card.gameObject.activeSelf) EnterQuestion(s, true);
            _timerText.text = "0";
            SetTimerFill(0);
            Fx.Run(RevealRoutine(s));
        }

        IEnumerator RevealRoutine(NetState s)
        {
            int correct = s.correctIndex;
            // drumroll beat
            Sfx.Play(Sfx.Id.Reveal);
            for (int k = 0; k < _tiles.Count; k++)
            {
                var t = _tiles[k];
                if (!t.root.gameObject.activeSelf) continue;
                t.button.Interactable = false;
                t.button.Fill.color = t.color;
            }
            yield return new WaitForSecondsRealtime(0.45f);

            for (int k = 0; k < _tiles.Count; k++)
            {
                var t = _tiles[k];
                if (!t.root.gameObject.activeSelf) continue;
                if (k == correct)
                {
                    t.group.alpha = 1f;
                    Fx.ScaleTo(t.root, 1.08f, 0.4f, Ease.OutElastic);
                    App.Backdrop.Tint(t.color, 0.6f);
                    App.Backdrop.pulse = 1f;
                }
                else
                {
                    t.button.Fill.color = Palette.Muted;
                    Fx.ScaleTo(t.root, 0.94f, 0.3f, Ease.OutCubic);
                    Fx.Play(t.group, "fade", Ease.Tween(0.3f, a => t.group.alpha = Mathf.Lerp(t.group.alpha, 0.55f, a), Ease.OutCubic, t.group));
                }
            }

            // who picked what: mini avatars pop onto each tile
            var perTile = new Dictionary<int, int>();
            float delay = 0.1f;
            foreach (var p in s.players)
            {
                if (p.choice < 0 || p.choice >= _tiles.Count) continue;
                var tile = _tiles[p.choice];
                perTile.TryGetValue(p.choice, out int count);
                perTile[p.choice] = count + 1;
                var mini = Avatar.Create(tile.pickers, 58, p.color, p.face, "Picker");
                var mrt = mini.GetComponent<RectTransform>();
                mrt.Place(1f, 0.5f, new Vector2(-30 - count * 46f, 0), new Vector2(58, 58));
                mini.SetMood(p.correct ? Avatar.Mood.Happy : Avatar.Mood.Sad);
                mrt.localScale = Vector3.zero;
                Fx.ScaleTo(mrt, 1f, 0.35f, Ease.OutBack, delay);
                delay += 0.06f;
            }

            // local verdict
            var me = s.Find(Net.I.LocalId);
            if (me != null)
            {
                _result.gameObject.SetActive(true);
                if (me.correct)
                {
                    _resultFill.color = Palette.Mint;
                    _resultTitle.text = me.streak >= Avatar.FireAt ? $"ON FIRE! x{me.streak}" : me.gained >= (s.doublePoints ? 2000 : 1000) ? "LIGHTNING!" : "CORRECT!";
                    _resultSub.text = me.streak >= 2 ? $"+{me.gained:N0} points  ·  {me.streak} in a row" : $"+{me.gained:N0} points";
                    if (me.underdog) _resultSub.text += "  ·  underdog bonus";
                    else if (s.doublePoints) _resultSub.text += "  ·  doubled!";
                    Sfx.Play(Sfx.Id.Correct);
                    Confetti.I.Burst(_tiles[correct].root.anchoredPosition + _tilesRoot.anchoredPosition, 46, 1f,
                        new[] { _tiles[correct].color, Palette.Cream, Palette.Tangerine });
                    App.Flash(Palette.Mint, 0.25f, 0.15f);
                }
                else
                {
                    _resultFill.color = me.choice < 0 ? Palette.Lemon : Palette.Bubblegum;
                    string answer = $"it was {Letters[Mathf.Clamp(correct, 0, 3)]}: {s.choices[Mathf.Clamp(correct, 0, s.choices.Length - 1)]}";
                    if (me.lostStreak >= Avatar.FireAt) { _resultTitle.text = "FIRE'S OUT!"; _resultSub.text = $"{me.lostStreak}-answer streak snapped · {answer}"; }
                    else if (me.missStreak >= Avatar.CryAt) { _resultTitle.text = me.choice < 0 ? "STILL TOO SLOW..." : "OOF, AGAIN..."; _resultSub.text = $"{me.missStreak} misses in a row · {answer}"; }
                    else { _resultTitle.text = me.choice < 0 ? "TOO SLOW!" : "NOPE!"; _resultSub.text = answer; }
                    Sfx.Play(Sfx.Id.Wrong);
                    Fx.Shake(_card, 14f, 0.35f);
                }
                _result.localScale = Vector3.zero;
                _result.localRotation = Quaternion.Euler(0, 0, me.correct ? 1.5f : -1.5f);
                Fx.ScaleTo(_result, 1f, 0.45f, Ease.OutBack);
            }

            // strip reactions and floating points
            foreach (var seat in _seats)
            {
                var p = s.Find(seat.id);
                if (p == null) continue;
                seat.avatar.SetMood(p.correct ? Avatar.Mood.Happy : p.choice < 0 ? Avatar.Mood.Shocked : Avatar.Mood.Sad);
                if (p.correct)
                {
                    seat.avatar.Bounce();
                    Fx.Run(Floater(seat, $"+{p.gained}"));
                }
            }
        }

        /// <summary>The brawl happens right here: the strip characters fight below the question.</summary>
        void EnterBrawl(NetState s)
        {
            if (!_revealed) EnterReveal(s);
            var fighters = new List<BrawlDirector.Fighter>();
            foreach (var seat in _seats)
            {
                var p = s.Find(seat.id);
                if (p == null || !p.connected || !seat.avatar) continue;
                fighters.Add(new BrawlDirector.Fighter { id = seat.id, av = seat.avatar, correct = p.correct });
            }
            _brawl.Play(fighters, s.brawl);
        }

        IEnumerator Floater(StripSeat seat, string text)
        {
            var f = seat.floater;
            f.text = text;
            f.gameObject.SetActive(true);
            var rt = f.rectTransform;
            yield return Ease.Tween(0.9f, k =>
            {
                rt.anchoredPosition = new Vector2(0, 110 + 70 * k);
                f.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                rt.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.5f, 1.2f, k / 0.15f) : 1f);
            }, Ease.OutCubic, f);
            if (f) f.gameObject.SetActive(false);
        }

        // ---------------- player strip ----------------

        void SyncStrip(NetState s)
        {
            bool changed = _seats.Count != s.players.Count;
            for (int i = 0; !changed && i < _seats.Count; i++) changed = _seats[i].id != s.players[i].id;
            if (!changed) return;

            foreach (var seat in _seats) Destroy(seat.root.gameObject);
            _seats.Clear();
            int n = s.players.Count;
            float spacing = Mathf.Min(210f, 1700f / Mathf.Max(1, n));
            for (int i = 0; i < n; i++)
            {
                var p = s.players[i];
                var rt = UIKit.Rect("Seat", _strip);
                rt.Place(0.5f, 0f, new Vector2((i - (n - 1) / 2f) * spacing, 70), new Vector2(180, 140));
                var av = Avatar.Create(rt, 96, p.color, p.face);
                av.GetComponent<RectTransform>().Place(0.5f, 0f, new Vector2(0, 86), new Vector2(96, 96));
                var name = UIKit.Text(rt, p.name, 26, Palette.Cream, false);
                name.rectTransform.Place(0.5f, 0f, new Vector2(0, 14), new Vector2(180, 34));
                name.enableAutoSizing = true;
                name.fontSizeMin = 14;
                name.fontSizeMax = 26;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                UIKit.Shadowed(name);
                var check = Widgets.Check(rt, 44, Palette.Mint);
                check.Place(0.5f, 0f, new Vector2(52, 122), new Vector2(42, 42));
                check.gameObject.SetActive(false);
                var floater = UIKit.Text(rt, "", 40, Palette.Lemon);
                floater.rectTransform.Place(0.5f, 0f, new Vector2(0, 140), new Vector2(220, 60));
                UIKit.Outlined(floater, 0.25f);
                floater.gameObject.SetActive(false);
                var pillText = Widgets.FlameBadge(rt, out var pill);
                pill.Place(0.5f, 0f, new Vector2(-60, 120), new Vector2(78, 40));
                pill.gameObject.SetActive(false);
                _seats.Add(new StripSeat { root = rt, avatar = av, name = name, check = check, floater = floater, streakPill = pill, streakText = pillText, id = p.id });
            }
        }

        void UpdateAnswered(NetState s)
        {
            foreach (var seat in _seats)
            {
                var p = s.Find(seat.id);
                if (p == null) continue;
                var g = seat.root.Group();
                g.alpha = p.connected ? 1f : 0.35f;
                seat.avatar.SetStreaks(p.streak, p.missStreak);
                if (p.streak != seat.shownStreak)
                {
                    seat.shownStreak = p.streak;
                    bool showPill = p.streak >= 2;
                    seat.streakPill.gameObject.SetActive(showPill);
                    if (showPill)
                    {
                        seat.streakText.text = $"x{p.streak}";
                        Fx.Pop(seat.streakPill, 1.35f, 0.3f);
                    }
                }
                bool show = p.answered && (s.phase == Phase.Question || s.phase == Phase.Reveal);
                if (show && !seat.answeredShown)
                {
                    seat.answeredShown = true;
                    seat.check.gameObject.SetActive(true);
                    seat.check.localScale = Vector3.zero;
                    Fx.ScaleTo(seat.check, 1f, 0.35f, Ease.OutBack);
                    seat.avatar.Bounce();
                    if (p.id != Net.I.LocalId) Sfx.Play(Sfx.Id.Blip, 0.45f, 1.3f);
                }
                if (!show && seat.answeredShown && s.phase == Phase.Intro)
                {
                    seat.answeredShown = false;
                    seat.check.gameObject.SetActive(false);
                }
            }
        }

        // ---------------- timer ----------------

        void SetTimerFill(float k)
        {
            var rt = _timerFill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(k), 1f);
            var c = k > 0.5f ? Color.Lerp(Palette.Lemon, Palette.Mint, (k - 0.5f) * 2f) : Color.Lerp(Palette.Bubblegum, Palette.Lemon, k * 2f);
            _timerFill.color = c;
        }

        void Update()
        {
            if (_s == null) return;
            if (_phase == Phase.Question)
            {
                float rem = Net.I.Remaining;
                float k = _s.duration > 0 ? rem / _s.duration : 0;
                SetTimerFill(k);
                int sec = Mathf.CeilToInt(rem);
                _timerText.text = sec.ToString();
                _timerRing.color = sec <= 5 ? Palette.Bubblegum : Palette.Tangerine;
                if (sec != _lastTickSecond)
                {
                    _lastTickSecond = sec;
                    if (sec <= 5 && sec > 0)
                    {
                        Sfx.Play(Sfx.Id.Tick, 0.9f, 1f + (5 - sec) * 0.06f);
                        Fx.Pop(_timerBadge, 1.25f, 0.25f);
                    }
                    else Fx.Pop(_timerBadge, 1.06f, 0.2f);
                }
                Sfx.MusicTempo(sec <= 5 ? 1.12f : 1f);

                // keyboard: 1-4 or A-D
                var kb = Keyboard.current;
                if (kb != null && _myChoice < 0)
                {
                    if (kb.digit1Key.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Press(0);
                    else if (kb.digit2Key.wasPressedThisFrame || kb.bKey.wasPressedThisFrame) Press(1);
                    else if (kb.digit3Key.wasPressedThisFrame || kb.cKey.wasPressedThisFrame) Press(2);
                    else if (kb.digit4Key.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Press(3);
                }
            }
            else if ((_phase == Phase.Reveal || _phase == Phase.Brawl) && _s.correctIndex >= 0 && _s.correctIndex < _tiles.Count)
            {
                // the correct tile keeps breathing so it reads as "the answer"
                var t = _tiles[_s.correctIndex].root;
                if (!Fx.IsBusy(t)) t.localScale = Vector3.one * (1.06f + Mathf.Sin(Time.unscaledTime * 6f) * 0.025f);
            }

            if (_banner.gameObject.activeSelf && _phase == Phase.Intro)
            {
                var title = _bannerTitle.rectTransform;
                if (!Fx.IsBusy(title)) title.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 3f) * 2.5f);
            }
        }

        void Press(int i)
        {
            if (i < _s.choices.Length) Answer(i);
        }

        public override bool OnBack()
        {
            App.Settings.Open();
            return true;
        }
    }
}
