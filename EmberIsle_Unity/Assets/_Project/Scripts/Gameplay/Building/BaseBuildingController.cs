using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class BaseBuildingController : MonoBehaviour
    {
        [Header("Build Catalog & Materials")]
        [SerializeField] private BuildPieceDataSO[] _buildPieces;
        [SerializeField] private Material _ghostValidMat;
        [SerializeField] private Material _ghostInvalidMat;
        [SerializeField] private Material _blueprintSiteMat;
        [SerializeField] private ItemToastEventChannelSO _itemToastEvent;
        [SerializeField] private BuildModeStateEventChannelSO _buildStateEvent;
        [SerializeField] private IntEventChannelSO _selectPieceEvent;
        [SerializeField] private Transform _cameraTransform;

        private PlayerInputReader _input;
        private PlayerSurvivalController _player;
        private GameSessionManager _session;
        private ISfxService _sfx;

        private GameObject _ghostInstance;
        private MeshFilter _ghostFilter;
        private MeshRenderer _ghostRenderer;
        private int _selectedIndex;
        private float _yawStepDegrees;
        private bool _canPlaceNow;
        private Vector3 _targetPlacePos;
        private Quaternion _targetPlaceRot;
        private readonly BuildModeStateSnapshot _cachedState = new BuildModeStateSnapshot();

        public bool IsBuildModeActive { get; private set; }
        public int SelectedPieceIndex => _selectedIndex;
        public BuildPieceDataSO[] BuildPieces => _buildPieces;
        public BuildPieceDataSO SelectedPiece => (_buildPieces != null && _selectedIndex >= 0 && _selectedIndex < _buildPieces.Length) ? _buildPieces[_selectedIndex] : null;

        public void Configure(
            Transform cameraTransform,
            BuildPieceDataSO[] pieces,
            Material validMat,
            Material invalidMat,
            Material blueprintSiteMat = null,
            ItemToastEventChannelSO itemToastEvent = null,
            BuildModeStateEventChannelSO buildStateEvent = null,
            IntEventChannelSO selectPieceEvent = null)
        {
            _cameraTransform = cameraTransform;
            _buildPieces = pieces;
            _ghostValidMat = validMat;
            _ghostInvalidMat = invalidMat;
            _blueprintSiteMat = blueprintSiteMat != null ? blueprintSiteMat : validMat;
            _itemToastEvent = itemToastEvent;
            _buildStateEvent = buildStateEvent;
            _selectPieceEvent = selectPieceEvent;
        }

        private void OnEnable()
        {
            if (_selectPieceEvent != null) _selectPieceEvent.Raised += SelectPiece;
            if (_session != null) _session.OnSessionUiStateChanged += PublishBuildState;
        }

        private void OnDisable()
        {
            if (_selectPieceEvent != null) _selectPieceEvent.Raised -= SelectPiece;
            if (_session != null) _session.OnSessionUiStateChanged -= PublishBuildState;
        }

        private void Start()
        {
            PublishBuildState();
        }

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _player = GetComponent<PlayerSurvivalController>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
            CreateGhostObject();
        }

        private void Update()
        {
            if (_input == null) return;
            if (_session != null && _session.IsInventoryOrPauseOpen)
            {
                SetGhostVisible(false);
                return;
            }

            if (_input.ToggleBuildPressed)
            {
                IsBuildModeActive = !IsBuildModeActive;
                SetGhostVisible(IsBuildModeActive);
                if (IsBuildModeActive) UpdateGhostMesh();
                PublishBuildState();
            }

            if (!IsBuildModeActive) return;

            if (_input.RotateBuildPressed)
            {
                _yawStepDegrees = Mathf.Repeat(_yawStepDegrees + 90f, 360f);
            }

            if (_input.SecondaryPressed)
            {
                IsBuildModeActive = false;
                SetGhostVisible(false);
                PublishBuildState();
                return;
            }

            UpdateGhostPlacement();

            if (_input.PrimaryPressed)
            {
                TryPlaceSelectedPiece();
            }
        }

        public void SelectPiece(int index)
        {
            if (_buildPieces == null || index < 0 || index >= _buildPieces.Length) return;
            _selectedIndex = index;
            if (IsBuildModeActive) UpdateGhostMesh();
            PublishBuildState();
        }

        public void EnterBuildModeAndSelect(int index)
        {
            if (_buildPieces == null || _buildPieces.Length == 0) return;
            _selectedIndex = Mathf.Clamp(index, 0, _buildPieces.Length - 1);
            IsBuildModeActive = true;
            SetGhostVisible(true);
            UpdateGhostMesh();
            PublishBuildState();
        }

        public void SetBuildModeForTest(bool active, int pieceIndex = 0)
        {
            if (_buildPieces != null && _buildPieces.Length > 0)
            {
                _selectedIndex = Mathf.Clamp(pieceIndex, 0, _buildPieces.Length - 1);
            }
            IsBuildModeActive = active;
            SetGhostVisible(active);
            if (active) UpdateGhostMesh();
            PublishBuildState();
        }

        public void PublishBuildState()
        {
            if (_buildStateEvent == null) return;
            SurvivalModeConfigSO mode = _session != null ? _session.ActiveMode : null;
            bool blockedByModal = _session != null && _session.IsInventoryOrPauseOpen;
            _cachedState.isActive = IsBuildModeActive && !blockedByModal;
            _cachedState.selectedIndex = _selectedIndex;
            _cachedState.pieces = _buildPieces;
            _cachedState.freeBuildCost = mode != null && mode.freeBuildCost;
            _cachedState.buildCostMultiplier = mode != null ? mode.buildCostMultiplier : 1f;
            _buildStateEvent.Raise(_cachedState);
        }

        private void CreateGhostObject()
        {
            _ghostInstance = new GameObject("BuildGhostPreview");
            _ghostFilter = _ghostInstance.AddComponent<MeshFilter>();
            _ghostRenderer = _ghostInstance.AddComponent<MeshRenderer>();
            _ghostInstance.SetActive(false);
        }

        private void SetGhostVisible(bool visible)
        {
            if (_ghostInstance != null) _ghostInstance.SetActive(visible);
        }

        private void UpdateGhostMesh()
        {
            BuildPieceDataSO piece = SelectedPiece;
            if (_ghostFilter != null && piece != null)
            {
                _ghostFilter.sharedMesh = piece.previewMesh;
            }
        }

        private void UpdateGhostPlacement()
        {
            BuildPieceDataSO piece = SelectedPiece;
            if (piece == null || _cameraTransform == null || _ghostInstance == null)
            {
                _canPlaceNow = false;
                return;
            }

            Vector3 fallbackPoint = transform.position + transform.forward * 4.2f;
            if (Physics.Raycast(_cameraTransform.position, _cameraTransform.forward, out RaycastHit hit, 10f))
            {
                fallbackPoint = hit.point;
            }

            if (piece.snapToGrid)
            {
                float gx = Mathf.Max(1f, piece.gridSize.x);
                float gy = Mathf.Max(1f, piece.gridSize.y);
                float gz = Mathf.Max(1f, piece.gridSize.z);
                _targetPlacePos = new Vector3(
                    Mathf.Round(fallbackPoint.x / gx) * gx,
                    Mathf.Round(fallbackPoint.y / gy) * gy + piece.placementYOffset,
                    Mathf.Round(fallbackPoint.z / gz) * gz);
            }
            else
            {
                _targetPlacePos = fallbackPoint + Vector3.up * piece.placementYOffset;
            }

            _targetPlaceRot = Quaternion.Euler(0f, _yawStepDegrees, 0f);
            _ghostInstance.transform.SetPositionAndRotation(_targetPlacePos, _targetPlaceRot);

            bool freeCost = _session != null && _session.ActiveMode != null && _session.ActiveMode.freeBuildCost;
            bool tooClose = Vector3.Distance(_targetPlacePos, transform.position) < 1.2f;
            _canPlaceNow = !tooClose && piece.placedPrefab != null;

            if (_ghostRenderer != null)
            {
                _ghostRenderer.sharedMaterial = _canPlaceNow ? _ghostValidMat : _ghostInvalidMat;
            }
        }

        private void TryPlaceSelectedPiece()
        {
            BuildPieceDataSO piece = SelectedPiece;
            if (!_canPlaceNow || piece == null || piece.placedPrefab == null)
            {
                _player?.ShowToast("Too close or invalid placement spot!");
                return;
            }

            bool freeCost = _session != null && _session.ActiveMode != null && _session.ActiveMode.freeBuildCost;
            if (freeCost || piece.cost == null || piece.cost.Length == 0)
            {
                GameObject placed = Instantiate(piece.placedPrefab, _targetPlacePos, _targetPlaceRot);
                placed.AddComponent<PlacedBuildPieceMarker>().pieceId = piece.pieceId;
                _sfx?.PlaySfx(SfxKind.BuildSnap, _targetPlacePos, 0.9f);
                return;
            }

            var siteGo = new GameObject($"Blueprint_{piece.pieceId}");
            siteGo.transform.SetPositionAndRotation(_targetPlacePos, _targetPlaceRot);
            siteGo.AddComponent<BlueprintSiteInteractable>().Initialize(piece, _blueprintSiteMat != null ? _blueprintSiteMat : _ghostValidMat, _itemToastEvent, ResolveScaledCosts(piece));
            _sfx?.PlaySfx(SfxKind.BuildSnap, _targetPlacePos, 0.8f);
            _player?.ShowToast($"Blueprint placed — press [E] to feed materials");
        }

        private IngredientAmount[] ResolveScaledCosts(BuildPieceDataSO piece)
        {
            SurvivalModeConfigSO mode = _session != null ? _session.ActiveMode : null;
            if (mode == null || piece.cost == null || Mathf.Approximately(mode.buildCostMultiplier, 1f))
                return piece.cost;

            var scaled = new IngredientAmount[piece.cost.Length];
            for (int i = 0; i < piece.cost.Length; i++)
            {
                scaled[i] = new IngredientAmount
                {
                    item = piece.cost[i].item,
                    count = mode.ResolveBuildCost(piece.cost[i].count)
                };
            }
            return scaled;
        }

        public BlueprintSiteInteractable PlaceBlueprintSiteAt(BuildPieceDataSO piece, Vector3 pos, Quaternion rot)
        {
            if (piece == null) return null;
            var siteGo = new GameObject($"Blueprint_{piece.pieceId}");
            siteGo.transform.SetPositionAndRotation(pos, rot);
            var site = siteGo.AddComponent<BlueprintSiteInteractable>();
            site.Initialize(piece, _blueprintSiteMat != null ? _blueprintSiteMat : _ghostValidMat, _itemToastEvent, ResolveScaledCosts(piece));
            return site;
        }

        public void ClearAndRestorePlacedPieces(System.Collections.Generic.List<SavedBuildData> savedPieces)
        {
            PlacedBuildPieceMarker[] existing = FindObjectsByType<PlacedBuildPieceMarker>();
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null) Destroy(existing[i].gameObject);
            }

            if (savedPieces == null || _buildPieces == null) return;
            for (int i = 0; i < savedPieces.Count; i++)
            {
                SavedBuildData sb = savedPieces[i];
                if (sb == null || string.IsNullOrEmpty(sb.pieceId)) continue;
                for (int p = 0; p < _buildPieces.Length; p++)
                {
                    BuildPieceDataSO bp = _buildPieces[p];
                    if (bp != null && bp.pieceId == sb.pieceId && bp.placedPrefab != null)
                    {
                        GameObject go = Instantiate(bp.placedPrefab, sb.position, sb.rotation);
                        go.AddComponent<PlacedBuildPieceMarker>().pieceId = bp.pieceId;
                        break;
                    }
                }
            }
        }
    }
}
