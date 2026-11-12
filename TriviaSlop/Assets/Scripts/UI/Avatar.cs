using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// The Trivia Slop character (see Design/reference/character-model.png): a glossy round body with a
    /// shaded underside, arched brows, big outlined eyes, an open smile with a tongue, ball hands on
    /// stubby arms and two round feet, all in thick navy ink. Built from procedural sprites so it
    /// recolors per player and animates freely.
    ///
    /// Alive at all times: breathes (head squashes over planted feet), blinks, looks around and sways
    /// its arms. Moods change the brows, eyes, mouth and arm pose. Streaks add fire or tears, and the
    /// host / leader / winner wears a crown on its head.
    ///
    /// Layout inside the avatar rect (size S): head diameter D = 0.8 S, centered at 0.56 S;
    /// feet at the bottom; hands reach slightly past the rect sides.
    /// </summary>
    public class Avatar : MonoBehaviour
    {
        /// <summary>Number of looks; a look is the hat the character wears (see Hats).</summary>
        public static int FaceCount => Hats.Count;
        /// <summary>Correct answers in a row that set a player on fire.</summary>
        public const int FireAt = 3;
        /// <summary>Misses in a row that make a player cry.</summary>
        public const int CryAt = 3;

        public enum Mood { Idle, Happy, Sad, Thinking, Shocked, Blank, SmallSmile, Grin, Angry }

        class Arm
        {
            public RectTransform pivot;   // shoulder
            public float side;            // -1 left, +1 right
            public float angle;           // current, degrees out from hanging straight down
            public float phase;
        }

        RectTransform _root, _body, _torso, _faceRoot, _eyeL, _eyeR, _pupilL, _pupilR, _mouth, _tongue, _hat;
        RectTransform _browL, _browR, _happyL, _happyR, _crown;
        Image _fill, _shade, _mouthImg, _handL, _handR, _footL, _footR, _armImgL, _armImgR;
        Arm _armL, _armR;
        Mood _mood = Mood.Idle;
        float _phase, _nextBlink, _blinkT = -1, _lookT, _eyeOpen = 1f, _eyeScale = 1f, _hatRot;
        Vector2 _look, _lookTarget;
        int _faceIdx, _waveSide;
        AvatarFire _fire;
        AvatarTears _tears;
        bool _crying, _burning, _crowned, _streakFace;
        int _streak, _misses;
        Color _color;

        public float Size { get; private set; }
        public float Head => Size * 0.8f;
        public bool Breathing = true;
        public bool OnFire => _burning;
        public bool Crying => _crying;

        public static Avatar Create(Transform parent, float size, int color, int face, string name = "Avatar")
        {
            var rt = UIKit.Rect(name, parent);
            rt.sizeDelta = new Vector2(size, size);
            var a = rt.gameObject.AddComponent<Avatar>();
            a.Build(size);
            a.Set(color, face);
            return a;
        }

        // ------------------------------------------------------------------ build

        float InkW => Mathf.Max(2f, Head * 0.045f);

        void Build(float size)
        {
            Size = size;
            float D = Head;
            _root = (RectTransform)transform;
            _phase = Random.value * 10f;
            _nextBlink = Time.unscaledTime + Random.Range(1f, 4f);

            var shadow = UIKit.Img(_root, UIKit.Soft, Palette.Ink.A(0.4f), "GroundShadow");
            shadow.rectTransform.anchorMin = shadow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            shadow.rectTransform.sizeDelta = new Vector2(size * 0.95f, size * 0.2f);
            shadow.rectTransform.anchoredPosition = new Vector2(0, size * 0.03f);

            // the rig hops as one piece; it pivots at the feet
            _body = UIKit.Rect("Body", _root);
            _body.anchorMin = _body.anchorMax = new Vector2(0.5f, 0f);
            _body.pivot = new Vector2(0.5f, 0f);
            _body.sizeDelta = new Vector2(size, size);

            // feet (planted; drawn behind the head)
            _footL = Limb(_body, "FootL", new Vector2(-D * 0.2f, size * 0.105f), D * 0.26f, out _);
            _footR = Limb(_body, "FootR", new Vector2(D * 0.2f, size * 0.105f), D * 0.26f, out _);

            // torso = head container; breathing squashes it from its bottom over the feet
            _torso = UIKit.Rect("Torso", _body);
            _torso.anchorMin = _torso.anchorMax = new Vector2(0.5f, 0f);
            _torso.pivot = new Vector2(0.5f, 0f);
            _torso.sizeDelta = new Vector2(D, D);
            _torso.anchoredPosition = new Vector2(0, size * 0.56f - D * 0.5f);

            _armL = MakeArm(-1, out _armImgL, out _handL);
            _armR = MakeArm(1, out _armImgR, out _handR);

            var outline = UIKit.Img(_torso, UIKit.Circle, Palette.Ink, "Outline");
            outline.rectTransform.Stretch(-InkW, -InkW, -InkW, -InkW);
            _fill = UIKit.Img(_torso, UIKit.Circle, Palette.White, "Fill");
            _fill.rectTransform.Stretch();
            _shade = UIKit.Img(_torso, UIKit.ShadeMoon, Palette.White, "Shade");
            _shade.rectTransform.Stretch();
            var gloss = UIKit.Img(_torso, UIKit.Arc, Palette.White.A(0.75f), "Gloss");
            // sized so the arc's curvature follows the rim (arc radius = 0.81 x width), rotated toward top-left
            gloss.rectTransform.Place(0.5f, 0.5f, new Vector2(-D * 0.225f, D * 0.268f), new Vector2(D * 0.54f, D * 0.34f));
            gloss.rectTransform.localRotation = Quaternion.Euler(0, 0, 40f);
            var dot = UIKit.Img(_torso, UIKit.Circle, Palette.White.A(0.75f), "GlossDot");
            dot.rectTransform.Place(0.5f, 0.5f, new Vector2(-D * 0.37f, D * 0.05f), new Vector2(D * 0.055f, D * 0.055f));

            _faceRoot = UIKit.Rect("Face", _torso).Stretch();

            float eye = D * 0.3f;
            _eyeL = MakeEye("EyeL", new Vector2(-D * 0.165f, D * 0.08f), eye, out _pupilL);
            _eyeR = MakeEye("EyeR", new Vector2(D * 0.165f, D * 0.08f), eye, out _pupilR);
            _happyL = MakeArcPiece("HappyEyeL", new Vector2(-D * 0.165f, D * 0.04f), new Vector2(D * 0.24f, D * 0.15f));
            _happyR = MakeArcPiece("HappyEyeR", new Vector2(D * 0.165f, D * 0.04f), new Vector2(D * 0.24f, D * 0.15f));
            _browL = MakeArcPiece("BrowL", new Vector2(-D * 0.17f, D * 0.3f), new Vector2(D * 0.2f, D * 0.125f));
            _browR = MakeArcPiece("BrowR", new Vector2(D * 0.17f, D * 0.3f), new Vector2(D * 0.2f, D * 0.125f));

            // open mouth: a D shape that masks a pink tongue
            _mouth = UIKit.Rect("Mouth", _faceRoot);
            _mouth.anchorMin = _mouth.anchorMax = new Vector2(0.5f, 0.5f);
            _mouth.anchoredPosition = new Vector2(0, -D * 0.17f);
            _mouthImg = _mouth.gameObject.AddComponent<Image>();
            _mouthImg.color = Palette.Ink;
            _mouthImg.raycastTarget = false;
            _mouth.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var tongue = UIKit.Img(_mouth, UIKit.Circle, Palette.Bubblegum.Lighten(0.12f), "Tongue");
            _tongue = tongue.rectTransform;
            _tongue.anchorMin = _tongue.anchorMax = new Vector2(0.5f, 0f);
            _tongue.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>Hand or foot: an ink-outlined ball with a little gloss.</summary>
        Image Limb(Transform parent, string name, Vector2 pos, float d, out RectTransform rt)
        {
            rt = UIKit.Rect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(d, d);
            rt.anchoredPosition = pos;
            var o = UIKit.Img(rt, UIKit.Circle, Palette.Ink, "Outline");
            o.rectTransform.Stretch(-InkW, -InkW, -InkW, -InkW);
            var f = UIKit.Img(rt, UIKit.Circle, Palette.White, "Fill");
            f.rectTransform.Stretch();
            var g = UIKit.Img(f.transform, UIKit.Circle, Palette.White.A(0.55f), "Gloss");
            g.rectTransform.Place(0.33f, 0.68f, Vector2.zero, new Vector2(d * 0.28f, d * 0.2f));
            return f;
        }

        Arm MakeArm(int side, out Image armImg, out Image hand)
        {
            float D = Head;
            var pivot = UIKit.Rect(side < 0 ? "ArmL" : "ArmR", _torso);
            pivot.anchorMin = pivot.anchorMax = new Vector2(0.5f, 0.5f);
            pivot.anchoredPosition = new Vector2(side * D * 0.3f, -D * 0.06f);
            pivot.sizeDelta = Vector2.zero;
            // stubby arm along local -Y, hand at the end
            float len = D * 0.42f, w = D * 0.13f;
            var armOutline = UIKit.Img(pivot, UIKit.Rounded, Palette.Ink, "ArmOutline");
            armOutline.type = Image.Type.Simple;
            armOutline.rectTransform.pivot = new Vector2(0.5f, 1f);
            armOutline.rectTransform.sizeDelta = new Vector2(w + InkW * 2, len);
            armImg = UIKit.Img(pivot, UIKit.Rounded, Palette.White, "Arm");
            armImg.type = Image.Type.Simple;
            armImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            armImg.rectTransform.sizeDelta = new Vector2(w, len - InkW);
            hand = Limb(pivot, "Hand", Vector2.zero, D * 0.25f, out var handRt);
            handRt.anchorMin = handRt.anchorMax = new Vector2(0.5f, 0.5f);
            handRt.anchoredPosition = new Vector2(0, -len);
            return new Arm { pivot = pivot, side = side, angle = 55f, phase = Random.value * 6f };
        }

        RectTransform MakeEye(string name, Vector2 pos, float d, out RectTransform pupil)
        {
            var rt = UIKit.Rect(name, _faceRoot);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(d * 0.88f, d);
            var ink = UIKit.Img(rt, UIKit.Circle, Palette.Ink, "Outline");
            ink.rectTransform.Stretch(-InkW * 0.6f, -InkW * 0.6f, -InkW * 0.6f, -InkW * 0.6f);
            var white = UIKit.Img(rt, UIKit.Circle, Palette.White, "White");
            white.rectTransform.Stretch();
            var p = UIKit.Img(rt, UIKit.Circle, Palette.Ink, "Pupil");
            pupil = p.rectTransform;
            pupil.anchorMin = pupil.anchorMax = new Vector2(0.5f, 0.5f);
            pupil.sizeDelta = new Vector2(d * 0.56f, d * 0.6f);
            var glint = UIKit.Img(pupil, UIKit.Circle, Palette.White, "Glint");
            glint.rectTransform.Place(0.62f, 0.7f, Vector2.zero, new Vector2(d * 0.2f, d * 0.2f));
            return rt;
        }

        RectTransform MakeArcPiece(string name, Vector2 pos, Vector2 size)
        {
            var img = UIKit.Img(_faceRoot, UIKit.Arc, Palette.Ink, name);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        // ------------------------------------------------------------------ look

        public void Set(int color, int face)
        {
            _color = Palette.PlayerColor(color);
            foreach (var img in new[] { _fill, _handL, _handR, _footL, _footR, _armImgL, _armImgR }) img.color = _color;
            _shade.color = _color.Shade(0.14f);
            _faceIdx = ((face % FaceCount) + FaceCount) % FaceCount;
            ApplyFace();
        }

        /// <summary>The look: which hat the character wears.</summary>
        void ApplyFace()
        {
            if (_hat) Destroy(_hat.gameObject);
            _hat = Hats.Build(_torso, _faceIdx, Head);
            if (_hat)
            {
                _hatRot = _hat.localEulerAngles.z;
                if (_crown) _crown.SetAsLastSibling(); // the crown always sits on top
            }
            UpdateTopper();
            SetMood(_mood);
        }

        void UpdateTopper()
        {
            if (_hat) _hat.gameObject.SetActive(!_crowned); // the crown replaces the hat while worn
        }

        /// <summary>
        /// Sets the face. Idle means "show my streak": once SetStreaks has been called (in a game)
        /// the resting face follows the run of answers:
        ///   no streak → blank · 1 right → small smile · 2 right → big smile · 3+ right → on fire, grinning
        ///   1 wrong → frown · 2 wrong → angry frown · 3+ wrong → crying
        /// Outside a game (menus, lobby) Idle is the model's open smile.
        /// </summary>
        public void SetMood(Mood m)
        {
            _mood = m;
            if (m == Mood.Idle) m = RestFace();
            float D = Head;

            bool happyEyes = m == Mood.Happy && !_crying;
            _eyeL.gameObject.SetActive(!happyEyes);
            _eyeR.gameObject.SetActive(!happyEyes);
            _happyL.gameObject.SetActive(happyEyes);
            _happyR.gameObject.SetActive(happyEyes);

            _mouthImg.type = Image.Type.Simple;
            _mouth.localRotation = Quaternion.identity;
            _tongue.gameObject.SetActive(true);
            switch (m)
            {
                case Mood.Happy: // squinty eyes + big open grin
                case Mood.Grin:  // open eyes + big open grin
                    _mouthImg.sprite = UIKit.Semi;
                    _mouth.sizeDelta = new Vector2(D * 0.42f, D * 0.25f);
                    break;
                case Mood.Sad: // flipped D = frown, no tongue
                    _mouthImg.sprite = UIKit.Semi;
                    _mouth.sizeDelta = new Vector2(D * 0.26f, D * 0.11f);
                    _mouth.localRotation = Quaternion.Euler(0, 0, 180f);
                    _tongue.gameObject.SetActive(false);
                    break;
                case Mood.Angry: // wider, deeper frown
                    _mouthImg.sprite = UIKit.Semi;
                    _mouth.sizeDelta = new Vector2(D * 0.32f, D * 0.14f);
                    _mouth.localRotation = Quaternion.Euler(0, 0, 180f);
                    _tongue.gameObject.SetActive(false);
                    break;
                case Mood.Shocked: // little O
                    _mouthImg.sprite = UIKit.Circle;
                    _mouth.sizeDelta = new Vector2(D * 0.16f, D * 0.21f);
                    break;
                case Mood.Thinking: // flat, slightly crooked
                    _mouthImg.sprite = UIKit.Rounded;
                    _mouth.sizeDelta = new Vector2(D * 0.18f, D * 0.055f);
                    _mouth.localRotation = Quaternion.Euler(0, 0, -8f);
                    _tongue.gameObject.SetActive(false);
                    break;
                case Mood.Blank: // straight line, no expression
                    _mouthImg.sprite = UIKit.Rounded;
                    _mouth.sizeDelta = new Vector2(D * 0.2f, D * 0.05f);
                    _tongue.gameObject.SetActive(false);
                    break;
                case Mood.SmallSmile: // a curved smile line
                    _mouthImg.sprite = UIKit.Arc;
                    _mouth.sizeDelta = new Vector2(D * 0.3f, D * 0.19f);
                    _mouth.localRotation = Quaternion.Euler(0, 0, 180f);
                    _tongue.gameObject.SetActive(false);
                    break;
                default: // the model's open smile
                    _mouthImg.sprite = UIKit.Semi;
                    _mouth.sizeDelta = new Vector2(D * 0.32f, D * 0.18f);
                    break;
            }
            var ms = _mouth.sizeDelta;
            _tongue.sizeDelta = new Vector2(ms.x * 0.72f, ms.x * 0.6f);
            _tongue.anchoredPosition = new Vector2(0, ms.y * 0.12f);

            // brows: arched normally; straight bars for strong feelings
            // (sad / crying: inner ends up; angry: inner ends down into a sharp V)
            bool straight = m == Mood.Sad || m == Mood.Angry || _crying;
            foreach (var brow in new[] { _browL, _browR })
            {
                var img = brow.GetComponent<Image>();
                img.sprite = straight ? UIKit.Rounded : UIKit.Arc;
                img.type = Image.Type.Simple;
                brow.sizeDelta = straight ? new Vector2(D * 0.22f, D * 0.055f) : new Vector2(D * 0.2f, D * 0.125f);
            }
            float browY = D * (m == Mood.Shocked ? 0.36f : m == Mood.Happy || m == Mood.Grin ? 0.33f : m == Mood.Angry ? 0.25f : straight ? 0.27f : 0.3f);
            float tilt = m == Mood.Sad || _crying ? 20f : m == Mood.Angry ? -28f : 0f;
            if (!_crying) _eyeOpen = m == Mood.Angry ? 0.78f : 1f; // angry eyes narrow
            _browL.anchoredPosition = new Vector2(-D * 0.17f, browY);
            _browR.anchoredPosition = new Vector2(D * 0.17f, m == Mood.Thinking ? browY + D * 0.04f : browY);
            _browL.localRotation = Quaternion.Euler(0, 0, tilt);
            _browR.localRotation = Quaternion.Euler(0, 0, -tilt);
        }

        Mood RestFace()
        {
            if (_crying) return Mood.Sad;
            if (_burning) return Mood.Happy;
            if (!_streakFace) return Mood.Idle; // menus: the model's open smile
            if (_streak >= 2) return Mood.Grin;
            if (_streak == 1) return Mood.SmallSmile;
            if (_misses >= 2) return Mood.Angry;
            if (_misses == 1) return Mood.Sad;
            return Mood.Blank;
        }

        // ------------------------------------------------------------------ crown, wave, streaks

        /// <summary>Puts the jeweled crown on (or takes it off) the character's head.</summary>
        public void SetCrown(bool on, float delay = 0f)
        {
            if (on && !_crown)
            {
                float D = Head;
                _crown = Widgets.Crown(_torso, D * 0.62f);
                _crown.anchorMin = _crown.anchorMax = new Vector2(0.5f, 1f);
                _crown.anchoredPosition = new Vector2(D * 0.06f, D * 0.08f);
                _crown.localRotation = Quaternion.Euler(0, 0, -12f);
                _crown.localScale = Vector3.zero;
                Fx.ScaleTo(_crown, 1f, 0.55f, Ease.OutElastic, delay);
            }
            if (_crown) _crown.gameObject.SetActive(on);
            _crowned = on;
            UpdateTopper();
        }

        /// <summary>Waves one hand continuously: -1 left, +1 right, 0 stop.</summary>
        public void Wave(int side) => _waveSide = side;

        /// <summary>
        /// Shows streak effects: on fire at FireAt+ correct answers in a row, crying at CryAt+ misses.
        /// </summary>
        public void SetStreaks(int streak, int misses)
        {
            bool burn = streak >= FireAt, cry = misses >= CryAt;
            bool faceChanged = !_streakFace || streak != _streak || misses != _misses;
            _streakFace = true;
            _streak = streak;
            _misses = misses;
            if (burn || _fire)
            {
                if (!_fire)
                {
                    _fire = AvatarFire.Create(_torso, Head);
                    UpdateTopper();
                }
                _fire.Set(burn, streak);
            }
            if (cry || _tears)
            {
                if (!_tears) _tears = AvatarTears.Create(_faceRoot, Head, _eyeL.anchoredPosition, _eyeR.anchoredPosition);
                _tears.Set(cry);
            }
            bool changed = burn != _burning || cry != _crying;
            if (burn && !_burning) Fx.Pop(_body, 1.15f, 0.3f);
            _burning = burn;
            _crying = cry;
            _eyeOpen = cry ? 0.62f : 1f;
            if (changed || faceChanged) SetMood(_mood);
        }

        public void Bounce() => Fx.Hop(_body, Size * 0.35f, 0.4f);

        // ------------------------------------------------------------------ animate

        float ArmTarget(Arm a, float t)
        {
            var m = _mood == Mood.Idle ? RestFace() : _mood;
            if (_waveSide != 0)
                return Mathf.Approximately(a.side, _waveSide)
                    ? 140f + Mathf.Sin(t * 9f + a.phase) * 22f          // waving hello
                    : 52f + Mathf.Sin(t * 1.6f + a.phase) * 6f;          // other hand relaxed
            if (_crying) return 22f + Mathf.Sin(t * 14f) * 4f;     // droopy, trembling
            return m switch
            {
                Mood.Happy => 150f + Mathf.Sin(t * 7f + a.side) * 12f, // cheering
                Mood.Shocked => 125f,
                Mood.Sad => 18f,
                Mood.Angry => 30f + Mathf.Sin(t * 18f) * 3f, // fists clenched, shaking
                Mood.Thinking => a.side > 0 ? 100f : 40f,
                _ => 52f + Mathf.Sin(t * 1.6f + a.phase) * 6f,           // relaxed sway, like the model
            };
        }

        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;

            // breathing: the head squashes over planted feet
            if (Breathing && !Fx.IsBusy(_torso))
            {
                float b = Mathf.Sin((t + _phase) * Mathf.PI); // ~2 s period
                if (_crying)
                {
                    // sobbing: two quick hiccups every 1.3 s
                    float c = Mathf.Repeat(t + _phase, 1.3f);
                    b = c < 0.36f ? Mathf.Abs(Mathf.Sin(c / 0.18f * Mathf.PI)) * 2.2f : 0f;
                }
                _torso.localScale = new Vector3(1f - b * 0.03f, 1f + b * 0.03f, 1f);
            }

            UpdateArm(_armL, t, dt);
            UpdateArm(_armR, t, dt);

            // blink (open eyes only)
            if (_blinkT < 0 && t >= _nextBlink) _blinkT = 0;
            float open = _eyeOpen;
            if (_blinkT >= 0)
            {
                _blinkT += dt;
                float k = _blinkT / 0.14f;
                open *= Mathf.Max(0.08f, Mathf.Clamp01(k < 0.5f ? 1f - k * 2f : (k - 0.5f) * 2f));
                if (k >= 1f)
                {
                    _blinkT = -1;
                    _nextBlink = t + Random.Range(2f, 5f);
                }
            }
            _eyeL.localScale = _eyeR.localScale = new Vector3(_eyeScale, _eyeScale * open, 1);

            // look around (crying looks down)
            if (t >= _lookT)
            {
                _lookT = t + Random.Range(1f, 3f);
                _lookTarget = _crying ? new Vector2(Random.Range(-0.3f, 0.3f), -0.8f)
                    : _mood == Mood.Thinking ? new Vector2(0.6f, 0.7f) : Random.insideUnitCircle * 0.8f;
            }
            _look = Vector2.Lerp(_look, _lookTarget, dt * 8f);
            var off = _look * (Head * 0.045f);
            _pupilL.anchoredPosition = off;
            _pupilR.anchoredPosition = off;

            // the hat wobbles a little on the head
            if (_hat && _hat.gameObject.activeSelf)
                _hat.localRotation = Quaternion.Euler(0, 0, _hatRot + Mathf.Sin((t + _phase) * 2.2f) * 2.5f);
        }

        void UpdateArm(Arm a, float t, float dt)
        {
            a.angle = Mathf.Lerp(a.angle, ArmTarget(a, t), dt * 10f);
            // angle is measured outward from straight down; mirrored for the left arm
            a.pivot.localRotation = Quaternion.Euler(0, 0, a.side * a.angle);
        }
    }
}
