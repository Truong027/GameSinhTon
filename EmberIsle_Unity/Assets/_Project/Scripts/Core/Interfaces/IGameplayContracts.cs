using UnityEngine;

namespace EmberIsle.Core
{
    public interface IInteractable
    {
        string GetPromptLabel(IItemCollector collector);
        string GetPromptSubLabel(IItemCollector collector);
        bool CanInteract(IItemCollector collector);
        void Interact(IItemCollector collector);
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, ItemDataSO weaponOrTool);
    }

    public interface IWarmthSource
    {
        bool IsWarmthActive { get; }
        float WarmthRadius { get; }
        float WarmthBonus { get; }
        bool RepelsShadowStalkers { get; }
        Vector3 Position { get; }
    }

    public interface IItemCollector
    {
        InventoryModel Inventory { get; }
        ItemDataSO ActiveHeldItem { get; }
        bool TryConsumeActiveItem(int amount);
        bool TryAddItem(ItemDataSO item, int count, float durabilityOverride = -1f);
        void RestoreFromConsumable(ItemDataSO item);
        void BindRespawnPoint(Vector3 worldPos);
        void OpenNarrativeKnot(string knotName);
    }

    public interface ISfxService
    {
        void PlaySfx(SfxKind kind, Vector3 worldPos, float volume = 0.85f);
        void PlayUiSfx(SfxKind kind, float volume = 0.7f);
    }

    public interface IWorldBadgeSource
    {
        bool TryGetWorldBadge(out WorldBadgeSnapshot snapshot);
    }
}
