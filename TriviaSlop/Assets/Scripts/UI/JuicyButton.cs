using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>Button with hover grow + wobble, press squash, release pop and a click sound.</summary>
    public class JuicyButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Image Fill { get; private set; }
        public TMP_Text Label { get; private set; }
        public Color BaseColor { get; private set; }
        Action _onClick;
        bool _interactable = true;
        bool _hover;
        RectTransform _visual;

        public bool Interactable
        {
            get => _interactable;
            set
            {
                _interactable = value;
                if (Fill) Fill.color = value ? BaseColor : Palette.Muted;
                if (Label) Label.alpha = value ? 1f : 0.7f;
            }
        }

        public void Setup(Image fill, TMP_Text label, Color color, Action onClick)
        {
            Fill = fill;
            Label = label;
            BaseColor = color;
            _onClick = onClick;
            // animate the visual child, not the hit area, so hover scaling never flickers the pointer state
            _visual = (RectTransform)fill.transform.parent;
        }

        public void SetColor(Color c)
        {
            BaseColor = c;
            if (_interactable && Fill) Fill.color = c;
        }

        public void SetLabel(string s) { if (Label) Label.text = s; }

        public void OnPointerEnter(PointerEventData e)
        {
            _hover = true;
            if (!_interactable) return;
            Fx.ScaleTo(_visual, Fx.I.hoverScale, 0.15f);
            Fx.Play(_visual, "rot", Ease.Tween(0.35f, k => _visual.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 3f) * 3f * (1f - k)), Ease.Linear, _visual));
            Sfx.Play(Sfx.Id.Hover, 0.6f);
        }

        public void OnPointerExit(PointerEventData e)
        {
            _hover = false;
            Fx.ScaleTo(_visual, 1f, 0.15f, Ease.OutCubic);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!_interactable) return;
            Fx.ScaleTo(_visual, Fx.I.pressScale, 0.06f, Ease.OutCubic);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!_interactable) return;
            Fx.ScaleTo(_visual, _hover ? Fx.I.hoverScale : 1f, 0.25f, Ease.OutElastic);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!_interactable)
            {
                Fx.Shake(_visual, 8f, 0.25f);
                return;
            }
            Sfx.Play(Sfx.Id.Click);
            _onClick?.Invoke();
        }

        void OnDisable()
        {
            if (_visual)
            {
                _visual.localScale = Vector3.one;
                _visual.localRotation = Quaternion.identity;
            }
        }
    }
}

