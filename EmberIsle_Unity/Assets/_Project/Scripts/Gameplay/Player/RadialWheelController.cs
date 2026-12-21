using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class RadialWheelController : MonoBehaviour
    {
        [SerializeField] private RadialWheelSnapshotEventChannelSO _snapshotEvent;
        [SerializeField] private RadialWheelSelectionEventChannelSO _selectionEvent;

        private PlayerInputReader _input;
        private PlayerSurvivalController _player;
        private BaseBuildingController _building;
        private GameSessionManager _session;
        private ISfxService _sfx;

        private bool _isOpen;
        private bool _prevHeld;
        private RadialWheelRingMode _ringMode = RadialWheelRingMode.HotbarTools;
        private readonly RadialWheelSnapshot _cachedSnapshot = new RadialWheelSnapshot();

        public bool IsOpen => _isOpen;
        public RadialWheelRingMode ActiveRingMode => _ringMode;

        public void Configure(RadialWheelSnapshotEventChannelSO snapshotEvent, RadialWheelSelectionEventChannelSO selectionEvent)
        {
            _snapshotEvent = snapshotEvent;
            _selectionEvent = selectionEvent;
        }

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _player = GetComponent<PlayerSurvivalController>();
            _building = GetComponent<BaseBuildingController>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
        }

        private void OnEnable()
        {
            if (_selectionEvent != null) _selectionEvent.Raised += HandleSelection;
        }

        private void OnDisable()
        {
            if (_selectionEvent != null) _selectionEvent.Raised -= HandleSelection;
        }

        private void Update()
        {
            if (_input == null || _session == null) return;

            bool blocked = _session.IsModeMenuOpen || _session.IsCharacterCreatorOpen || _session.IsInventoryOpen || _session.IsCookingPotOpen;
            if (blocked)
            {
                if (_isOpen) CloseWheel();
                _prevHeld = _input.RadialWheelHeld;
                return;
            }

            bool held = _input.RadialWheelHeld;
            if (held && !_prevHeld)
            {
                _ringMode = (_building != null && _building.IsBuildModeActive)
                    ? RadialWheelRingMode.BuildPiecesPage1
                    : RadialWheelRingMode.HotbarTools;
                OpenWheel(_ringMode);
            }
            else if (!held && _prevHeld && _isOpen)
            {
                CloseWheel();
            }
            else if (_isOpen && (_input.RadialSwitchRingPressed || Mathf.Abs(_input.ScrollDelta) > 0.1f))
            {
                CycleRing();
            }

            _prevHeld = held;
        }

        public void SetRadialOpenForTest(bool open, RadialWheelRingMode mode)
        {
            if (open) OpenWheel(mode);
            else CloseWheel();
        }

        public void CycleRing()
        {
            _ringMode = _ringMode switch
            {
                RadialWheelRingMode.HotbarTools => RadialWheelRingMode.BuildPiecesPage1,
                RadialWheelRingMode.BuildPiecesPage1 => RadialWheelRingMode.BuildPiecesPage2,
                _ => RadialWheelRingMode.HotbarTools
            };
            PublishSnapshot(true);
            _sfx?.PlaySfx(SfxKind.UiClick, transform.position, 0.55f);
        }

        private void OpenWheel(RadialWheelRingMode mode)
        {
            _ringMode = mode;
            _isOpen = true;
            _session?.SetRadialWheelOpen(true);
            PublishSnapshot(true);
            _sfx?.PlaySfx(SfxKind.UiClick, transform.position, 0.50f);
        }

        private void CloseWheel()
        {
            _isOpen = false;
            _session?.SetRadialWheelOpen(false);
            PublishSnapshot(false);
        }

        private void HandleSelection(RadialWheelSelection sel)
        {
            if (sel.cancel)
            {
                CloseWheel();
                return;
            }
            if (sel.switchRingOnly)
            {
                CycleRing();
                return;
            }

            if (sel.ringMode == RadialWheelRingMode.HotbarTools)
            {
                if (_player != null && sel.actionIndex >= 0 && sel.actionIndex < _player.Inventory.HotbarCount)
                {
                    if (_building != null && _building.IsBuildModeActive) _building.SetBuildModeForTest(false, 0);
                    _player.SelectHotbar(sel.actionIndex);
                    _sfx?.PlaySfx(SfxKind.UiPlace, transform.position, 0.65f);
                }
            }
            else if (_building != null && _building.BuildPieces != null && sel.actionIndex >= 0 && sel.actionIndex < _building.BuildPieces.Length)
            {
                _building.EnterBuildModeAndSelect(sel.actionIndex);
                _sfx?.PlaySfx(SfxKind.BuildSnap, transform.position, 0.55f);
            }
        }

        private void PublishSnapshot(bool isOpen)
        {
            if (_snapshotEvent == null) return;
            _cachedSnapshot.isOpen = isOpen;
            _cachedSnapshot.ringMode = _ringMode;
            if (_cachedSnapshot.entries == null || _cachedSnapshot.entries.Length != 8)
            {
                _cachedSnapshot.entries = new RadialWheelEntry[8];
            }

            switch (_ringMode)
            {
                case RadialWheelRingMode.HotbarTools:
                    _cachedSnapshot.ringTitle = "QUICK WHEEL · HOTBAR (1-8)";
                    _cachedSnapshot.switchHint = "RMB / Scroll: Build Ring 1/2";
                    FillHotbarEntries();
                    break;
                case RadialWheelRingMode.BuildPiecesPage1:
                    _cachedSnapshot.ringTitle = "BUILD WHEEL · STRUCTURES (1-8)";
                    _cachedSnapshot.switchHint = "RMB / Scroll: Stations Ring 2/2";
                    FillBuildEntries(0);
                    break;
                default:
                    _cachedSnapshot.ringTitle = "BUILD WHEEL · STATIONS (9-14)";
                    _cachedSnapshot.switchHint = "RMB / Scroll: Hotbar Ring";
                    FillBuildEntries(8);
                    break;
            }

            _snapshotEvent.Raise(_cachedSnapshot);
        }

        private void FillHotbarEntries()
        {
            for (int i = 0; i < 8; i++)
            {
                RadialWheelEntry e = default;
                e.actionIndex = i;
                e.isAffordable = true;
                if (_player != null)
                {
                    ItemStack s = _player.Inventory.GetSlot(i);
                    e.isSelected = i == _player.SelectedHotbarIndex;
                    if (!s.IsEmpty)
                    {
                        e.isOccupied = true;
                        e.title = s.item.displayName;
                        e.subtitle = s.item.hasDurability ? $"Dur {Mathf.RoundToInt(s.durability / Mathf.Max(1f, s.item.maxDurability) * 100f)}%" : (s.count > 1 ? $"Qty x{s.count}" : s.item.category.ToString());
                        e.icon = s.item.icon;
                        e.accentColor = s.item.accentColor;
                        e.stackCount = s.count;
                        e.durabilityRatio = s.item.hasDurability && s.item.maxDurability > 0f
                            ? Mathf.Clamp01(s.durability / s.item.maxDurability)
                            : -1f;
                    }
                    else
                    {
                        e.title = $"Slot {i + 1}";
                        e.subtitle = "Empty";
                        e.accentColor = new Color(0.45f, 0.56f, 0.68f, 1f);
                        e.durabilityRatio = -1f;
                    }
                }
                _cachedSnapshot.entries[i] = e;
            }
        }

        private void FillBuildEntries(int offset)
        {
            BuildPieceDataSO[] pieces = _building != null ? _building.BuildPieces : null;
            SurvivalModeConfigSO mode = _session != null ? _session.ActiveMode : null;
            for (int i = 0; i < 8; i++)
            {
                int pIdx = offset + i;
                RadialWheelEntry e = default;
                e.actionIndex = pIdx;
                e.durabilityRatio = -1f;
                if (pieces != null && pIdx < pieces.Length && pieces[pIdx] != null)
                {
                    BuildPieceDataSO bp = pieces[pIdx];
                    bool canAfford = CanAffordPiece(bp, mode);
                    e.isOccupied = true;
                    e.isSelected = _building != null && _building.IsBuildModeActive && _building.SelectedPieceIndex == pIdx;
                    e.isAffordable = canAfford;
                    e.title = bp.displayName;
                    e.subtitle = BuildShortCostLabel(bp, mode);
                    e.accentColor = canAfford ? new Color(0.20f, 0.83f, 0.60f, 1f) : new Color(0.97f, 0.44f, 0.44f, 1f);
                    if (bp.cost != null && bp.cost.Length > 0 && bp.cost[0].item != null)
                    {
                        e.icon = bp.cost[0].item.icon;
                    }
                }
                else
                {
                    e.actionIndex = -1;
                    e.title = "—";
                    e.subtitle = "";
                    e.isAffordable = false;
                }
                _cachedSnapshot.entries[i] = e;
            }
        }

        private bool CanAffordPiece(BuildPieceDataSO bp, SurvivalModeConfigSO mode)
        {
            if (mode != null && mode.freeBuildCost) return true;
            if (bp == null || bp.cost == null || _player == null) return true;
            for (int i = 0; i < bp.cost.Length; i++)
            {
                IngredientAmount ing = bp.cost[i];
                if (ing.item == null) continue;
                int need = mode != null ? mode.ResolveBuildCost(ing.count) : ing.count;
                if (_player.Inventory.CountOf(ing.item) < need) return false;
            }
            return true;
        }

        private string BuildShortCostLabel(BuildPieceDataSO bp, SurvivalModeConfigSO mode)
        {
            if (mode != null && mode.freeBuildCost) return "FREE";
            if (bp == null || bp.cost == null || bp.cost.Length == 0) return "Ready";
            IngredientAmount first = bp.cost[0];
            if (first.item == null) return "Ready";
            int need = mode != null ? mode.ResolveBuildCost(first.count) : first.count;
            int have = _player != null ? _player.Inventory.CountOf(first.item) : 0;
            return bp.cost.Length > 1 ? $"{have}/{need} {first.item.displayName} +{bp.cost.Length - 1}" : $"{have}/{need} {first.item.displayName}";
        }
    }
}
