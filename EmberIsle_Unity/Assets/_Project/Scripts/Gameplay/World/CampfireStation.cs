using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class CampfireStation : MonoBehaviour, IInteractable, IWarmthSource, IStationProvider, IWorldBadgeSource
    {
        private struct GrillSlot
        {
            public ItemDataSO item;
            public float elapsed;
            public GameObject visual;
            public Renderer[] renderers;
        }

        [Header("Campfire Tuning")]
        [SerializeField] private float _fuelRemainingSeconds = 90f;
        [SerializeField] private float _warmthRadius = 8.5f;
        [SerializeField] private float _warmthBonus = 18f;

        [Header("Visual Links")]
        [SerializeField] private Light _fireLight;
        [SerializeField] private ParticleSystem _flameParticles;
        [SerializeField] private ParticleSystem[] _extraFireSystems;
        [SerializeField] private Transform[] _grillAnchors;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private readonly GrillSlot[] _slots = new GrillSlot[3];
        private MaterialPropertyBlock _mpb;
        private Vector3 _baseLightLocalPos;
        private ISfxService _sfx;
        private float _sizzleTimer;

        public CraftingStationType StationType => _fuelRemainingSeconds > 0f ? CraftingStationType.Campfire : CraftingStationType.Hand;
        public bool IsWarmthActive => _fuelRemainingSeconds > 0f;
        public float WarmthRadius => _warmthRadius;
        public float WarmthBonus => _warmthBonus;
        public bool RepelsShadowStalkers => _fuelRemainingSeconds > 0f;
        public Vector3 Position => transform.position;

        public void Configure(Light fireLight, ParticleSystem flameParticles, Transform[] grillAnchors, float initialFuel = 90f, ParticleSystem[] extraFireSystems = null)
        {
            _fireLight = fireLight;
            _flameParticles = flameParticles;
            _extraFireSystems = extraFireSystems;
            _grillAnchors = grillAnchors;
            _fuelRemainingSeconds = initialFuel;
        }

        private void Awake()
        {
            _sfx = FindAnyObjectByType<AudioManager>();
            _mpb = new MaterialPropertyBlock();
            if (_fireLight != null) _baseLightLocalPos = _fireLight.transform.localPosition;
            UpdateFireVisuals();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool wasLit = IsWarmthActive;

            if (_fuelRemainingSeconds > 0f)
            {
                _fuelRemainingSeconds = Mathf.Max(0f, _fuelRemainingSeconds - dt);
                if (_fireLight != null)
                {
                    float t = Time.time;
                    float n1 = Mathf.PerlinNoise(t * 7.5f, 1.7f);
                    float n2 = Mathf.PerlinNoise(t * 16.0f, 5.3f);
                    float flicker = n1 * 0.7f + n2 * 0.3f;
                    _fireLight.intensity = 3.8f + flicker * 1.65f;
                    _fireLight.color = Color.Lerp(new Color(1.0f, 0.48f, 0.14f), new Color(1.0f, 0.68f, 0.28f), flicker);
                    _fireLight.transform.localPosition = _baseLightLocalPos + new Vector3(
                        (n1 - 0.5f) * 0.08f,
                        (n2 - 0.5f) * 0.06f,
                        (Mathf.PerlinNoise(t * 6.2f, 9.1f) - 0.5f) * 0.08f);
                }

                bool anyCooking = TickGrillSlots(dt);
                if (anyCooking)
                {
                    _sizzleTimer += dt;
                    if (_sizzleTimer >= 1.8f)
                    {
                        _sizzleTimer = 0f;
                        _sfx?.PlaySfx(SfxKind.MeatSizzle, transform.position, 0.45f);
                    }
                }
            }

            if (wasLit != IsWarmthActive)
            {
                UpdateFireVisuals();
            }
        }

        private bool TickGrillSlots(float dt)
        {
            bool anyCooking = false;
            for (int i = 0; i < _slots.Length; i++)
            {
                ItemDataSO item = _slots[i].item;
                if (item == null) continue;

                anyCooking = true;
                _slots[i].elapsed += dt;

                if (item.isCookable && item.cookedOutput != null)
                {
                    float progress = Mathf.Clamp01(_slots[i].elapsed / Mathf.Max(1f, item.cookSeconds));
                    TintSlotVisual(i, Color.Lerp(Color.white, new Color(0.95f, 0.68f, 0.4f), progress));

                    if (_slots[i].elapsed >= item.cookSeconds)
                    {
                        ReplaceSlotItem(i, item.cookedOutput);
                        _sfx?.PlaySfx(SfxKind.CookComplete, transform.position, 0.75f);
                    }
                }
                else if (item.burntOutput != null && item.burnAfterCookSeconds > 0f)
                {
                    float progress = Mathf.Clamp01(_slots[i].elapsed / item.burnAfterCookSeconds);
                    TintSlotVisual(i, Color.Lerp(Color.white, new Color(0.32f, 0.28f, 0.25f), progress));

                    if (_slots[i].elapsed >= item.burnAfterCookSeconds)
                    {
                        ReplaceSlotItem(i, item.burntOutput);
                    }
                }
            }
            return anyCooking;
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            ItemDataSO held = collector?.ActiveHeldItem;
            if (held != null && held.isCampfireFuel)
                return $"Add {held.displayName} (+{held.fuelBurnSeconds:0}s fuel)";
            if (held != null && held.isCookable && HasFreeGrillSlot())
                return $"Grill {held.displayName} on Fire";
            if (HasCookedOrAnyFoodSlot())
                return "Collect Cooked Food";
            return IsWarmthActive ? "Campfire (Burning)" : "Campfire (Unlit — Hold Wood/Stick)";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            return IsWarmthActive ? $"Fuel: {_fuelRemainingSeconds:0}s | Grill: {CountOccupiedSlots()}/3" : "Needs Wood or Stick Bundle";
        }

        public bool CanInteract(IItemCollector collector)
        {
            if (collector == null) return false;
            ItemDataSO held = collector.ActiveHeldItem;
            if (held != null && held.isCampfireFuel) return true;
            if (IsWarmthActive && held != null && held.isCookable && HasFreeGrillSlot()) return true;
            return CountOccupiedSlots() > 0;
        }

        public void Interact(IItemCollector collector)
        {
            if (collector == null) return;
            ItemDataSO held = collector.ActiveHeldItem;

            if (held != null && held.isCampfireFuel && collector.TryConsumeActiveItem(1))
            {
                _fuelRemainingSeconds += held.fuelBurnSeconds;
                _sfx?.PlaySfx(SfxKind.FireCrackle, transform.position, 0.8f);
                UpdateFireVisuals();
                return;
            }

            if (IsWarmthActive && held != null && held.isCookable && HasFreeGrillSlot() && collector.TryConsumeActiveItem(1))
            {
                PlaceInFreeSlot(held);
                _sfx?.PlaySfx(SfxKind.MeatSizzle, transform.position, 0.7f);
                return;
            }

            // Otherwise collect cooked (preferred) or first occupied grill slot
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].item != null && !_slots[i].item.isCookable)
                {
                    CollectSlot(i, collector);
                    return;
                }
            }
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].item != null)
                {
                    CollectSlot(i, collector);
                    return;
                }
            }
        }

        private bool HasFreeGrillSlot()
        {
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].item == null) return true;
            return false;
        }

        private bool HasCookedOrAnyFoodSlot() => CountOccupiedSlots() > 0;

        private int CountOccupiedSlots()
        {
            int count = 0;
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].item != null) count++;
            return count;
        }

        private void PlaceInFreeSlot(ItemDataSO item)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].item == null)
                {
                    ReplaceSlotItem(i, item);
                    return;
                }
            }
        }

        private void CollectSlot(int index, IItemCollector collector)
        {
            ItemDataSO item = _slots[index].item;
            if (item == null) return;
            if (collector.TryAddItem(item, 1))
            {
                ClearSlotVisual(index);
                _slots[index] = default;
            }
        }

        private void ReplaceSlotItem(int index, ItemDataSO newItem)
        {
            ClearSlotVisual(index);
            _slots[index].item = newItem;
            _slots[index].elapsed = 0f;

            if (newItem != null && newItem.worldPrefab != null && _grillAnchors != null && index < _grillAnchors.Length)
            {
                GameObject vis = Instantiate(newItem.worldPrefab, _grillAnchors[index], false);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localScale = Vector3.one * 0.7f;
                DestroyImmediateOrDisablePhysics(vis);
                _slots[index].visual = vis;
                _slots[index].renderers = vis.GetComponentsInChildren<Renderer>();
            }
        }

        private void ClearSlotVisual(int index)
        {
            if (_slots[index].visual != null)
            {
                Destroy(_slots[index].visual);
                _slots[index].visual = null;
                _slots[index].renderers = null;
            }
        }

        private void TintSlotVisual(int index, Color tint)
        {
            Renderer[] rends = _slots[index].renderers;
            if (rends == null || _mpb == null) return;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null)
                {
                    rends[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorId, tint);
                    rends[i].SetPropertyBlock(_mpb);
                }
            }
        }

        private static void DestroyImmediateOrDisablePhysics(GameObject vis)
        {
            foreach (Collider col in vis.GetComponentsInChildren<Collider>()) col.enabled = false;
            foreach (Rigidbody rb in vis.GetComponentsInChildren<Rigidbody>()) Destroy(rb);
            foreach (WorldItemPickup pick in vis.GetComponentsInChildren<WorldItemPickup>()) Destroy(pick);
        }

        private void UpdateFireVisuals()
        {
            bool lit = IsWarmthActive;
            if (_fireLight != null) _fireLight.enabled = lit;
            ToggleParticle(_flameParticles, lit);
            if (_extraFireSystems != null)
            {
                for (int i = 0; i < _extraFireSystems.Length; i++)
                {
                    ToggleParticle(_extraFireSystems[i], lit);
                }
            }
        }

        private static void ToggleParticle(ParticleSystem ps, bool lit)
        {
            if (ps == null) return;
            if (lit && !ps.isPlaying) ps.Play();
            else if (!lit && ps.isPlaying) ps.Stop();
        }

        public bool ForcePlaceGrillItemForTest(int slotIndex, ItemDataSO item, float elapsedSeconds)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length) return false;
            if (item == null)
            {
                _slots[slotIndex].item = null;
                _slots[slotIndex].elapsed = 0f;
                ClearSlotVisual(slotIndex);
                return true;
            }
            if (_fuelRemainingSeconds < 60f) _fuelRemainingSeconds = 75f;
            ReplaceSlotItem(slotIndex, item);
            _slots[slotIndex].elapsed = elapsedSeconds;
            UpdateFireVisuals();
            return true;
        }

        public bool TryGetWorldBadge(out WorldBadgeSnapshot snapshot)
        {
            int occupied = CountOccupiedSlots();
            float maxProgress = 0f;
            string cookNote = string.Empty;
            WorldBadgeCookSlot s0 = BuildCookSlot(0, ref maxProgress, ref cookNote);
            WorldBadgeCookSlot s1 = BuildCookSlot(1, ref maxProgress, ref cookNote);
            WorldBadgeCookSlot s2 = BuildCookSlot(2, ref maxProgress, ref cookNote);

            bool anyWarning = s0.isBurningWarning || s1.isBurningWarning || s2.isBurningWarning;
            snapshot = new WorldBadgeSnapshot
            {
                visible = true,
                worldPosition = transform.position + Vector3.up * 1.62f,
                title = IsWarmthActive ? $"Campfire · Fuel {_fuelRemainingSeconds:0}s" : "Campfire (Unlit)",
                subtitle = occupied > 0 ? $"Grill {occupied}/3{cookNote}" : (IsWarmthActive ? "Hold Raw Meat/Fish or Wood [E]" : "Add Wood or Stick Bundle [E]"),
                progress = occupied > 0 ? maxProgress : Mathf.Clamp01(_fuelRemainingSeconds / 120f),
                showProgress = IsWarmthActive || occupied > 0,
                accentColor = anyWarning
                    ? new Color(0.98f, 0.34f, 0.28f, 1f)
                    : (IsWarmthActive ? new Color(1.0f, 0.58f, 0.20f, 1f) : new Color(0.62f, 0.68f, 0.75f, 1f)),
                showCookingSlots = true,
                slot0 = s0,
                slot1 = s1,
                slot2 = s2,
                fuelRatio = Mathf.Clamp01(_fuelRemainingSeconds / 120f),
                fuelLabel = IsWarmthActive ? $"FUEL {_fuelRemainingSeconds:0}s" : "UNLIT"
            };
            return true;
        }

        private WorldBadgeCookSlot BuildCookSlot(int idx, ref float maxProgress, ref string cookNote)
        {
            ItemDataSO sItem = _slots[idx].item;
            if (sItem == null) return default;

            var cs = new WorldBadgeCookSlot { occupied = true, item = sItem };
            if (sItem.isCookable && sItem.cookSeconds > 0f)
            {
                cs.progress = Mathf.Clamp01(_slots[idx].elapsed / sItem.cookSeconds);
                cs.isReady = false;
                cs.isBurningWarning = false;
                if (cs.progress >= maxProgress)
                {
                    maxProgress = cs.progress;
                    cookNote = $" · Grilling {sItem.displayName} {Mathf.RoundToInt(cs.progress * 100f)}%";
                }
            }
            else if (sItem.burntOutput != null && sItem.burnAfterCookSeconds > 0f)
            {
                cs.progress = Mathf.Clamp01(_slots[idx].elapsed / sItem.burnAfterCookSeconds);
                cs.isReady = true;
                cs.isBurningWarning = cs.progress >= 0.45f;
                maxProgress = 1f;
                cookNote = cs.isBurningWarning ? $" · {sItem.displayName} BURNING!" : $" · {sItem.displayName} Ready!";
            }
            else
            {
                cs.progress = 1f;
                cs.isReady = false;
                cs.isBurningWarning = false;
                maxProgress = 1f;
            }
            return cs;
        }
    }
}
