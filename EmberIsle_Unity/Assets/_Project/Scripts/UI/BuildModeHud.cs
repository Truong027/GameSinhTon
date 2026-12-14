using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.UI
{
    public sealed class BuildModeHud : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Button[] _pieceButtons;
        [SerializeField] private Text[] _pieceLabels;
        [SerializeField] private Text _selectedCostText;

        private BaseBuildingController _building;

        public void Configure(GameObject root, Button[] pieceButtons, Text[] pieceLabels, Text selectedCostText)
        {
            _root = root;
            _pieceButtons = pieceButtons;
            _pieceLabels = pieceLabels;
            _selectedCostText = selectedCostText;
        }

        private void Awake()
        {
            _building = FindFirstObjectByType<BaseBuildingController>();
        }

        private void Start()
        {
            if (_pieceButtons != null)
            {
                for (int i = 0; i < _pieceButtons.Length; i++)
                {
                    int idx = i;
                    if (_pieceButtons[i] != null)
                    {
                        _pieceButtons[i].onClick.AddListener(() => _building?.SelectPiece(idx));
                    }
                }
            }
        }

        private void Update()
        {
            if (_building == null || _root == null) return;
            _root.SetActive(_building.IsBuildModeActive);
            if (!_building.IsBuildModeActive) return;

            BuildPieceDataSO[] pieces = _building.BuildPieces;
            if (pieces != null && _pieceLabels != null)
            {
                int count = Mathf.Min(pieces.Length, _pieceLabels.Length);
                for (int i = 0; i < count; i++)
                {
                    if (_pieceLabels[i] != null && pieces[i] != null)
                    {
                        _pieceLabels[i].text = pieces[i].displayName;
                    }
                    if (_pieceButtons != null && i < _pieceButtons.Length && _pieceButtons[i] != null)
                    {
                        Image img = _pieceButtons[i].GetComponent<Image>();
                        if (img != null)
                        {
                            img.color = i == _building.SelectedPieceIndex
                                ? new Color(0.95f, 0.58f, 0.16f, 0.85f)
                                : new Color(0.10f, 0.13f, 0.18f, 0.80f);
                        }
                    }
                }
            }

            BuildPieceDataSO sel = _building.SelectedPiece;
            if (_selectedCostText != null && sel != null)
            {
                string costStr = string.Empty;
                if (sel.cost != null)
                {
                    for (int i = 0; i < sel.cost.Length; i++)
                    {
                        if (sel.cost[i].item == null) continue;
                        if (i > 0) costStr += " · ";
                        costStr += $"{sel.cost[i].item.displayName} x{sel.cost[i].count}";
                    }
                }
                _selectedCostText.text = $"{sel.displayName} | Cost: {costStr} | [LMB] Place · [R] Rotate · [RMB/B] Exit";
            }
        }
    }
}
