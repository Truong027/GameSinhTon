using Unity.Profiling;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class PlayerInteractionController : MonoBehaviour
    {
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private InteractionPromptEventChannelSO _promptChannel;
        [SerializeField] private WorldBadgeEventChannelSO _worldBadgeChannel;
        [SerializeField] private float _maxInteractDistance = 3.8f;
        [SerializeField] private float _maxBadgeDistance = 5.6f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private PlayerInputReader _input;
        private PlayerSurvivalController _playerSurvival;
        private IItemCollector _collector;
        private GameSessionManager _session;
        private BaseBuildingController _building;
        private Renderer _lastHighlightedRenderer;
        private MaterialPropertyBlock _mpb;
        private static readonly ProfilerMarker InteractRayMarker = new ProfilerMarker("EmberIsle.InteractionRay");
        private float _badgeTimer;
        private float _promptTimer;
        private bool _lastPromptVisible;
        private bool _lastBadgeVisible;
        private IInteractable _lastPromptTarget;
        private ItemDataSO _lastPromptHeldItem;

        public void Configure(Transform cameraTransform, InteractionPromptEventChannelSO promptChannel, WorldBadgeEventChannelSO worldBadgeChannel = null)
        {
            _cameraTransform = cameraTransform;
            _promptChannel = promptChannel;
            _worldBadgeChannel = worldBadgeChannel;
        }

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _playerSurvival = GetComponent<PlayerSurvivalController>();
            _collector = GetComponent<IItemCollector>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _building = GetComponent<BaseBuildingController>();
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (_cameraTransform == null || _collector == null) return;
            using var _im = InteractRayMarker.Auto();
            if ((_session != null && _session.IsInventoryOrPauseOpen) || (_building != null && _building.IsBuildModeActive))
            {
                ClearHighlight();
                if (_lastPromptVisible)
                {
                    _lastPromptVisible = false;
                    _lastPromptTarget = null;
                    _promptChannel?.Raise(new InteractionPromptData { visible = false });
                }
                if (_lastBadgeVisible)
                {
                    _lastBadgeVisible = false;
                    _worldBadgeChannel?.Raise(new WorldBadgeSnapshot { visible = false });
                }
                return;
            }

            IInteractable target = null;
            IWorldBadgeSource badgeSource = null;
            Renderer targetRenderer = null;

            if (Physics.Raycast(_cameraTransform.position, _cameraTransform.forward, out RaycastHit hit, _maxBadgeDistance))
            {
                badgeSource = hit.collider.GetComponentInParent<IWorldBadgeSource>();
                if (hit.distance <= _maxInteractDistance)
                {
                    target = hit.collider.GetComponentInParent<IInteractable>();
                    if (target != null)
                    {
                        targetRenderer = hit.collider.GetComponent<Renderer>();
                        if (targetRenderer == null)
                        {
                            targetRenderer = hit.collider.GetComponentInChildren<Renderer>();
                        }
                    }
                }
            }

            _badgeTimer += Time.deltaTime;
            if (_badgeTimer >= 0.08f)
            {
                _badgeTimer = 0f;
                if (badgeSource != null && badgeSource.TryGetWorldBadge(out WorldBadgeSnapshot badge))
                {
                    _lastBadgeVisible = badge.visible;
                    _worldBadgeChannel?.Raise(badge);
                }
                else if (_lastBadgeVisible)
                {
                    _lastBadgeVisible = false;
                    _worldBadgeChannel?.Raise(new WorldBadgeSnapshot { visible = false });
                }
            }

            if (target != null && target.CanInteract(_collector))
            {
                SetHighlight(targetRenderer);
                ItemDataSO held = _collector.ActiveHeldItem;
                _promptTimer += Time.deltaTime;
                if (!_lastPromptVisible || target != _lastPromptTarget || held != _lastPromptHeldItem || _promptTimer >= 0.12f)
                {
                    _promptTimer = 0f;
                    _lastPromptVisible = true;
                    _lastPromptTarget = target;
                    _lastPromptHeldItem = held;
                    _promptChannel?.Raise(new InteractionPromptData
                    {
                        visible = true,
                        actionKey = "E",
                        label = target.GetPromptLabel(_collector),
                        subLabel = target.GetPromptSubLabel(_collector)
                    });
                }

                if (_input != null && _input.InteractPressed)
                {
                    if (target is WorldItemPickup || target is CropPlotStation || target is DeadfallTrapStation)
                    {
                        _playerSurvival?.TriggerGatherAnimation();
                    }
                    target.Interact(_collector);
                    _promptTimer = 1f;
                }
            }
            else
            {
                ClearHighlight();
                if (_lastPromptVisible)
                {
                    _lastPromptVisible = false;
                    _lastPromptTarget = null;
                    _lastPromptHeldItem = null;
                    _promptChannel?.Raise(new InteractionPromptData { visible = false });
                }
            }
        }

        private void SetHighlight(Renderer r)
        {
            if (_lastHighlightedRenderer == r) return;
            ClearHighlight();
            _lastHighlightedRenderer = r;
            if (_lastHighlightedRenderer != null)
            {
                _lastHighlightedRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, new Color(0.22f, 0.16f, 0.08f, 1f));
                _lastHighlightedRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void ClearHighlight()
        {
            if (_lastHighlightedRenderer != null)
            {
                _lastHighlightedRenderer.SetPropertyBlock(null);
                _lastHighlightedRenderer = null;
            }
        }
    }
}
