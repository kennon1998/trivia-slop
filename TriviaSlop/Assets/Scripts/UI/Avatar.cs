using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// A bouncy blob character built from primitives: body circle in the player's color, two eyes
    /// that blink and look around, a mouth that reacts to moods, and an optional topper.
    /// Nothing is statuary: it breathes (sine squash) and blinks on its own.
    /// </summary>
    public class Avatar : MonoBehaviour
    {
        public const int FaceCount = 8;
        /// <summary>Correct answers in a row that set a player on fire.</summary>
        public const int FireAt = 3;
        /// <summary>Misses in a row that make a player cry.</summary>
        public const int CryAt = 3;
        public enum Mood { Idle, Happy, Sad, Thinking, Shocked }

        RectTransform _root, _body, _eyeL, _eyeR, _pupilL, _pupilR, _mouth, _topper;
        Image _bodyImg, _mouthImg, _topperImg;
        Mood _mood = Mood.Idle;
        float _phase, _nextBlink, _blinkT = -1, _lookT;
        Vector2 _look, _lookTarget;
        int _face;
        AvatarFire _fire;
        AvatarTears _tears;
        RectTransform _browL, _browR;
        bool _crying, _burning;
        float _eyeOpen = 1f;

        public float Size { get; private set; }
        public bool Breathing = true;

        public static Avatar Create(Transform parent, float size, int color, int face, string name = "Avatar")
        {
            var rt = UIKit.Rect(name, parent);
            rt.sizeDelta = new Vector2(size, size);
            var a = rt.gameObject.AddComponent<Avatar>();
            a.Build(size);
            a.Set(color, face);
            return a;
        }

        void Build(float size)
        {
            Size = size;
            _root = (RectTransform)transform;
            _phase = Random.value * 10f;
            _nextBlink = Time.unscaledTime + Random.Range(1f, 4f);

            // the body pivots at its feet so breathing squashes from the ground up
            _body = UIKit.Rect("Body", _root);
            _body.anchorMin = _body.anchorMax = new Vector2(0.5f, 0f);
            _body.pivot = new Vector2(0.5f, 0f);
            _body.sizeDelta = new Vector2(size, size);
            _body.anchoredPosition = Vector2.zero;

            var shadow = UIKit.Img(_root, UIKit.Soft, Palette.Ink.A(0.5f), "GroundShadow");
            shadow.rectTransform.anchorMin = shadow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            shadow.rectTransform.sizeDelta = new Vector2(size * 0.9f, size * 0.22f);
            shadow.rectTransform.anchoredPosition = new Vector2(0, size * 0.02f);
            shadow.transform.SetAsFirstSibling();

            _topper = UIKit.Rect("Topper", _body);
            _topperImg = _topper.gameObject.AddComponent<Image>();
            _topperImg.raycastTarget = false;

            var outline = UIKit.Img(_body, UIKit.Circle, Palette.Ink, "Outline");
            outline.rectTransform.Stretch();
            _bodyImg = UIKit.Img(_body, UIKit.Circle, Palette.White, "Fill");
            _bodyImg.rectTransform.Stretch(size * 0.05f, size * 0.05f, size * 0.05f, size * 0.05f);
            var shine = UIKit.Img(_bodyImg.transform, UIKit.Soft, Palette.White.A(0.35f), "Shine");
            shine.rectTransform.Place(0.32f, 0.72f, Vector2.zero, new Vector2(size * 0.35f, size * 0.25f));

            float eye = size * 0.24f;
            _eyeL = MakeEye("EyeL", new Vector2(-size * 0.17f, size * 0.08f), eye, out _pupilL);
            _eyeR = MakeEye("EyeR", new Vector2(size * 0.17f, size * 0.08f), eye, out _pupilR);

            _mouth = UIKit.Rect("Mouth", _bodyImg.transform);
            _mouth.anchorMin = _mouth.anchorMax = new Vector2(0.5f, 0.5f);
            _mouth.anchoredPosition = new Vector2(0, -size * 0.17f);
            _mouthImg = _mouth.gameObject.AddComponent<Image>();
            _mouthImg.color = Palette.Ink;
            _mouthImg.raycastTarget = false;

            _browL = MakeBrow("BrowL", new Vector2(-size * 0.17f, size * 0.27f), 20f);
            _browR = MakeBrow("BrowR", new Vector2(size * 0.17f, size * 0.27f), -20f);
        }

        RectTransform MakeBrow(string name, Vector2 pos, float angle)
        {
            var img = UIKit.Img(_bodyImg.transform, UIKit.Rounded, Palette.Ink, name);
            img.type = Image.Type.Simple;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(Size * 0.2f, Size * 0.05f);
            rt.localRotation = Quaternion.Euler(0, 0, angle);
            rt.gameObject.SetActive(false);
            return rt;
        }

        /// <summary>
        /// Shows streak effects: on fire at FireAt+ correct answers in a row, crying at CryAt+ misses.
        /// </summary>
        public void SetStreaks(int streak, int misses)
        {
            bool burn = streak >= FireAt, cry = misses >= CryAt;
            if (burn || _fire)
            {
                if (!_fire) _fire = AvatarFire.Create(_body, Size);
                _fire.Set(burn, streak);
            }
            if (cry || _tears)
            {
                if (!_tears) _tears = AvatarTears.Create((RectTransform)_bodyImg.transform, Size, _eyeL.anchoredPosition, _eyeR.anchoredPosition);
                _tears.Set(cry);
            }
            bool changed = burn != _burning || cry != _crying;
            if (burn && !_burning) Fx.Pop(_body, 1.15f, 0.3f);
            _burning = burn;
            _crying = cry;
            _browL.gameObject.SetActive(cry);
            _browR.gameObject.SetActive(cry);
            _eyeOpen = cry ? 0.6f : 1f;
            if (changed) SetMood(_mood);
        }

        public bool OnFire => _burning;
        public bool Crying => _crying;

        RectTransform MakeEye(string name, Vector2 pos, float d, out RectTransform pupil)
        {
            var white = UIKit.Img(_bodyImg.transform, UIKit.Circle, Palette.Cream, name);
            var rt = white.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(d, d);
            var p = UIKit.Img(rt, UIKit.Circle, Palette.Ink, "Pupil");
            pupil = p.rectTransform;
            pupil.anchorMin = pupil.anchorMax = new Vector2(0.5f, 0.5f);
            pupil.sizeDelta = new Vector2(d * 0.5f, d * 0.5f);
            var glint = UIKit.Img(pupil, UIKit.Circle, Palette.Cream, "Glint");
            glint.rectTransform.Place(0.68f, 0.68f, Vector2.zero, new Vector2(d * 0.16f, d * 0.16f));
            return rt;
        }

        public void Set(int color, int face)
        {
            _bodyImg.color = Palette.PlayerColor(color);
            _face = ((face % FaceCount) + FaceCount) % FaceCount;
            ApplyFace();
        }

        /// <summary>Face variants: eye size and topper shape.</summary>
        void ApplyFace()
        {
            float s = Size;
            float eyeScale = (_face % 3) switch { 0 => 1f, 1 => 1.25f, _ => 0.8f };
            _eyeL.localScale = _eyeR.localScale = Vector3.one * eyeScale;

            _topper.gameObject.SetActive(true);
            _topper.anchorMin = _topper.anchorMax = new Vector2(0.5f, 1f);
            _topper.localRotation = Quaternion.identity;
            switch (_face % 4)
            {
                case 0: // antenna bobble
                    _topperImg.sprite = UIKit.Circle;
                    _topper.sizeDelta = new Vector2(s * 0.2f, s * 0.2f);
                    _topper.anchoredPosition = new Vector2(0, s * 0.03f);
                    _topperImg.color = Palette.Lemon;
                    break;
                case 1: // tuft
                    _topperImg.sprite = UIKit.Rounded;
                    _topperImg.type = Image.Type.Sliced;
                    _topper.sizeDelta = new Vector2(s * 0.14f, s * 0.3f);
                    _topper.anchoredPosition = new Vector2(s * 0.05f, s * 0.04f);
                    _topper.localRotation = Quaternion.Euler(0, 0, -18f);
                    _topperImg.color = Palette.Ink;
                    break;
                case 2: // bow
                    _topperImg.sprite = UIKit.Rounded;
                    _topperImg.type = Image.Type.Sliced;
                    _topper.sizeDelta = new Vector2(s * 0.42f, s * 0.16f);
                    _topper.anchoredPosition = new Vector2(s * 0.18f, -s * 0.06f);
                    _topper.localRotation = Quaternion.Euler(0, 0, 20f);
                    _topperImg.color = Palette.Bubblegum.Lighten(0.2f);
                    break;
                default:
                    _topper.gameObject.SetActive(false);
                    break;
            }
            _topper.SetAsFirstSibling();
            SetMood(_mood);
        }

        public void SetMood(Mood m)
        {
            _mood = m;
            float s = Size;
            // streak moods win over the neutral face
            if (m == Mood.Idle && _crying) m = Mood.Sad;
            else if (m == Mood.Idle && _burning) m = Mood.Happy;
            switch (m)
            {
                case Mood.Happy: // big open grin
                    _mouthImg.sprite = UIKit.Semi;
                    _mouthImg.type = Image.Type.Simple;
                    _mouth.sizeDelta = new Vector2(s * 0.36f, s * 0.18f);
                    _mouth.localRotation = Quaternion.identity;
                    break;
                case Mood.Sad: // flipped semicircle = frown
                    _mouthImg.sprite = UIKit.Semi;
                    _mouthImg.type = Image.Type.Simple;
                    _mouth.sizeDelta = new Vector2(s * 0.24f, s * 0.1f);
                    _mouth.localRotation = Quaternion.Euler(0, 0, 180f);
                    break;
                case Mood.Shocked:
                    _mouthImg.sprite = UIKit.Circle;
                    _mouthImg.type = Image.Type.Simple;
                    _mouth.sizeDelta = new Vector2(s * 0.14f, s * 0.18f);
                    _mouth.localRotation = Quaternion.identity;
                    break;
                case Mood.Thinking:
                    _mouthImg.sprite = UIKit.Rounded;
                    _mouthImg.type = Image.Type.Sliced;
                    _mouth.sizeDelta = new Vector2(s * 0.16f, s * 0.05f);
                    _mouth.localRotation = Quaternion.Euler(0, 0, -8f);
                    break;
                default: // small smile
                    _mouthImg.sprite = UIKit.Semi;
                    _mouthImg.type = Image.Type.Simple;
                    _mouth.sizeDelta = new Vector2(s * 0.22f, s * 0.1f);
                    _mouth.localRotation = Quaternion.identity;
                    break;
            }
        }

        public void Bounce() => Fx.Hop(_body, Size * 0.35f, 0.4f);

        void Update()
        {
            float t = Time.unscaledTime;
            if (Breathing)
            {
                float b = Mathf.Sin((t + _phase) * Mathf.PI); // ~2 s period
                if (_crying)
                {
                    // sobbing: two quick hiccups every 1.3 s
                    float c = Mathf.Repeat(t + _phase, 1.3f);
                    b = c < 0.36f ? Mathf.Abs(Mathf.Sin(c / 0.18f * Mathf.PI)) * 2.2f : 0f;
                }
                if (!Fx.IsBusy(_body)) _body.localScale = new Vector3(1f - b * 0.03f, 1f + b * 0.03f, 1f);
            }

            // blink
            if (_blinkT < 0 && t >= _nextBlink) _blinkT = 0;
            if (_blinkT >= 0)
            {
                _blinkT += Time.unscaledDeltaTime;
                float k = _blinkT / 0.14f;
                float y = k < 0.5f ? 1f - k * 2f : (k - 0.5f) * 2f;
                y = Mathf.Max(0.08f, Mathf.Clamp01(y)) * _eyeOpen;
                _eyeL.localScale = new Vector3(_eyeL.localScale.x, _eyeL.localScale.x * y, 1);
                _eyeR.localScale = new Vector3(_eyeR.localScale.x, _eyeR.localScale.x * y, 1);
                if (k >= 1f)
                {
                    _blinkT = -1;
                    _nextBlink = t + Random.Range(2f, 5f);
                    _eyeL.localScale = new Vector3(_eyeL.localScale.x, _eyeL.localScale.x * _eyeOpen, 1);
                    _eyeR.localScale = new Vector3(_eyeR.localScale.x, _eyeR.localScale.x * _eyeOpen, 1);
                }
            }
            else
            {
                float want = _eyeL.localScale.x * _eyeOpen;
                float y = Mathf.MoveTowards(_eyeL.localScale.y, want, Time.unscaledDeltaTime * 4f);
                _eyeL.localScale = new Vector3(_eyeL.localScale.x, y, 1);
                _eyeR.localScale = new Vector3(_eyeR.localScale.x, y, 1);
            }

            // look around
            if (t >= _lookT)
            {
                _lookT = t + Random.Range(1f, 3f);
                _lookTarget = _crying ? new Vector2(Random.Range(-0.3f, 0.3f), -0.8f)
                    : _mood == Mood.Thinking ? new Vector2(0.6f, 0.7f) : Random.insideUnitCircle * 0.8f;
            }
            _look = Vector2.Lerp(_look, _lookTarget, Time.unscaledDeltaTime * 8f);
            var off = _look * (Size * 0.05f);
            _pupilL.anchoredPosition = off;
            _pupilR.anchoredPosition = off;

            if (_topper.gameObject.activeSelf && _face % 4 == 0)
                _topper.anchoredPosition = new Vector2(Mathf.Sin((t + _phase) * 3f) * Size * 0.03f, Size * 0.03f);
        }
    }
}

