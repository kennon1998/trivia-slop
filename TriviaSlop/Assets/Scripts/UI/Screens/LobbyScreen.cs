using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>Room code, 8 player slots, and (for the host) rounds, categories and START.</summary>
    public class LobbyScreen : UIScreen
    {
        class Slot
        {
            public RectTransform root;
            public UnityEngine.UI.Image fill;
            public TextMeshProUGUI name, waiting;
            public Avatar avatar;
            public RectTransform you;
            public ulong id = ulong.MaxValue;
        }

        const float GridY = 5f;
        readonly List<Slot> _slots = new();
        readonly List<RectTransform> _codeTiles = new();
        readonly List<TextMeshProUGUI> _codeLetters = new();
        readonly Dictionary<string, JuicyButton> _chips = new();
        RectTransform _codeRow, _hostPanel, _guestPanel;
        TextMeshProUGUI _roundsLabel, _poolLabel, _waitLabel;
        JuicyButton _start, _brawlToggle;
        string _shownCode = "";
        NetState _state;

        protected override void Build()
        {
            var leave = UIKit.Button(Root, "LEAVE", Palette.InkSoft, () => App.LeaveRoom(), 34);
            leave.GetComponent<RectTransform>().Place(0f, 1f, new Vector2(150, -70), new Vector2(220, 84));

            var codeLabel = UIKit.Text(Root, "ROOM CODE", 38, Palette.Cream.A(0.8f));
            codeLabel.rectTransform.Place(0.5f, 1f, new Vector2(0, -50), new Vector2(600, 50));
            _codeRow = UIKit.Rect("Code", Root);
            _codeRow.Place(0.5f, 1f, new Vector2(0, -150), new Vector2(900, 130));

            var copy = UIKit.Button(Root, "COPY", Palette.Sky, CopyCode, 32, Palette.Ink);
            copy.GetComponent<RectTransform>().Place(1f, 1f, new Vector2(-160, -150), new Vector2(200, 84));
            var hint = UIKit.Text(Root, "friends: JOIN GAME and type this code", 28, Palette.Cream.A(0.6f), false);
            hint.rectTransform.Place(0.5f, 1f, new Vector2(0, -240), new Vector2(900, 40));

            // 4 x 2 player slots
            var grid = UIKit.Rect("Slots", Root);
            grid.Place(0.5f, 0.5f, new Vector2(0, GridY), new Vector2(1640, 480));
            for (int i = 0; i < TriviaHost.MaxPlayers; i++)
            {
                int col = i % 4, row = i / 4;
                var rt = UIKit.Rect("Slot " + (i + 1), grid);
                rt.Place(0.5f, 0.5f, new Vector2((col - 1.5f) * 405f, row == 0 ? 110f : -110f), new Vector2(370, 200));
                var fill = UIKit.Card(rt, Palette.InkSoft, "Card", 5f, 8f);
                fill.transform.parent.GetComponent<RectTransform>().Stretch();
                var waiting = UIKit.Text(fill.transform, "waiting…", 32, Palette.Cream.A(0.35f), false);
                waiting.rectTransform.Stretch();
                var av = Avatar.Create(fill.transform, 116, i, i, "Avatar");
                av.GetComponent<RectTransform>().Place(0.5f, 0.5f, new Vector2(0, 24), new Vector2(116, 116));
                var hit = av.gameObject.AddComponent<UnityEngine.UI.Image>();
                hit.color = Palette.Clear;
                av.gameObject.AddComponent<Poke>().avatar = av;
                var name = UIKit.Text(fill.transform, "", 38, Palette.Ink, false);
                name.rectTransform.Place(0.5f, 0f, new Vector2(0, 34), new Vector2(340, 50));
                name.enableAutoSizing = true;
                name.fontSizeMin = 20;
                name.fontSizeMax = 38;
                Widgets.Pill(fill.transform, "YOU", Palette.Tangerine, Palette.Cream, 24, out var you);
                you.Place(1f, 1f, new Vector2(-56, -34), new Vector2(86, 44));
                _slots.Add(new Slot { root = rt, fill = fill, name = name, waiting = waiting, avatar = av, you = you });
            }

            // host controls
            _hostPanel = UIKit.Rect("HostPanel", Root);
            _hostPanel.Place(0.5f, 0f, new Vector2(0, 140), new Vector2(1760, 250));

            var roundsTitle = UIKit.Text(_hostPanel, "ROUNDS", 32, Palette.Cream.A(0.8f));
            roundsTitle.rectTransform.Place(0f, 1f, new Vector2(170, -20), new Vector2(300, 44));
            var minus = Widgets.CircleButton(_hostPanel, Palette.InkSoft, 72, () => StepRounds(-5), "-");
            minus.GetComponent<RectTransform>().Place(0f, 1f, new Vector2(70, -100), new Vector2(72, 72));
            _roundsLabel = UIKit.Text(_hostPanel, "10", 76, Palette.Lemon);
            _roundsLabel.rectTransform.Place(0f, 1f, new Vector2(170, -100), new Vector2(130, 90));
            UIKit.Outlined(_roundsLabel, 0.22f);
            var plus = Widgets.CircleButton(_hostPanel, Palette.InkSoft, 72, () => StepRounds(5), "+");
            plus.GetComponent<RectTransform>().Place(0f, 1f, new Vector2(270, -100), new Vector2(72, 72));

            _brawlToggle = UIKit.Button(_hostPanel, "BRAWLS: ON", Palette.Coral, () =>
            {
                if (_state != null) Net.I.Send(new Cmd { t = "brawls", on = !_state.brawls });
            }, 26);
            _brawlToggle.GetComponent<RectTransform>().Place(0f, 1f, new Vector2(160, -196), new Vector2(262, 56));

            var catTitle = UIKit.Text(_hostPanel, "CATEGORIES", 32, Palette.Cream.A(0.8f));
            catTitle.rectTransform.Place(0.5f, 1f, new Vector2(-20, -20), new Vector2(400, 44));
            var chips = UIKit.Rect("Chips", _hostPanel);
            // top edge 48 px under the panel top; x leaves ~70 px after the rounds "+" and ~30 px before START
            chips.Place(0.5f, 1f, new Vector2(-20, -138), new Vector2(980, 180));
            var names = new List<string> { "ALL" };
            names.AddRange(QuestionBank.Groups);
            for (int i = 0; i < names.Count; i++)
            {
                string g = names[i];
                // 14 chips (ALL + 13 groups) in a 5 x 3 grid
                int col = i % 5, row = i / 5;
                var chip = UIKit.Button(chips, g.ToUpperInvariant(), Palette.InkSoft, () => ToggleGroup(g), 22);
                chip.GetComponent<RectTransform>().Place(0.5f, 1f, new Vector2((col - 2f) * 196f, -26 - row * 58f), new Vector2(186, 50));
                _chips[g] = chip;
            }
            _poolLabel = UIKit.Text(_hostPanel, "", 24, Palette.Cream.A(0.55f), false);
            _poolLabel.rectTransform.Place(1f, 1f, new Vector2(-200, -12), new Vector2(380, 30));

            _start = UIKit.Button(_hostPanel, "START!", Palette.Tangerine, () => Net.I.Send(new Cmd { t = "start" }), 64);
            _start.GetComponent<RectTransform>().Place(1f, 0.5f, new Vector2(-200, -10), new Vector2(360, 150));

            _guestPanel = UIKit.Rect("GuestPanel", Root);
            _guestPanel.Place(0.5f, 0f, new Vector2(0, 130), new Vector2(1400, 120));
            _waitLabel = UIKit.Text(_guestPanel, "", 46, Palette.Cream);
            _waitLabel.rectTransform.Stretch();
            UIKit.Shadowed(_waitLabel);
        }

        public override void OnShow()
        {
            _shownCode = "";
            foreach (var s in _slots) s.id = ulong.MaxValue;
            Sfx.MusicTempo(1f);
            Sfx.DuckMusic(1f);
            App.Backdrop.Tint(Palette.White, 0);
        }

        public override void OnState(NetState s, bool phaseChanged)
        {
            _state = s;
            SetCode(Net.I.Code);
            bool amHost = Net.I.IsHost;
            _hostPanel.gameObject.SetActive(amHost);
            _guestPanel.gameObject.SetActive(!amHost);

            var hostPlayer = s.players.FirstOrDefault(p => p.isHost);
            _waitLabel.text = $"waiting for <color=#{ColorUtility.ToHtmlStringRGB(Palette.Lemon)}>{hostPlayer?.name ?? "the host"}</color> to start";

            // slots
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                var p = i < s.players.Count ? s.players[i] : null;
                bool filled = p != null;
                slot.avatar.gameObject.SetActive(filled);
                slot.name.gameObject.SetActive(filled);
                slot.waiting.gameObject.SetActive(!filled);
                slot.avatar.SetCrown(filled && p.isHost); // the host wears the crown
                slot.you.gameObject.SetActive(filled && p.id == Net.I.LocalId);
                slot.fill.color = filled ? Palette.Cream : Palette.InkSoft;
                if (filled)
                {
                    slot.avatar.Set(p.color, p.face);
                    slot.name.text = p.name;
                    if (slot.id != p.id)
                    {
                        // somebody new in this seat: pop + hop + a little confetti
                        bool wasEmpty = slot.id == ulong.MaxValue;
                        slot.id = p.id;
                        slot.root.localScale = Vector3.one * 0.6f;
                        Fx.ScaleTo(slot.root, 1f, 0.45f, Ease.OutElastic);
                        slot.avatar.Bounce();
                        if (wasEmpty && !phaseChanged)
                        {
                            Sfx.Play(Sfx.Id.Join);
                            Confetti.I.Burst(SlotCanvasPos(slot), 18, 0.6f, new[] { Palette.PlayerColor(p.color), Palette.Cream });
                        }
                    }
                }
                else slot.id = ulong.MaxValue;
            }

            // host controls
            _roundsLabel.text = s.rounds.ToString();
            _brawlToggle.SetLabel(s.brawls ? "BRAWLS: ON" : "BRAWLS: OFF");
            _brawlToggle.SetColor(s.brawls ? Palette.Coral : Palette.InkSoft);
            foreach (var kv in _chips)
            {
                bool on = kv.Key == "ALL" ? s.groups.Count == 0 : s.groups.Contains(kv.Key);
                kv.Value.SetColor(on ? Palette.Mint : Palette.InkSoft);
                kv.Value.Label.color = on ? Palette.Ink : Palette.Cream;
            }
            int pool = QuestionBank.CountInGroups(s.groups);
            _poolLabel.text = QuestionBank.All.Count == 0
                ? "no questions found — run `npm run fetch-questions`"
                : $"{pool:N0} questions in the pool";
            _start.Interactable = QuestionBank.All.Count > 0 && s.players.Count > 0;
        }

        Vector2 SlotCanvasPos(Slot slot)
        {
            // slot positions are relative to the centered grid
            return slot.root.anchoredPosition + new Vector2(0, GridY);
        }

        void SetCode(string code)
        {
            if (code == _shownCode) return;
            _shownCode = code;
            foreach (var t in _codeTiles) Destroy(t.gameObject);
            _codeTiles.Clear();
            _codeLetters.Clear();
            float w = 104, gap = 14;
            float start = -(code.Length - 1) * (w + gap) / 2f;
            for (int i = 0; i < code.Length; i++)
            {
                var tile = UIKit.Rect("Tile", _codeRow);
                tile.Place(0.5f, 0.5f, new Vector2(start + i * (w + gap), 0), new Vector2(w, 124));
                var f = UIKit.Card(tile, Palette.Cream, "Card", 5f, 9f);
                f.transform.parent.GetComponent<RectTransform>().Stretch();
                var t = UIKit.Text(f.transform, code[i].ToString(), 90, Palette.Answer[i % 4].Darken(0.15f));
                t.rectTransform.Stretch(0, 0, 0, 8);
                _codeTiles.Add(tile);
                _codeLetters.Add(t);
                tile.localScale = Vector3.zero;
                Fx.ScaleTo(tile, 1f, 0.45f, Ease.OutBack, 0.05f * i);
                tile.localRotation = Quaternion.Euler(0, 0, Random.Range(-4f, 4f));
            }
        }

        void Update()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < _codeTiles.Count; i++)
            {
                var tile = _codeTiles[i];
                if (Fx.IsBusy(tile)) continue;
                tile.anchoredPosition = new Vector2(tile.anchoredPosition.x, Mathf.Sin(t * 2.2f - i * 0.6f) * 6f);
            }
            foreach (var s in _slots)
                if (s.waiting.gameObject.activeSelf)
                    s.waiting.alpha = 0.25f + 0.2f * (0.5f + 0.5f * Mathf.Sin(t * 2.6f));

            if (_guestPanel.gameObject.activeSelf)
                _waitLabel.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * 3f) * 0.015f);
        }

        void CopyCode()
        {
            GUIUtility.systemCopyBuffer = Net.I.Code;
            App.Toast("Room code copied!");
            foreach (var tile in _codeTiles) Fx.Pop(tile, 1.15f, 0.25f);
        }

        void StepRounds(int d)
        {
            if (_state == null) return;
            int r = Mathf.Clamp(_state.rounds + d, 5, 30);
            Net.I.Send(new Cmd { t = "rounds", rounds = r });
            Fx.Pop(_roundsLabel.rectTransform, 1.3f, 0.25f);
            Sfx.Play(Sfx.Id.Blip, 0.6f, 0.8f + r / 30f);
        }

        void ToggleGroup(string g)
        {
            if (_state == null) return;
            var groups = new List<string>(_state.groups);
            if (g == "ALL") groups.Clear();
            else if (groups.Contains(g)) groups.Remove(g);
            else groups.Add(g);
            if (groups.Count == QuestionBank.Groups.Length) groups.Clear();
            Net.I.Send(new Cmd { t = "groups", groups = groups });
            Fx.Pop(_chips[g].transform, 1.12f, 0.2f);
        }

        public override bool OnBack()
        {
            App.Settings.Open();
            return true;
        }
    }
}
