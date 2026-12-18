using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmberIsle.UI
{
    public sealed class UiMicroInteraction : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Graphic _targetGraphic;
        [SerializeField] private float _hoverScale = 1.045f;
        [SerializeField] private float _pressScale = 0.96f;
        [SerializeField] private float _selectedScale = 1.07f;

        private Vector3 _baseScale = Vector3.one;
        private Color _baseColor = Color.white;
        private Vector3 _targetScale = Vector3.one;
        private Color _targetColor = Color.white;
        private bool _hovered;
        private bool _pressed;
        private bool _selected;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _targetScale = _baseScale;
            if (_targetGraphic == null) _targetGraphic = GetComponent<Graphic>();
            if (_targetGraphic != null)
            {
                _baseColor = _targetGraphic.color;
                _targetColor = _baseColor;
            }
        }

        public void SetBaseColor(Color c)
        {
            _baseColor = c;
            if (_targetGraphic == null) _targetGraphic = GetComponent<Graphic>();
            if (_hovered || _pressed)
            {
                RefreshTargets();
                return;
            }
            _targetColor = c;
            if (_targetGraphic != null) _targetGraphic.color = c;
        }

        public void SetSelected(bool selected)
        {
            if (_selected == selected) return;
            _selected = selected;
            RefreshTargets();
        }

        public void PulsePop(float peakScale = 1.13f)
        {
            if (_baseScale.sqrMagnitude < 0.0001f) _baseScale = Vector3.one;
            transform.localScale = _baseScale * peakScale;
        }

        private void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            RefreshTargets();
            transform.localScale = _targetScale;
            if (_targetGraphic != null) _targetGraphic.color = _targetColor;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * 16f);
            if (_targetGraphic != null)
            {
                _targetGraphic.color = Color.Lerp(_targetGraphic.color, _targetColor, Time.unscaledDeltaTime * 16f);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) { _hovered = true; RefreshTargets(); }
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; _pressed = false; RefreshTargets(); }
        public void OnPointerDown(PointerEventData eventData) { _pressed = true; RefreshTargets(); }
        public void OnPointerUp(PointerEventData eventData) { _pressed = false; RefreshTargets(); }
        public void OnSelect(BaseEventData eventData) { _hovered = true; RefreshTargets(); }
        public void OnDeselect(BaseEventData eventData) { _hovered = false; _pressed = false; RefreshTargets(); }

        private void RefreshTargets()
        {
            float scaleMult = _pressed ? _pressScale : (_selected ? _selectedScale : (_hovered ? _hoverScale : 1f));
            _targetScale = _baseScale * scaleMult;
            float tintBoost = _pressed ? 0.88f : (_hovered ? 1.18f : 1f);
            _targetColor = new Color(
                Mathf.Clamp01(_baseColor.r * tintBoost),
                Mathf.Clamp01(_baseColor.g * tintBoost),
                Mathf.Clamp01(_baseColor.b * tintBoost),
                _baseColor.a);
        }
    }
}
