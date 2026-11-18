using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>Pick a name, color and face; then host a room or enter a friend's code.</summary>
    public class ProfileScreen : UIScreen
    {
        public enum ModeKind { Host, Join }
        public ModeKind Mode;

        Profile _profile;
        Avatar _preview;
        RectTransform _previewRt, _codeRow, _card;
        TMP_InputField _name, _code;
        RectTransform _nameRt, _codeRt;
        TextMeshProUGUI _title, _faceLabel;
        JuicyButton _go;
        readonly List<JuicyButton> _swatches = new();
        bool _busy;

        protected override void Build()
        {
            _title = UIKit.Text(Root, "WHO ARE YOU?", 110, Palette.Lemon);
            _title.rectTransform.Place(0.5f, 1f, new Vector2(0, -120), new Vector2(1400, 150));
            UIKit.Outlined(_title, 0.26f);

            // left: the avatar on a pedestal
            var pedestal = UIKit.Rect("Pedestal", Root);
            pedestal.Place(0.5f, 0.5f, new Vector2(-470, -20), new Vector2(520, 600));
            var pf = UIKit.Card(pedestal, Palette.InkSoft);
            pf.transform.parent.GetComponent<RectTransform>().Stretch();
            _preview = Avatar.Create(pf.transform, 300, 0, 0, "Preview");
            _previewRt = _preview.GetComponent<RectTransform>();
            _previewRt.Place(0.5f, 0.5f, new Vector2(0, 40), new Vector2(300, 300));
            var pk = _preview.gameObject.AddComponent<UnityEngine.UI.Image>();
            pk.color = Palette.Clear;
            _preview.gameObject.AddComponent<Poke>().avatar = _preview;

            var prev = Widgets.CircleButton(pf.transform, Palette.Tangerine, 90, () => CycleFace(-1), "<");
            prev.GetComponent<RectTransform>().Place(0.5f, 0f, new Vector2(-150, 90), new Vector2(90, 90));
            var next = Widgets.CircleButton(pf.transform, Palette.Tangerine, 90, () => CycleFace(1), ">");
            next.GetComponent<RectTransform>().Place(0.5f, 0f, new Vector2(150, 90), new Vector2(90, 90));
            _faceLabel = UIKit.Text(pf.transform, "NO HAT", 34, Palette.Cream);
            _faceLabel.enableAutoSizing = true;
            _faceLabel.fontSizeMin = 18;
            _faceLabel.fontSizeMax = 34;
            _faceLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _faceLabel.rectTransform.Place(0.5f, 0f, new Vector2(0, 90), new Vector2(200, 60));

            // right: the form
            _card = UIKit.Rect("Form", Root);
            _card.Place(0.5f, 0.5f, new Vector2(330, -20), new Vector2(900, 600));
            var f = UIKit.Card(_card, Palette.Cream);
            f.transform.parent.GetComponent<RectTransform>().Stretch();

            Label(f.transform, "NAME", 230);
            _name = Widgets.Input(f.transform, "type your name…", 48, 12, out _nameRt);
            _nameRt.Place(0.5f, 0.5f, new Vector2(0, 160), new Vector2(780, 96));
            _name.onValueChanged.AddListener(v =>
            {
                _profile.name = v;
                Sfx.Play(Sfx.Id.Click, 0.4f, 1.6f, 0.2f);
                Fx.Pop(_previewRt, 1.04f, 0.1f);
            });

            Label(f.transform, "COLOR", 70);
            var swatchRow = UIKit.Rect("Swatches", f.transform);
            swatchRow.Place(0.5f, 0.5f, new Vector2(0, 0), new Vector2(800, 100));
            for (int i = 0; i < Palette.Players.Length; i++)
            {
                int idx = i;
                var s = Widgets.CircleButton(swatchRow, Palette.PlayerColor(i), 76, () => PickColor(idx));
                s.GetComponent<RectTransform>().Place(0.5f, 0.5f, new Vector2((i - 3.5f) * 96f, 0), new Vector2(76, 76));
                _swatches.Add(s);
            }

            _codeRow = UIKit.Rect("CodeRow", f.transform);
            _codeRow.Place(0.5f, 0.5f, new Vector2(0, -130), new Vector2(900, 200));
            Label(_codeRow, "ROOM CODE", 50);
            _code = Widgets.Input(_codeRow, "ABC123", 56, 8, out _codeRt);
            _codeRt.Place(0.5f, 0.5f, new Vector2(0, -20), new Vector2(780, 100));
            _code.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
            _code.onValueChanged.AddListener(v =>
            {
                string up = v.ToUpperInvariant();
                if (up != v) _code.SetTextWithoutNotify(up);
                Sfx.Play(Sfx.Id.Click, 0.4f, 1.3f, 0.2f);
            });
            _code.onSubmit.AddListener(_ => Go());
            _name.onSubmit.AddListener(_ => { if (Mode == ModeKind.Host) Go(); else _code.ActivateInputField(); });

            var back = UIKit.Button(Root, "BACK", Palette.InkSoft, () => App.Show(App.Title), 40);
            back.GetComponent<RectTransform>().Place(0.5f, 0f, new Vector2(-470, 110), new Vector2(300, 100));
            _go = UIKit.Button(Root, "LET'S PARTY!", Palette.Tangerine, Go, 54);
            _go.GetComponent<RectTransform>().Place(0.5f, 0f, new Vector2(330, 110), new Vector2(620, 120));
        }

        static void Label(Transform parent, string text, float y)
        {
            var t = UIKit.Text(parent, text, 36, Palette.InkSoft, true, TextAlignmentOptions.MidlineLeft);
            t.rectTransform.Place(0.5f, 0.5f, new Vector2(0, y), new Vector2(780, 50));
        }

        public override void OnShow()
        {
            _busy = false;
            _profile = Profile.Load();
            _name.SetTextWithoutNotify(_profile.name);
            bool join = Mode == ModeKind.Join;
            _title.text = join ? "JOIN A ROOM" : "HOST A ROOM";
            _codeRow.gameObject.SetActive(join);
            _go.SetLabel(join ? "JOIN!" : "LET'S PARTY!");
            _go.SetColor(join ? Palette.Sky : Palette.Tangerine);
            _go.Label.color = join ? Palette.Ink : Palette.Cream;
            _go.Interactable = true;
            ApplyLook(false);

            _card.localScale = Vector3.one * 0.85f;
            Fx.ScaleTo(_card, 1f, 0.4f, Ease.OutBack);
            _previewRt.localScale = Vector3.zero;
            Fx.ScaleTo(_previewRt, 1f, 0.5f, Ease.OutElastic, 0.1f);
            _title.rectTransform.localScale = Vector3.one * 1.4f;
            Fx.ScaleTo(_title.rectTransform, 1f, 0.35f, Ease.OutBack);

            if (string.IsNullOrEmpty(_profile.name)) _name.ActivateInputField();
            else if (join) _code.ActivateInputField();
        }

        void CycleFace(int dir)
        {
            _profile.face = (_profile.face + dir + Avatar.FaceCount) % Avatar.FaceCount;
            ApplyLook(true);
        }

        void PickColor(int i)
        {
            _profile.color = i;
            ApplyLook(true);
        }

        void ApplyLook(bool juice)
        {
            _preview.Set(_profile.color, _profile.face);
            string locked = Career.LockReason(_profile.face);
            _faceLabel.text = locked != null ? $"LOCKED: {locked}"
                : Hats.Names[((_profile.face % Hats.Count) + Hats.Count) % Hats.Count].ToUpperInvariant();
            _faceLabel.color = locked != null ? Palette.Lemon : Palette.Cream;
            for (int i = 0; i < _swatches.Count; i++)
            {
                var rt = _swatches[i].GetComponent<RectTransform>();
                Fx.ScaleTo(rt, i == _profile.color ? 1.22f : 0.9f, 0.25f, Ease.OutBack);
            }
            if (juice)
            {
                _preview.Bounce();
                _preview.SetMood(Avatar.Mood.Happy);
                CancelInvoke(nameof(Calm));
                Invoke(nameof(Calm), 0.7f);
                Sfx.Play(Sfx.Id.Blip, 0.7f, 1f + _profile.color * 0.04f);
            }
        }

        void Calm() => _preview.SetMood(Avatar.Mood.Idle);

        async void Go()
        {
            if (_busy) return;
            _profile.name = _name.text.Trim();
            if (string.IsNullOrEmpty(_profile.name))
            {
                Fx.Shake(_nameRt);
                Sfx.Play(Sfx.Id.Wrong, 0.6f);
                App.Toast("Pick a name first!");
                _name.ActivateInputField();
                return;
            }
            string locked = Career.LockReason(_profile.face);
            if (locked != null)
            {
                Fx.Shake(_previewRt);
                Sfx.Play(Sfx.Id.Wrong, 0.6f);
                App.Toast($"That hat is locked ({locked.ToLowerInvariant()}). Pick another one!");
                return;
            }
            string code = _code.text.Trim();
            if (Mode == ModeKind.Join && code.Length < 4)
            {
                Fx.Shake(_codeRt);
                Sfx.Play(Sfx.Id.Wrong, 0.6f);
                App.Toast("Enter the room code from the host's screen.");
                _code.ActivateInputField();
                return;
            }
            _profile.Save();

            _busy = true;
            _go.Interactable = false;
            _go.SetLabel("CONNECTING…");
            App.ResetPhaseTracking();
            string error = Mode == ModeKind.Host
                ? await Net.I.HostGame(_profile)
                : await Net.I.JoinGame(code, _profile);
            _busy = false;
            if (!this) return;
            if (error != null)
            {
                _go.Interactable = true;
                _go.SetLabel(Mode == ModeKind.Join ? "JOIN!" : "LET'S PARTY!");
                Fx.Shake(_card);
                Sfx.Play(Sfx.Id.Wrong, 0.7f);
                App.Toast(error);
                return;
            }
            // the first state message routes us to the lobby
            if (Net.I.State != null && App.Current == this) App.Show(App.Lobby);
        }

        public override bool OnBack()
        {
            if (_busy) return true;
            App.Show(App.Title);
            return true;
        }
    }
}
