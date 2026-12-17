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

        public bool IsBuildModeActive { get; private set; }
        public int SelectedPieceIndex => _selectedIndex;
        public BuildPieceDataSO[] BuildPieces => _buildPieces;
        public BuildPieceDataSO SelectedPiece => (_buildPieces != null && _selectedIndex >= 0 && _selectedIndex < _buildPieces.Length) ? _buildPieces[_selectedIndex] : null;

        public void Configure(Transform cameraTransform, BuildPieceDataSO[] pieces, Material validMat, Material invalidMat)
        {
            _cameraTransform = cameraTransform;
            _buildPieces = pieces;
            _ghostValidMat = validMat;
            _ghostInvalidMat = invalidMat;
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
            bool hasCost = freeCost || (_player != null && _player.Inventory.HasIngredients(piece.cost));
            bool tooClose = Vector3.Distance(_targetPlacePos, transform.position) < 1.2f;
            _canPlaceNow = hasCost && !tooClose && piece.placedPrefab != null;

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
                _player?.ShowToast("Missing materials or invalid spot!");
                return;
            }

            bool freeCost = _session != null && _session.ActiveMode != null && _session.ActiveMode.freeBuildCost;
            if (!freeCost && piece.cost != null)
            {
                for (int i = 0; i < piece.cost.Length; i++)
                {
                    if (piece.cost[i].item != null)
                    {
                        _player.Inventory.RemoveItem(piece.cost[i].item, piece.cost[i].count);
                    }
                }
            }

            GameObject placed = Instantiate(piece.placedPrefab, _targetPlacePos, _targetPlaceRot);
            placed.AddComponent<PlacedBuildPieceMarker>().pieceId = piece.pieceId;
            _sfx?.PlaySfx(SfxKind.BuildSnap, _targetPlacePos, 0.9f);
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
