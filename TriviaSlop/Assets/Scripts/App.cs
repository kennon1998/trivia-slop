using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// Boots the game and owns the shell: one canvas, the stage backdrop, the screen state machine
    /// (Title → Profile → Lobby → Game → Scores → Podium), the settings modal, toasts and the
    /// 0.3 s fade between screens. Screens follow the network phase once in a room.
    /// </summary>
    public class App : MonoBehaviour
    {
        public static App I { get; private set; }

        public RectTransform CanvasRoot { get; private set; }
        public Backdrop Backdrop { get; private set; }
        public UIScreen Current { get; private set; }

        public TitleScreen Title { get; private set; }
        public ProfileScreen Profile { get; private set; }
        public LobbyScreen Lobby { get; private set; }
        public GameScreen Game { get; private set; }
        public ScoreScreen Scores { get; private set; }
        public PodiumScreen Podium { get; private set; }
        public BrawlScreen Brawl { get; private set; }
        public SettingsPanel Settings { get; private set; }

        RectTransform _screens, _overlay;
        CanvasGroup _fade;
        Image _flash;
        RectTransform _toast;
        TextMeshProUGUI _toastText;
        Coroutine _toastRoutine, _switchRoutine;
        Phase _lastPhase = (Phase)(-1);
        int _lastRound = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I) return;
            var go = new GameObject("App");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
            Application.runInBackground = true; // keep the network alive when alt-tabbed

            UIKit.Init();
            Sfx.Init();
            Net.Init();
            QuestionBank.Load();

            var cam = Camera.main;
            if (cam)
            {
                cam.backgroundColor = Palette.Stage;
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            BuildCanvas();
            Net.I.StateChanged += OnState;
            Net.I.Dropped += msg =>
            {
                Toast(msg);
                Show(Title);
            };

            Show(Title, instant: true);
            DevBot.TryStart();
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            CanvasRoot = (RectTransform)go.transform;

            if (!FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            Backdrop = Backdrop.Create(CanvasRoot);
            _screens = UIKit.Rect("Screens", CanvasRoot).Stretch();

            Title = Make<TitleScreen>("Title");
            Profile = Make<ProfileScreen>("Profile");
            Lobby = Make<LobbyScreen>("Lobby");
            Game = Make<GameScreen>("Game");
            Scores = Make<ScoreScreen>("Scores");
            Podium = Make<PodiumScreen>("Podium");
            Brawl = Make<BrawlScreen>("Brawl");

            Confetti.Create(CanvasRoot);

            _overlay = UIKit.Rect("Overlay", CanvasRoot).Stretch();
            Settings = SettingsPanel.Create(_overlay, this);

            _flash = UIKit.Img(_overlay, null, Palette.Tangerine.A(0f), "Flash");
            _flash.rectTransform.Stretch();

            // toast
            _toast = UIKit.Rect("Toast", _overlay);
            _toast.Place(0.5f, 1f, new Vector2(0, 120), new Vector2(900, 90));
            var tf = UIKit.Card(_toast, Palette.Cream, "Body", 5f, 8f);
            tf.transform.parent.GetComponent<RectTransform>().Stretch();
            _toastText = UIKit.Text(tf.transform, "", 34, Palette.Ink, false);
            _toastText.rectTransform.Stretch(24, 24, 6, 10);
            _toastText.enableAutoSizing = true;
            _toastText.fontSizeMin = 18;
            _toastText.fontSizeMax = 34;

            var fade = UIKit.Img(_overlay, null, Palette.StageDeep, "Fade");
            fade.rectTransform.Stretch();
            _fade = fade.rectTransform.Group();
            _fade.alpha = 0f;
            _fade.blocksRaycasts = false;
        }

        T Make<T>(string name) where T : UIScreen
        {
            var rt = UIKit.Rect(name, _screens).Stretch();
            var s = rt.gameObject.AddComponent<T>();
            s.Init(this);
            return s;
        }

        // ---------------- screen switching ----------------

        public void Show(UIScreen next, bool instant = false)
        {
            if (next == Current) return;
            if (_switchRoutine != null) StopCoroutine(_switchRoutine);
            _switchRoutine = StartCoroutine(Switch(next, instant));
        }

        IEnumerator Switch(UIScreen next, bool instant)
        {
            var prev = Current;
            Current = next;
            if (!instant)
            {
                _fade.blocksRaycasts = true;
                yield return Ease.Tween(0.15f, k => _fade.alpha = k, Ease.OutCubic, _fade);
            }
            if (prev)
            {
                prev.OnHide();
                prev.gameObject.SetActive(false);
            }
            next.gameObject.SetActive(true);
            next.OnShow();
            if (Net.I.State != null && Net.I.InSession) next.OnState(Net.I.State, true);
            if (!instant)
            {
                yield return Ease.Tween(0.15f, k => _fade.alpha = 1f - k, Ease.OutCubic, _fade);
            }
            _fade.alpha = 0f;
            _fade.blocksRaycasts = false;
            _switchRoutine = null;
        }

        void OnState(NetState s)
        {
            if (!Net.I.InSession) return;
            UIScreen target = s.phase switch
            {
                Phase.Lobby => Lobby,
                Phase.Scores => Scores,
                Phase.Podium => Podium,
                Phase.Brawl => Brawl,
                _ => Game,
            };
            bool phaseChanged = s.phase != _lastPhase || s.round != _lastRound;
            _lastPhase = s.phase;
            _lastRound = s.round;
            if (target != Current) Show(target); // Switch() delivers the state to the new screen
            else Current.OnState(s, phaseChanged);
        }

        public void ResetPhaseTracking()
        {
            _lastPhase = (Phase)(-1);
            _lastRound = -1;
        }

        // ---------------- overlays ----------------

        public void Toast(string message, float seconds = 2.8f)
        {
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(message, seconds));
        }

        IEnumerator ToastRoutine(string message, float seconds)
        {
            _toastText.text = message;
            _toast.SetAsLastSibling();
            _fade.transform.SetAsLastSibling();
            Sfx.Play(Sfx.Id.Blip, 0.6f, 0.8f);
            yield return Ease.Tween(0.35f, k => _toast.anchoredPosition = new Vector2(0, Mathf.LerpUnclamped(120, -80, k)), Ease.OutBack, _toast);
            yield return new WaitForSecondsRealtime(seconds);
            yield return Ease.Tween(0.25f, k => _toast.anchoredPosition = new Vector2(0, Mathf.Lerp(-80, 120, k)), Ease.InCubic, _toast);
        }

        /// <summary>Fullscreen accent flash (milestones).</summary>
        public void Flash(Color c, float alpha = 0.6f, float time = 0.12f)
        {
            Fx.Play(_flash, "flash", Ease.Tween(time, k => _flash.color = c.A(alpha * (1f - k)), Ease.OutCubic, _flash));
        }

        public async void LeaveRoom()
        {
            await Net.I.Leave();
            ResetPhaseTracking();
            Show(Title);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (Settings.IsOpen) Settings.Close();
                else if (Current && Current.OnBack()) { }
                else Settings.Open();
            }
        }
    }
}
