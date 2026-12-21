using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class CoastalFishingController : MonoBehaviour
    {
        private enum FishingState
        {
            Idle = 0,
            WaitingForBite = 1,
            Biting = 2
        }

        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private Transform _rodTipSocket;
        [SerializeField] private ItemDataSO _coastalTrout;
        [SerializeField] private ItemDataSO _lagoonPerch;
        [SerializeField] private ItemDataSO[] _catchableCatalog;
        [SerializeField] private ItemToastEventChannelSO _itemToastEvent;

        private PlayerInputReader _input;
        private PlayerSurvivalController _player;
        private FirstPersonController _fps;
        private CharacterAppearanceSync _characterSync;
        private ViewmodelRigController _viewmodelRig;
        private GameSessionManager _session;
        private DayNightController _dayNight;
        private ISfxService _sfx;
        private ImpactVfxManager _vfx;
        private readonly Dictionary<string, ItemDataSO> _catchableLookup = new Dictionary<string, ItemDataSO>(64);

        private FishingState _state = FishingState.Idle;
        private float _stateTimer;
        private Vector3 _bobberPos;
        private bool _isDeepCast;
        private GameObject _bobberGo;
        private LineRenderer _lineRenderer;

        public bool IsCasting => _state != FishingState.Idle;
        public bool IsBiting => _state == FishingState.Biting;

        public void Configure(
            Transform cameraTransform,
            Transform rodTipSocket,
            ItemDataSO coastalTrout,
            ItemDataSO lagoonPerch,
            ItemToastEventChannelSO itemToastEvent = null,
            ItemDataSO[] catchableCatalog = null)
        {
            _cameraTransform = cameraTransform;
            _rodTipSocket = rodTipSocket;
            _coastalTrout = coastalTrout;
            _lagoonPerch = lagoonPerch;
            _itemToastEvent = itemToastEvent;
            _catchableCatalog = catchableCatalog;
            RebuildCatchableLookup();
        }

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _player = GetComponent<PlayerSurvivalController>();
            _fps = GetComponent<FirstPersonController>();
            _characterSync = GetComponent<CharacterAppearanceSync>();
            _viewmodelRig = GetComponent<ViewmodelRigController>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _dayNight = FindAnyObjectByType<DayNightController>();
            _sfx = FindAnyObjectByType<AudioManager>();
            _vfx = FindAnyObjectByType<ImpactVfxManager>();
            RebuildCatchableLookup();
            EnsureVisuals();
        }

        private void RebuildCatchableLookup()
        {
            _catchableLookup.Clear();
            if (_coastalTrout != null && !string.IsNullOrEmpty(_coastalTrout.itemId)) _catchableLookup[_coastalTrout.itemId] = _coastalTrout;
            if (_lagoonPerch != null && !string.IsNullOrEmpty(_lagoonPerch.itemId)) _catchableLookup[_lagoonPerch.itemId] = _lagoonPerch;
            if (_catchableCatalog == null) return;
            for (int i = 0; i < _catchableCatalog.Length; i++)
            {
                ItemDataSO item = _catchableCatalog[i];
                if (item != null && !string.IsNullOrEmpty(item.itemId))
                {
                    _catchableLookup[item.itemId] = item;
                }
            }
        }

        private void Update()
        {
            if (_player == null || _input == null) return;
            if (_session != null && _session.IsInventoryOrPauseOpen)
            {
                if (IsCasting) CancelCast();
                return;
            }

            ItemDataSO held = _player.ActiveHeldItem;
            bool holdingRod = held != null && held.isFishingRod;
            if (!holdingRod)
            {
                if (IsCasting) CancelCast();
                return;
            }

            if (_input.SecondaryPressed && IsCasting)
            {
                CancelCast();
                return;
            }

            if (_input.PrimaryPressed)
            {
                HandlePrimaryPress();
            }

            TickState(Time.deltaTime);
            UpdateVisualLine();
        }

        private void HandlePrimaryPress()
        {
            switch (_state)
            {
                case FishingState.Idle:
                    TryCastLine();
                    break;
                case FishingState.WaitingForBite:
                    _player?.ShowToast("Reeled in too early!");
                    CancelCast();
                    _characterSync?.TriggerThirdPersonAction(SurvivalActionAnim.FishReel);
                    _viewmodelRig?.TriggerActionSwing(SurvivalActionAnim.FishReel);
                    break;
                case FishingState.Biting:
                    ReelInCatch();
                    break;
            }
        }

        private void TryCastLine()
        {
            if (_cameraTransform == null) return;

            bool foundWater = false;
            Vector3 castSpot = Vector3.zero;
            float foundDepthY = 0f;
            for (float dist = 4.0f; dist <= 14.0f; dist += 1.0f)
            {
                Vector3 sample = transform.position + _cameraTransform.forward * dist;
                float groundY = IslandTopology.SampleHeight(sample.x, sample.z);
                if (groundY < 0.08f)
                {
                    castSpot = new Vector3(sample.x, 0.04f, sample.z);
                    foundDepthY = groundY;
                    foundWater = true;
                    break;
                }
            }

            if (!foundWater)
            {
                _player?.ShowToast("Face coastal ocean or Emerald Lagoon water to cast!");
                return;
            }

            if (_fps != null && _fps.IsSitting) _fps.SetSitting(false);
            float luck = _player != null ? _player.Vitals.Nutrition.GetBuffTotal(FoodBuffType.AnglerLuck) : 0f;
            _bobberPos = castSpot;
            _isDeepCast = foundDepthY <= -0.75f;
            _state = FishingState.WaitingForBite;
            _stateTimer = Random.Range(3.0f, 5.0f) * Mathf.Clamp(1.0f - luck * 0.65f, 0.45f, 1.0f);
            _characterSync?.TriggerThirdPersonAction(SurvivalActionAnim.FishCast);
            _viewmodelRig?.TriggerActionSwing(SurvivalActionAnim.FishCast);
            _characterSync?.SetThirdPersonFishingWait(true);
            _sfx?.PlaySfx(SfxKind.WaterSplash, _bobberPos, 0.75f);
            _vfx?.PlayImpact(ImpactVfxKind.TreeFallDust, _bobberPos, Vector3.up);
            _player?.ShowToast(_isDeepCast ? "Deep-water cast... wait for a bite!" : "Line cast... wait for a bite!");
        }

        private void TickState(float dt)
        {
            if (_state == FishingState.Idle) return;

            if (Vector3.Distance(transform.position, _bobberPos) > 16.5f)
            {
                CancelCast();
                return;
            }

            _stateTimer -= dt;
            if (_state == FishingState.WaitingForBite && _stateTimer <= 0f)
            {
                _state = FishingState.Biting;
                _stateTimer = 2.6f;
                _sfx?.PlaySfx(SfxKind.WaterSplash, _bobberPos, 0.95f);
                _vfx?.PlayImpact(ImpactVfxKind.TreeFallDust, _bobberPos, Vector3.up);
                _player?.ShowToast("FISH ON! Click [LMB] to reel in!");
            }
            else if (_state == FishingState.Biting && _stateTimer <= 0f)
            {
                _player?.ShowToast("The fish slipped away...");
                CancelCast();
            }
        }

        private void ReelInCatch()
        {
            ItemDataSO fish = ResolveCatchForPosition(_bobberPos);
            if (fish != null && _player != null && _player.TryAddItem(fish, 1))
            {
                _sfx?.PlaySfx(SfxKind.PickupPop, transform.position, 0.85f);
                _itemToastEvent?.Raise(new ItemToastPayload
                {
                    item = fish,
                    title = $"Caught {fish.displayName}!",
                    subtitle = "Grill over a Campfire or cook Hearty Stew",
                    kind = ToastKind.CaughtFish
                });
            }
            CancelCast();
            _characterSync?.TriggerThirdPersonAction(SurvivalActionAnim.FishReel);
            _viewmodelRig?.TriggerActionSwing(SurvivalActionAnim.FishReel);
        }

        public ItemDataSO ResolveCatchForPosition(Vector3 worldPos)
        {
            RegionId reg = IslandRegionCatalog.GetRegionAt(worldPos).id;
            bool isNight = _dayNight != null && _dayNight.IsNight;
            float luck = _player != null ? _player.Vitals.Nutrition.GetBuffTotal(FoodBuffType.AnglerLuck) : 0f;
            float depthY = IslandTopology.SampleHeight(worldPos.x, worldPos.z);
            bool deep = _isDeepCast || depthY <= -0.75f;
            string fishId = FishingRegionResolver.ResolveWeightedCatchId(reg, deep, isNight, luck, Random.value);
            if (_catchableLookup.TryGetValue(fishId, out ItemDataSO matched) && matched != null)
            {
                return matched;
            }

            string fallbackId = FishingRegionResolver.ResolveFishId(reg);
            if (fallbackId == "LagoonPerch" && _lagoonPerch != null) return _lagoonPerch;
            return _coastalTrout != null ? _coastalTrout : _lagoonPerch;
        }

        public void CancelCast()
        {
            _state = FishingState.Idle;
            _stateTimer = 0f;
            _characterSync?.SetThirdPersonFishingWait(false);
            if (_bobberGo != null) _bobberGo.SetActive(false);
            if (_lineRenderer != null) _lineRenderer.enabled = false;
        }

        private void EnsureVisuals()
        {
            if (_bobberGo == null)
            {
                _bobberGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _bobberGo.name = "FishingBobber";
                Destroy(_bobberGo.GetComponent<Collider>());
                _bobberGo.transform.localScale = Vector3.one * 0.16f;
                Renderer r = _bobberGo.GetComponent<Renderer>();
                if (r != null)
                {
                    Shader bobberShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    if (bobberShader != null)
                    {
                        Material mat = new Material(bobberShader);
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.92f, 0.24f, 0.18f, 1f));
                        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.92f, 0.24f, 0.18f, 1f));
                        r.sharedMaterial = mat;
                    }
                }
                _bobberGo.SetActive(false);
            }

            if (_lineRenderer == null)
            {
                _lineRenderer = gameObject.AddComponent<LineRenderer>();
                _lineRenderer.positionCount = 2;
                _lineRenderer.startWidth = 0.012f;
                _lineRenderer.endWidth = 0.008f;
                Shader lineShader = Shader.Find("Universal Render Pipeline/Unlit")
                    ?? Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Sprites/Default");
                if (lineShader != null)
                {
                    Material lineMat = new Material(lineShader);
                    if (lineMat.HasProperty("_BaseColor")) lineMat.SetColor("_BaseColor", new Color(0.86f, 0.88f, 0.90f, 0.9f));
                    if (lineMat.HasProperty("_Color")) lineMat.SetColor("_Color", new Color(0.86f, 0.88f, 0.90f, 0.9f));
                    _lineRenderer.sharedMaterial = lineMat;
                }
                _lineRenderer.enabled = false;
            }
        }

        private void UpdateVisualLine()
        {
            if (_state == FishingState.Idle) return;

            float bobOffset = _state == FishingState.Biting
                ? Mathf.Sin(Time.time * 24f) * 0.08f - 0.05f
                : Mathf.Sin(Time.time * 3.2f) * 0.03f;

            Vector3 bobPos = _bobberPos + new Vector3(0f, bobOffset, 0f);
            if (_bobberGo != null)
            {
                if (!_bobberGo.activeSelf) _bobberGo.SetActive(true);
                _bobberGo.transform.position = bobPos;
            }

            if (_lineRenderer != null)
            {
                if (!_lineRenderer.enabled) _lineRenderer.enabled = true;
                Vector3 tip = _rodTipSocket != null
                    ? _rodTipSocket.position + _rodTipSocket.forward * 0.55f + Vector3.up * 0.35f
                    : (_cameraTransform != null ? _cameraTransform.position + _cameraTransform.forward * 0.7f : transform.position + Vector3.up * 1.4f);
                _lineRenderer.SetPosition(0, tip);
                _lineRenderer.SetPosition(1, bobPos);
            }
        }
    }
}
