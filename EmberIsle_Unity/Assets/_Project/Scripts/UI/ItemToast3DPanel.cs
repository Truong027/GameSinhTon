using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class ItemToast3DPanel : MonoBehaviour
    {
        [SerializeField] private ItemToastEventChannelSO _itemToastEvent;
        [SerializeField] private RectTransform _cardRect;
        [SerializeField] private CanvasGroup _cardGroup;
        [SerializeField] private Image _accentStrip;
        [SerializeField] private Image _timerFill;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _subtitleText;
        [SerializeField] private Text _kindBadgeText;
        [SerializeField] private ItemPreviewStageController _previewStage;

        private readonly Queue<ItemToastPayload> _queue = new Queue<ItemToastPayload>(8);
        private float _displayTimer;
        private const float DisplayDuration = 3.2f;
        private bool _showing;
        private ItemDataSO _activeItem;

        public void Configure(
            ItemToastEventChannelSO itemToastEvent,
            RectTransform cardRect,
            CanvasGroup cardGroup,
            Image accentStrip,
            Image timerFill,
            Text titleText,
            Text subtitleText,
            Text kindBadgeText,
            ItemPreviewStageController previewStage)
        {
            _itemToastEvent = itemToastEvent;
            _cardRect = cardRect;
            _cardGroup = cardGroup;
            _accentStrip = accentStrip;
            _timerFill = timerFill;
            _titleText = titleText;
            _subtitleText = subtitleText;
            _kindBadgeText = kindBadgeText;
            _previewStage = previewStage;

            if (_cardGroup != null) _cardGroup.alpha = 0f;
            if (_cardRect != null) _cardRect.anchoredPosition = new Vector2(360f, -150f);
        }

        private void OnEnable()
        {
            if (_itemToastEvent != null) _itemToastEvent.Raised += OnItemToast;
        }

        private void OnDisable()
        {
            if (_itemToastEvent != null) _itemToastEvent.Raised -= OnItemToast;
        }

        private void OnItemToast(ItemToastPayload payload)
        {
            if (_showing && _activeItem == payload.item && payload.kind != ToastKind.Pickup)
            {
                DisplayPayload(payload);
                return;
            }
            if (_queue.Count >= 6) _queue.Dequeue();
            _queue.Enqueue(payload);
            if (!_showing) ShowNext();
        }

        public void ShowImmediate(ItemToastPayload payload)
        {
            _queue.Clear();
            DisplayPayload(payload);
            if (_cardGroup != null) _cardGroup.alpha = 1f;
            if (_cardRect != null) _cardRect.anchoredPosition = new Vector2(-26f, -150f);
        }

        private void Update()
        {
            if (_cardRect == null || _cardGroup == null) return;

            if (_showing)
            {
                _displayTimer -= Time.unscaledDeltaTime;
                if (_timerFill != null)
                {
                    _timerFill.fillAmount = Mathf.Clamp01(_displayTimer / DisplayDuration);
                }

                _cardGroup.alpha = Mathf.MoveTowards(_cardGroup.alpha, 1f, Time.unscaledDeltaTime * 6f);
                _cardRect.anchoredPosition = Vector2.Lerp(_cardRect.anchoredPosition, new Vector2(-26f, -150f), Time.unscaledDeltaTime * 11f);

                if (_displayTimer <= 0f)
                {
                    if (_queue.Count > 0)
                    {
                        ShowNext();
                    }
                    else
                    {
                        _showing = false;
                        _previewStage?.ShowItem(null);
                    }
                }
            }
            else
            {
                _cardGroup.alpha = Mathf.MoveTowards(_cardGroup.alpha, 0f, Time.unscaledDeltaTime * 5f);
                _cardRect.anchoredPosition = Vector2.Lerp(_cardRect.anchoredPosition, new Vector2(360f, -150f), Time.unscaledDeltaTime * 9f);
            }
        }

        private void ShowNext()
        {
            if (_queue.Count == 0)
            {
                _showing = false;
                return;
            }

            ItemToastPayload p = _queue.Dequeue();
            DisplayPayload(p);
        }

        private void DisplayPayload(ItemToastPayload p)
        {
            _showing = true;
            _activeItem = p.item;
            _displayTimer = DisplayDuration;

            if (_titleText != null) _titleText.text = p.title ?? string.Empty;
            if (_subtitleText != null) _subtitleText.text = p.subtitle ?? string.Empty;
            if (_kindBadgeText != null) _kindBadgeText.text = GetKindTag(p.kind);
            if (_accentStrip != null) _accentStrip.color = GetKindColor(p.kind);
            if (_timerFill != null)
            {
                _timerFill.color = GetKindColor(p.kind);
                _timerFill.fillAmount = 1f;
            }
            _previewStage?.ShowItem(p.item);
        }

        private static string GetKindTag(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Crafted: return "CRAFTED";
                case ToastKind.Harvest: return "HARVEST";
                case ToastKind.CaughtFish: return "CATCH";
                case ToastKind.Built: return "BUILT";
                default: return "PICKUP";
            }
        }

        private static Color GetKindColor(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Crafted: return new Color(0.96f, 0.72f, 0.24f, 1f);
                case ToastKind.Harvest: return new Color(0.36f, 0.86f, 0.44f, 1f);
                case ToastKind.CaughtFish: return new Color(0.24f, 0.78f, 0.96f, 1f);
                case ToastKind.Built: return new Color(0.45f, 0.90f, 0.75f, 1f);
                default: return new Color(0.88f, 0.82f, 0.56f, 1f);
            }
        }
    }
}
