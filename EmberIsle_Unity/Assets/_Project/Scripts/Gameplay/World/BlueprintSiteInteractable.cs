using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class BlueprintSiteInteractable : MonoBehaviour, IInteractable, IWorldBadgeSource
    {
        private BuildPieceDataSO _piece;
        private BlueprintProgressModel _progress;
        private ItemToastEventChannelSO _itemToastEvent;
        private ISfxService _sfx;
        private ImpactVfxManager _vfx;

        public BuildPieceDataSO Piece => _piece;
        public BlueprintProgressModel ProgressModel => _progress;

        public void Initialize(BuildPieceDataSO piece, Material blueprintMat, ItemToastEventChannelSO itemToastEvent = null, IngredientAmount[] costOverride = null)
        {
            _piece = piece;
            _itemToastEvent = itemToastEvent;
            _progress = new BlueprintProgressModel(costOverride ?? (piece != null ? piece.cost : null));
            _sfx = FindAnyObjectByType<AudioManager>();
            _vfx = FindAnyObjectByType<ImpactVfxManager>();

            if (piece != null && piece.previewMesh != null)
            {
                MeshFilter mf = gameObject.AddComponent<MeshFilter>();
                mf.sharedMesh = piece.previewMesh;
                MeshRenderer mr = gameObject.AddComponent<MeshRenderer>();
                int subCount = Mathf.Max(1, piece.previewMesh.subMeshCount);
                Material[] mats = new Material[subCount];
                for (int i = 0; i < subCount; i++) mats[i] = blueprintMat;
                mr.sharedMaterials = mats;

                BoxCollider col = gameObject.AddComponent<BoxCollider>();
                Bounds b = piece.previewMesh.bounds;
                col.center = b.center;
                col.size = Vector3.Max(b.size, new Vector3(0.8f, 0.8f, 0.8f));
                col.isTrigger = true;
            }
            else
            {
                BoxCollider col = gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(1.5f, 1.5f, 1.5f);
                col.isTrigger = true;
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            string name = _piece != null ? _piece.displayName : "Blueprint";
            return $"Build {name} ({_progress?.TotalDelivered ?? 0}/{_progress?.TotalRequired ?? 0})";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            return _progress != null ? _progress.GetSummaryText() : string.Empty;
        }

        public bool CanInteract(IItemCollector collector)
        {
            if (collector == null || _progress == null || _progress.IsComplete) return false;
            for (int i = 0; i < _progress.Requirements.Count; i++)
            {
                BlueprintRequirementState req = _progress.Requirements[i];
                if (!req.IsSatisfied && req.item != null && collector.Inventory.CountOf(req.item) > 0)
                    return true;
            }
            return false;
        }

        public void Interact(IItemCollector collector)
        {
            if (!TryContributeOneMaterial(collector)) return;

            _sfx?.PlaySfx(SfxKind.BuildSnap, transform.position, 0.9f);
            _vfx?.PlayImpact(ImpactVfxKind.WoodChips, transform.position + Vector3.up * 0.4f, Vector3.up);

            if (_progress.IsComplete)
            {
                CompleteConstruction();
            }
        }

        public bool TryContributeOneMaterial(IItemCollector collector)
        {
            if (collector == null || _progress == null || _progress.IsComplete) return false;

            ItemDataSO held = collector.ActiveHeldItem;
            if (held != null && _progress.NeedsItem(held) && collector.TryConsumeActiveItem(1))
            {
                _progress.TryContribute(held);
                return true;
            }

            for (int i = 0; i < _progress.Requirements.Count; i++)
            {
                BlueprintRequirementState req = _progress.Requirements[i];
                if (!req.IsSatisfied && req.item != null && collector.Inventory.CountOf(req.item) > 0)
                {
                    if (collector.Inventory.RemoveItem(req.item, 1) && _progress.TryContribute(req.item))
                        return true;
                }
            }
            return false;
        }

        public GameObject CompleteConstruction()
        {
            if (_piece == null || _piece.placedPrefab == null)
            {
                Destroy(gameObject);
                return null;
            }

            GameObject placed = Instantiate(_piece.placedPrefab, transform.position, transform.rotation);
            placed.AddComponent<PlacedBuildPieceMarker>().pieceId = _piece.pieceId;
            _sfx?.PlaySfx(SfxKind.CraftChime, transform.position, 0.85f);
            _itemToastEvent?.Raise(new ItemToastPayload
            {
                item = _piece.cost != null && _piece.cost.Length > 0 ? _piece.cost[0].item : null,
                title = $"Built {_piece.displayName}",
                subtitle = "Blueprint Construction Complete",
                kind = ToastKind.Built
            });
            Destroy(gameObject);
            return placed;
        }

        public bool TryGetWorldBadge(out WorldBadgeSnapshot snapshot)
        {
            string name = _piece != null ? _piece.displayName : "Blueprint";
            snapshot = new WorldBadgeSnapshot
            {
                visible = true,
                worldPosition = transform.position + Vector3.up * 1.75f,
                title = $"Blueprint · {name} ({Mathf.RoundToInt((_progress != null ? _progress.Progress : 0f) * 100f)}%)",
                subtitle = _progress != null ? $"{_progress.GetSummaryText()} · [E] Deliver" : string.Empty,
                progress = _progress != null ? _progress.Progress : 0f,
                showProgress = true,
                accentColor = new Color(0.24f, 0.78f, 0.98f, 1f)
            };
            return true;
        }
    }
}
