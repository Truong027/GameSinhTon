using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class PlayerInteractionController : MonoBehaviour
    {
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private InteractionPromptEventChannelSO _promptChannel;
        [SerializeField] private float _maxInteractDistance = 3.8f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private PlayerInputReader _input;
        private IItemCollector _collector;
        private GameSessionManager _session;
        private BaseBuildingController _building;
        private Renderer _lastHighlightedRenderer;
        private MaterialPropertyBlock _mpb;

        public void Configure(Transform cameraTransform, InteractionPromptEventChannelSO promptChannel)
        {
            _cameraTransform = cameraTransform;
            _promptChannel = promptChannel;
        }

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _collector = GetComponent<IItemCollector>();
            _session = FindFirstObjectByType<GameSessionManager>();
            _building = GetComponent<BaseBuildingController>();
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (_cameraTransform == null || _collector == null) return;
            if ((_session != null && _session.IsInventoryOrPauseOpen) || (_building != null && _building.IsBuildModeActive))
            {
                ClearHighlight();
                _promptChannel?.Raise(new InteractionPromptData { visible = false });
                return;
            }

            IInteractable target = null;
            Renderer targetRenderer = null;

            if (Physics.Raycast(_cameraTransform.position, _cameraTransform.forward, out RaycastHit hit, _maxInteractDistance))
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

            if (target != null && target.CanInteract(_collector))
            {
                SetHighlight(targetRenderer);
                _promptChannel?.Raise(new InteractionPromptData
                {
                    visible = true,
                    actionKey = "E",
                    label = target.GetPromptLabel(_collector),
                    subLabel = target.GetPromptSubLabel(_collector)
                });

                if (_input != null && _input.InteractPressed)
                {
                    target.Interact(_collector);
                }
            }
            else
            {
                ClearHighlight();
                _promptChannel?.Raise(new InteractionPromptData { visible = false });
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
                _lastHighlightedRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, Color.black);
                _lastHighlightedRenderer.SetPropertyBlock(_mpb);
                _lastHighlightedRenderer = null;
            }
        }
    }
}
