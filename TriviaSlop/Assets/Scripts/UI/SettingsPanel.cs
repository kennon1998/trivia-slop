using TMPro;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>Settings modal: music + sound sliders (bound to the Sfx gain layer), fullscreen, leave.</summary>
    public class SettingsPanel : MonoBehaviour
    {
        App _app;
        RectTransform _card;
        CanvasGroup _group;
        JuicyButton _leave, _fullscreen;
        public bool IsOpen { get; private set; }

        public static SettingsPanel Create(Transform parent, App app)
        {
            var rt = UIKit.Rect("Settings", parent).Stretch();
            var p = rt.gameObject.AddComponent<SettingsPanel>();
            p._app = app;
            p.Build(rt);
            rt.gameObject.SetActive(false);
            return p;
        }

        void Build(RectTransform root)
        {
            _group = root.Group();
            var scrim = UIKit.Img(root, null, Palette.StageDeep.A(0.75f), "Scrim");
            scrim.rectTransform.Stretch();
            scrim.raycastTarget = true;

            _card = UIKit.Rect("Card", root);
            _card.Place(0.5f, 0.5f, Vector2.zero, new Vector2(860, 680));
            var fill = UIKit.Card(_card, Palette.Cream);
            fill.transform.parent.GetComponent<RectTransform>().Stretch();

            var title = UIKit.Text(fill.transform, "SETTINGS", 84, Palette.Tangerine);
            title.rectTransform.Place(0.5f, 1f, new Vector2(0, -80), new Vector2(700, 110));
            UIKit.Outlined(title, 0.22f);

            Row(fill.transform, "MUSIC", 200, Sfx.MusicVolume, v => Sfx.MusicVolume = v);
            Row(fill.transform, "SOUNDS", 80, Sfx.SfxVolume, v =>
            {
                Sfx.SfxVolume = v;
                Sfx.Play(Sfx.Id.Blip, 0.8f);
            });

            _fullscreen = UIKit.Button(fill.transform, FullscreenLabel(), Palette.Sky, ToggleFullscreen, 36, Palette.Ink);
            _fullscreen.GetComponent<RectTransform>().Place(0.5f, 0.5f, new Vector2(-200, -60), new Vector2(360, 90));

            _leave = UIKit.Button(fill.transform, "LEAVE ROOM", Palette.Bubblegum, () =>
            {
                Close();
                _app.LeaveRoom();
            }, 36);
            _leave.GetComponent<RectTransform>().Place(0.5f, 0.5f, new Vector2(200, -60), new Vector2(360, 90));

            var close = UIKit.Button(fill.transform, "BACK TO GAME", Palette.Tangerine, Close, 44);
            close.GetComponent<RectTransform>().Place(0.5f, 0f, new Vector2(0, 100), new Vector2(520, 110));
        }

        void Row(Transform parent, string label, float y, float value, System.Action<float> onChange)
        {
            var t = UIKit.Text(parent, label, 44, Palette.Ink, true, TextAlignmentOptions.MidlineLeft);
            t.rectTransform.Place(0.5f, 0.5f, new Vector2(-250, y), new Vector2(240, 80));
            Widgets.Slider(parent, value, onChange, out var rt);
            rt.Place(0.5f, 0.5f, new Vector2(110, y), new Vector2(480, 70));
        }

        static string FullscreenLabel() => Screen.fullScreen ? "WINDOWED" : "FULLSCREEN";

        void ToggleFullscreen()
        {
            if (Screen.fullScreen) Screen.fullScreenMode = FullScreenMode.Windowed;
            else
            {
                var r = Screen.currentResolution;
                Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
            Fx.Run(UpdateFullscreenLabel());
        }

        System.Collections.IEnumerator UpdateFullscreenLabel()
        {
            yield return null;
            yield return null;
            _fullscreen.SetLabel(FullscreenLabel());
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _leave.gameObject.SetActive(Net.I.InSession);
            _fullscreen.GetComponent<RectTransform>().anchoredPosition = new Vector2(Net.I.InSession ? -200 : 0, -60);
            _fullscreen.SetLabel(FullscreenLabel());
            _group.alpha = 0;
            Fx.Fade(_group, 1f, 0.2f);
            _card.localScale = Vector3.one * 0.7f;
            Fx.ScaleTo(_card, 1f, 0.35f);
            Sfx.Play(Sfx.Id.Whoosh, 0.6f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Fx.Run(CloseRoutine());
        }

        System.Collections.IEnumerator CloseRoutine()
        {
            Fx.ScaleTo(_card, 0.8f, 0.15f, Ease.InCubic);
            yield return Ease.Tween(0.15f, k => _group.alpha = 1f - k, Ease.OutCubic, _group);
            if (!IsOpen) gameObject.SetActive(false);
        }
    }
}
