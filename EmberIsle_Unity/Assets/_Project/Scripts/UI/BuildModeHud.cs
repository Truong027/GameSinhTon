using System.Text;
using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class BuildModeHud : MonoBehaviour
    {
        [Header("Event Channels (Pure SO)")]
        [SerializeField] private BuildModeStateEventChannelSO _buildStateEvent;
        [SerializeField] private InventorySnapshotEventChannelSO _inventorySnapshotEvent;
        [SerializeField] private IntEventChannelSO _selectPieceEvent;

        [Header("UI References")]
        [SerializeField] private GameObject _root;
        [SerializeField] private Button[] _pieceButtons;
        [SerializeField] private Text[] _pieceLabels;
        [SerializeField] private Text _selectedCostText;

        private BuildModeStateSnapshot _latestBuildState;
        private InventorySnapshot _latestInventory;
        private readonly StringBuilder _sb = new StringBuilder(160);

        private static readonly Color SelectedBg = new Color(0.96f, 0.58f, 0.14f, 0.88f);
        private static readonly Color IdleBg = new Color(0.09f, 0.13f, 0.20f, 0.86f);

        public void Configure(
            BuildModeStateEventChannelSO buildStateEvent,
            InventorySnapshotEventChannelSO inventorySnapshotEvent,
            IntEventChannelSO selectPieceEvent,
            GameObject root,
            Button[] pieceButtons,
            Text[] pieceLabels,
            Text selectedCostText)
        {
            _buildStateEvent = buildStateEvent;
            _inventorySnapshotEvent = inventorySnapshotEvent;
            _selectPieceEvent = selectPieceEvent;
            _root = root;
            _pieceButtons = pieceButtons;
            _pieceLabels = pieceLabels;
            _selectedCostText = selectedCostText;
        }

        private void OnEnable()
        {
            if (_buildStateEvent != null) _buildStateEvent.Raised += HandleBuildState;
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised += HandleInventory;
        }

        private void OnDisable()
        {
            if (_buildStateEvent != null) _buildStateEvent.Raised -= HandleBuildState;
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised -= HandleInventory;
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
                        _pieceButtons[i].onClick.AddListener(() => _selectPieceEvent?.Raise(idx));
                    }
                }
            }
            if (_root != null) _root.SetActive(false);
        }

        private void HandleBuildState(BuildModeStateSnapshot state)
        {
            _latestBuildState = state;
            RefreshView();
        }

        private void HandleInventory(InventorySnapshot snap)
        {
            _latestInventory = snap;
            if (_latestBuildState != null && _latestBuildState.isActive)
            {
                RefreshView();
            }
        }

        private void RefreshView()
        {
            if (_root == null || _latestBuildState == null) return;
            _root.SetActive(_latestBuildState.isActive);
            if (!_latestBuildState.isActive) return;

            BuildPieceDataSO[] pieces = _latestBuildState.pieces;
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
                        bool selBtn = i == _latestBuildState.selectedIndex;
                        Color col = selBtn ? SelectedBg : IdleBg;
                        Image img = _pieceButtons[i].GetComponent<Image>();
                        if (img != null) img.color = col;
                        UiMicroInteraction micro = _pieceButtons[i].GetComponent<UiMicroInteraction>();
                        if (micro != null) micro.SetBaseColor(col);
                        Outline ol = _pieceButtons[i].GetComponent<Outline>();
                        if (ol != null)
                        {
                            ol.effectColor = selBtn ? new Color(0.98f, 0.74f, 0.24f, 0.95f) : new Color(0.55f, 0.74f, 0.92f, 0.22f);
                            ol.effectDistance = selBtn ? new Vector2(2.5f, -2.5f) : new Vector2(1f, -1f);
                        }
                    }
                }
            }

            if (_selectedCostText == null || pieces == null || _latestBuildState.selectedIndex < 0 || _latestBuildState.selectedIndex >= pieces.Length)
                return;

            BuildPieceDataSO sel = pieces[_latestBuildState.selectedIndex];
            if (sel == null) return;

            _sb.Clear();
            _sb.Append("<color=#F59E0B>").Append(sel.displayName.ToUpperInvariant()).Append("</color>  |  ");

            if (_latestBuildState.freeBuildCost)
            {
                _sb.Append("<color=#34D399>FREE (CozySandbox)</color>");
            }
            else if (sel.cost != null && sel.cost.Length > 0)
            {
                float mult = Mathf.Max(0.05f, _latestBuildState.buildCostMultiplier);
                for (int i = 0; i < sel.cost.Length; i++)
                {
                    IngredientAmount ing = sel.cost[i];
                    if (ing.item == null) continue;
                    if (i > 0) _sb.Append("  ·  ");
                    int need = Mathf.Max(1, Mathf.CeilToInt(ing.count * mult));
                    int have = _latestInventory != null ? _latestInventory.CountOf(ing.item) : 0;
                    string hex = have >= need ? "#34D399" : "#F87171";
                    _sb.Append("<color=").Append(hex).Append('>').Append(ing.item.displayName).Append(" [").Append(have).Append('/').Append(need).Append("]</color>");
                }
            }
            _sb.Append("  |  <color=#94A3B8>[LMB] Place Blueprint · [R] Rotate · [RMB/B] Exit</color>");
            _selectedCostText.text = _sb.ToString();
        }
    }
}
