using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Complete 4-phase polished fishing loop (0 B/frame steady GC):
    /// 1. Casting (0.42s): parabolic bobber flight from rod tip -> splash landing
    /// 2. Waiting (3-5s): sculpted red/white/cork/quill bobber riding exact Gerstner waves + 12-seg catenary line
    /// 3. Biting (2.8s): sharp underwater plunge, taut quivering line, rod-tip tremor in 1P & 3P
    /// 4. Reeling (0.60s): rhythmic reel crank + visible 3D flopping caught fish arcing into player's hands!
    /// Works seamlessly across the 8km world and directly from BoatController decks.
    /// </summary>
    public sealed class CoastalFishingController : MonoBehaviour
    {
        private const float CastDuration = 0.42f;
        private const float ReelDuration = 0.60f;
        private const float BiteWindowDuration = 2.8f;
        private const int LineSegmentCount = 16;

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
        private WorldChunkManager _chunkManager;
        private FloatingOriginManager _floatingOrigin;
        private ISfxService _sfx;
        private ImpactVfxManager _vfx;
        private readonly Dictionary<string, ItemDataSO> _catchableLookup = new Dictionary<string, ItemDataSO>(64);
        private readonly Vector3[] _linePoints = new Vector3[LineSegmentCount];
        private readonly Vector3[] _verletPos = new Vector3[LineSegmentCount];
        private readonly Vector3[] _verletPrev = new Vector3[LineSegmentCount];
        private bool _verletInitialized;

        private FishingVisualPhase _phase = FishingVisualPhase.None;
        private float _stateTimer;
        private float _biteSplashAccum;
        private Vector3 _castStartLocalPos;
        private Vector3 _bobberWorldPos;
        private Vector3 _reelStartLocalPos;
        private bool _isDeepCast;
        private bool _isAquiferCast;
        private ItemDataSO _pendingCaughtFish;
        private GameObject _bobberGo;
        private GameObject _caughtFishArcGo;
        private LineRenderer _lineRenderer;
        private ParticleSystem _splashPs;

        public FishingVisualPhase CurrentVisualPhase => _phase;
        public bool IsCasting => _phase != FishingVisualPhase.None;
        public bool IsBiting => _phase == FishingVisualPhase.Biting;
        public bool IsReeling => _phase == FishingVisualPhase.Reeling;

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
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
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
                if (IsCasting && _phase != FishingVisualPhase.Reeling) CancelCast();
                return;
            }

            ItemDataSO held = _player.ActiveHeldItem;
            bool holdingRod = held != null && held.isFishingRod;
            if (!holdingRod)
            {
                if (IsCasting) CancelCast();
                return;
            }

            if (_input.SecondaryPressed && IsCasting && _phase != FishingVisualPhase.Reeling)
            {
                CancelCast();
                return;
            }

            if (_input.PrimaryPressed)
            {
                HandlePrimaryPress();
            }

            TickState(Time.deltaTime);
            UpdateVisualLineAndProps();
        }

        private void HandlePrimaryPress()
        {
            switch (_phase)
            {
                case FishingVisualPhase.None:
                    TryCastLine();
                    break;
                case FishingVisualPhase.Waiting:
                    _player?.ShowToast("Reeled in too early!");
                    CancelCast();
                    _viewmodelRig?.TriggerActionSwing(SurvivalActionAnim.FishReel);
                    _characterSync?.TriggerThirdPersonAction(SurvivalActionAnim.FishReel);
                    break;
                case FishingVisualPhase.Biting:
                    BeginReelCatch();
                    break;
            }
        }

        public bool TryCastLine()
        {
            if (_cameraTransform == null) return false;

            bool foundWater = false;
            Vector3 castSpotLocal = Vector3.zero;
            float foundDepthY = 0f;
            bool foundAquifer = false;
            int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;

            float minDist = (_fps != null && _fps.IsOnBoat) ? 4.8f : 3.5f;
            for (float dist = minDist; dist <= 14.5f; dist += 1.0f)
            {
                Vector3 fwd = _cameraTransform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = transform.forward;
                fwd.Normalize();

                Vector3 sample = transform.position + fwd * dist;
                Vector3 wSample = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(sample) : sample;
                float groundY = WorldDensitySampler.SampleSurfaceHeight(wSample.x, wSample.z, seed);
                bool isAquifer = _chunkManager != null && _chunkManager.IsSubmergedAtLocal(new Vector3(sample.x, sample.y - 1.5f, sample.z));
                if (groundY < 0.08f || isAquifer)
                {
                    castSpotLocal = new Vector3(sample.x, isAquifer && groundY >= 0.08f ? sample.y - 1.5f : IslandTopology.WaterLevel, sample.z);
                    foundDepthY = isAquifer && groundY >= 0.08f ? -1.5f : groundY;
                    foundAquifer = isAquifer && groundY >= 0.08f;
                    foundWater = true;
                    break;
                }
            }

            if (!foundWater)
            {
                _player?.ShowToast("Face coastal ocean, swamp, lagoon, or underground water to cast!");
                return false;
            }

            if (_fps != null && _fps.IsSitting && !_fps.IsOnBoat) _fps.SetSitting(false);

            _castStartLocalPos = ResolveRodTipLocalPos();
            _bobberWorldPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(castSpotLocal) : castSpotLocal;
            _isDeepCast = foundDepthY <= -0.75f;
            _isAquiferCast = foundAquifer;
            _phase = FishingVisualPhase.Casting;
            _stateTimer = CastDuration;
            _biteSplashAccum = 0f;
            _verletInitialized = false;

            _viewmodelRig?.SetFishingPhase(FishingVisualPhase.Casting);
            _characterSync?.SetThirdPersonFishingPhase(FishingVisualPhase.Casting);
            _player?.ShowToast(_isDeepCast ? "Casting deep-water line..." : "Casting line...");
            return true;
        }

        public void ForceTriggerBiteForTest()
        {
            if (_phase == FishingVisualPhase.Casting || _phase == FishingVisualPhase.Waiting)
            {
                EnterBitingPhase();
            }
        }

        public void ForceBeginReelForTest()
        {
            if (_phase == FishingVisualPhase.Biting)
            {
                BeginReelCatch();
            }
        }

        private void EnterBitingPhase()
        {
            _phase = FishingVisualPhase.Biting;
            _stateTimer = BiteWindowDuration;
            _biteSplashAccum = 0f;
            Vector3 bobLocal = _floatingOrigin != null ? _floatingOrigin.ToLocalPosition(_bobberWorldPos) : _bobberWorldPos;
            _sfx?.PlaySfx(SfxKind.WaterSplash, bobLocal, 0.95f);
            PlayWaterSplash(bobLocal, 16);
            _viewmodelRig?.SetFishingPhase(FishingVisualPhase.Biting);
            _characterSync?.SetThirdPersonFishingPhase(FishingVisualPhase.Biting);
            _player?.ShowToast("FISH ON! Click [LMB] to reel in!");
        }

        private void BeginReelCatch()
        {
            Vector3 bobLocal = _floatingOrigin != null ? _floatingOrigin.ToLocalPosition(_bobberWorldPos) : _bobberWorldPos;
            _pendingCaughtFish = ResolveCatchForPosition(bobLocal);
            _reelStartLocalPos = bobLocal;
            _phase = FishingVisualPhase.Reeling;
            _stateTimer = ReelDuration;

            _sfx?.PlaySfx(SfxKind.WaterSplash, bobLocal, 0.88f);
            PlayWaterSplash(bobLocal, 20);
            _viewmodelRig?.SetFishingPhase(FishingVisualPhase.Reeling);
            _characterSync?.SetThirdPersonFishingPhase(FishingVisualPhase.Reeling);

            SpawnCaughtFishArcVisual(_pendingCaughtFish, bobLocal);
        }

        private void CompleteReelCatch()
        {
            ItemDataSO fish = _pendingCaughtFish;
            _pendingCaughtFish = null;
            DestroyCaughtFishArcVisual();

            if (fish != null && _player != null && _player.TryAddItem(fish, 1))
            {
                int baitSlot = FindBestBaitSlot(_player.Inventory, out _);
                if (baitSlot >= 0)
                {
                    _player.Inventory.RemoveFromSlot(baitSlot, 1);
                }
                _sfx?.PlaySfx(SfxKind.PickupPop, transform.position, 0.85f);
                _itemToastEvent?.Raise(new ItemToastPayload
                {
                    item = fish,
                    title = $"Caught {fish.displayName}!",
                    subtitle = "Grill over a Campfire or cook in Cooking Pot",
                    kind = ToastKind.CaughtFish
                });
            }

            _phase = FishingVisualPhase.None;
            _stateTimer = 0f;
            _verletInitialized = false;
            _viewmodelRig?.SetFishingPhase(FishingVisualPhase.None);
            _characterSync?.SetThirdPersonFishingPhase(FishingVisualPhase.None);
            if (_bobberGo != null) _bobberGo.SetActive(false);
            if (_lineRenderer != null) _lineRenderer.enabled = false;
        }

        private static int FindBestBaitSlot(InventoryModel inv, out float bestBonus)
        {
            bestBonus = 0f;
            int bestIdx = -1;
            if (inv == null) return -1;
            int n = inv.SlotCount;
            for (int i = 0; i < n; i++)
            {
                ItemStack st = inv.GetSlot(i);
                if (st.item != null && st.count > 0 && st.item.isFishingBait && st.item.baitLuckBonus >= bestBonus)
                {
                    bestBonus = st.item.baitLuckBonus;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private void TickState(float dt)
        {
            if (_phase == FishingVisualPhase.None) return;

            Vector3 bobLocal = _floatingOrigin != null ? _floatingOrigin.ToLocalPosition(_bobberWorldPos) : _bobberWorldPos;
            if (_phase != FishingVisualPhase.Reeling && Vector3.Distance(transform.position, bobLocal) > 19.5f)
            {
                CancelCast();
                return;
            }

            _stateTimer -= dt;
            if (_phase == FishingVisualPhase.Casting)
            {
                if (_stateTimer <= 0f)
                {
                    float luck = _player != null ? _player.Vitals.Nutrition.GetBuffTotal(FoodBuffType.AnglerLuck) : 0f;
                    if (_player != null) { FindBestBaitSlot(_player.Inventory, out float baitB); luck += baitB * 0.6f; }
                    ItemDataSO held = _player != null ? _player.ActiveHeldItem : null;
                    float rodSpeedBonus = held != null ? Mathf.Clamp(held.fishingBiteSpeedBonus, 0f, 0.55f) : 0f;
                    _phase = FishingVisualPhase.Waiting;
                    _stateTimer = Random.Range(2.8f, 4.6f) * Mathf.Clamp(1.0f - luck * 0.65f - rodSpeedBonus, 0.30f, 1.0f);
                    _viewmodelRig?.SetFishingPhase(FishingVisualPhase.Waiting);
                    _characterSync?.SetThirdPersonFishingPhase(FishingVisualPhase.Waiting);
                    _sfx?.PlaySfx(SfxKind.WaterSplash, bobLocal, 0.78f);
                    PlayWaterSplash(bobLocal, 14);
                }
            }
            else if (_phase == FishingVisualPhase.Waiting)
            {
                if (_stateTimer <= 0f)
                {
                    EnterBitingPhase();
                }
            }
            else if (_phase == FishingVisualPhase.Biting)
            {
                _biteSplashAccum += dt;
                if (_biteSplashAccum >= 0.65f)
                {
                    _biteSplashAccum = 0f;
                    _sfx?.PlaySfx(SfxKind.WaterSplash, bobLocal, 0.62f);
                    PlayWaterSplash(bobLocal, 10);
                }
                if (_stateTimer <= 0f)
                {
                    _player?.ShowToast("The fish slipped away...");
                    CancelCast();
                }
            }
            else if (_phase == FishingVisualPhase.Reeling)
            {
                if (_stateTimer <= 0f)
                {
                    CompleteReelCatch();
                }
            }
        }

        public ItemDataSO ResolveCatchForPosition(Vector3 localPos)
        {
            Vector3 wPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(localPos) : localPos;
            int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
            BiomeSample bio = BiomeFieldSampler.Sample(wPos.x, wPos.z, seed);
            RegionId reg = MapBiomeToRegion(bio.biome, wPos);
            bool isNight = _dayNight != null && _dayNight.IsNight;
            float luck = _player != null ? _player.Vitals.Nutrition.GetBuffTotal(FoodBuffType.AnglerLuck) : 0f;
            if (_player != null) { FindBestBaitSlot(_player.Inventory, out float baitB); luck += baitB; }
            ItemDataSO held = _player != null ? _player.ActiveHeldItem : null;
            if (held != null) luck += held.fishingRareLuckBonus;
            float depthY = WorldDensitySampler.SampleSurfaceHeight(wPos.x, wPos.z, seed);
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

        private static RegionId MapBiomeToRegion(OpenWorldBiome biome, Vector3 wPos)
        {
            switch (biome)
            {
                case OpenWorldBiome.Swamp: return RegionId.EmeraldLagoon;
                case OpenWorldBiome.TropicalCoast: return RegionId.ShipwreckReef;
                case OpenWorldBiome.DarkCursedLand: return RegionId.AshenCaldera;
                case OpenWorldBiome.SacredHeavenLand: return RegionId.EmeraldLagoon;
                case OpenWorldBiome.HighlandPeaks: return RegionId.SignalCliffs;
                default: return IslandRegionCatalog.GetRegionAt(wPos).id;
            }
        }

        public void CancelCast()
        {
            _phase = FishingVisualPhase.None;
            _stateTimer = 0f;
            _verletInitialized = false;
            _pendingCaughtFish = null;
            DestroyCaughtFishArcVisual();
            _viewmodelRig?.SetFishingPhase(FishingVisualPhase.None);
            _characterSync?.SetThirdPersonFishingPhase(FishingVisualPhase.None);
            if (_bobberGo != null) _bobberGo.SetActive(false);
            if (_lineRenderer != null) _lineRenderer.enabled = false;
        }

        private Vector3 ResolveRodTipLocalPos()
        {
            // Exact Blender build_fishing_rod() tip: (0, -0.32, 0.88) -> Unity (0, +0.88, +0.32)
            bool isFp = _fps == null || _fps.CurrentViewMode == CameraViewMode.FirstPerson;
            if (!isFp && _characterSync != null)
            {
                return _characterSync.GetThirdPersonItemTipWorldPosition(0.32f, 0.88f);
            }
            if (_viewmodelRig != null)
            {
                return _viewmodelRig.GetActiveItemTipWorldPosition(0.32f, 0.88f);
            }
            return _rodTipSocket != null
                ? _rodTipSocket.position + _rodTipSocket.up * 0.88f + _rodTipSocket.forward * 0.32f
                : (_cameraTransform != null ? _cameraTransform.position + _cameraTransform.forward * 0.7f : transform.position + Vector3.up * 1.4f);
        }

        private void PlayWaterSplash(Vector3 worldPos, int count)
        {
            if (_splashPs == null)
            {
                var go = new GameObject("FishingWaterSplashVfx");
                _splashPs = go.AddComponent<ParticleSystem>();
                var main = _splashPs.main;
                main.playOnAwake = false;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                main.startColor = new Color(0.86f, 0.96f, 1.0f, 0.82f);
                main.gravityModifier = 0.85f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = _splashPs.emission;
                em.enabled = false;
                var shape = _splashPs.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 36f;
                shape.radius = 0.12f;
                go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                var pr = go.GetComponent<ParticleSystemRenderer>();
                Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (s != null)
                {
                    var m = new Material(s);
                    var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                    for (int y = 0; y < 32; y++)
                    {
                        float dy = (y + 0.5f) / 16f - 1f;
                        for (int x = 0; x < 32; x++)
                        {
                            float dx = (x + 0.5f) / 16f - 1f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            float a = Mathf.Clamp01(1f - d);
                            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                        }
                    }
                    tex.Apply(false, true);
                    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                    if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.88f, 0.96f, 1.0f, 0.78f));
                    if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                    m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.renderQueue = 3000;
                    pr.sharedMaterial = m;
                }
            }
            _splashPs.transform.position = worldPos + Vector3.up * 0.04f;
            _splashPs.Emit(count);
        }

        private void EnsureVisuals()
        {
            if (_bobberGo == null)
            {
                _bobberGo = BuildFishingBobberVisual();
                _bobberGo.SetActive(false);
            }

            if (_lineRenderer == null)
            {
                _lineRenderer = gameObject.AddComponent<LineRenderer>();
                _lineRenderer.positionCount = LineSegmentCount;
                _lineRenderer.startWidth = 0.011f;
                _lineRenderer.endWidth = 0.008f;
                _lineRenderer.numCapVertices = 2;
                Shader lineShader = Shader.Find("Universal Render Pipeline/Unlit")
                    ?? Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Sprites/Default");
                if (lineShader != null)
                {
                    Material lineMat = new Material(lineShader);
                    Color col = new Color(0.90f, 0.92f, 0.94f, 0.92f);
                    if (lineMat.HasProperty("_BaseColor")) lineMat.SetColor("_BaseColor", col);
                    if (lineMat.HasProperty("_Color")) lineMat.SetColor("_Color", col);
                    _lineRenderer.sharedMaterial = lineMat;
                }
                _lineRenderer.enabled = false;
            }
        }

        private static GameObject BuildFishingBobberVisual()
        {
            var root = new GameObject("FishingBobber");
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material MakeMat(Color c, float smooth)
            {
                var m = new Material(s);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                return m;
            }

            void AddPart(PrimitiveType pt, string n, Vector3 lp, Vector3 sc, Material m)
            {
                var go = GameObject.CreatePrimitive(pt);
                go.name = n;
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = lp;
                go.transform.localScale = sc;
                var r = go.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = m;
            }

            Material whiteMat = MakeMat(new Color(0.96f, 0.95f, 0.90f), 0.35f);
            Material redMat = MakeMat(new Color(0.92f, 0.18f, 0.14f), 0.42f);
            Material corkMat = MakeMat(new Color(0.72f, 0.56f, 0.36f), 0.18f);
            Material tipMat = MakeMat(new Color(1.0f, 0.62f, 0.10f), 0.45f);
            Material metalMat = MakeMat(new Color(0.55f, 0.58f, 0.62f), 0.72f);

            AddPart(PrimitiveType.Sphere, "BellyWhite", new Vector3(0f, -0.025f, 0f), new Vector3(0.14f, 0.11f, 0.14f), whiteMat);
            AddPart(PrimitiveType.Sphere, "TopRed", new Vector3(0f, 0.025f, 0f), new Vector3(0.142f, 0.105f, 0.142f), redMat);
            AddPart(PrimitiveType.Cylinder, "CorkRing", new Vector3(0f, 0.0f, 0f), new Vector3(0.152f, 0.014f, 0.152f), corkMat);
            AddPart(PrimitiveType.Cylinder, "AntennaQuill", new Vector3(0f, 0.14f, 0f), new Vector3(0.016f, 0.11f, 0.016f), whiteMat);
            AddPart(PrimitiveType.Sphere, "TipOrange", new Vector3(0f, 0.25f, 0f), new Vector3(0.036f, 0.036f, 0.036f), tipMat);
            AddPart(PrimitiveType.Sphere, "LeadEyelet", new Vector3(0f, -0.09f, 0f), new Vector3(0.032f, 0.032f, 0.032f), metalMat);
            return root;
        }

        private void SpawnCaughtFishArcVisual(ItemDataSO fish, Vector3 startLocal)
        {
            DestroyCaughtFishArcVisual();
            if (fish != null && fish.worldPrefab != null)
            {
                _caughtFishArcGo = Instantiate(fish.worldPrefab, startLocal, Quaternion.identity);
                _caughtFishArcGo.name = "CaughtFishArcVisual";
                foreach (var mk in _caughtFishArcGo.GetComponentsInChildren<WorldItemPickup>(true)) DestroyImmediate(mk);
                foreach (var rb in _caughtFishArcGo.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
                foreach (var c in _caughtFishArcGo.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
                _caughtFishArcGo.transform.localScale = Vector3.one * 2.15f;
            }
            else
            {
                _caughtFishArcGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                _caughtFishArcGo.name = "CaughtFishArcVisual";
                Destroy(_caughtFishArcGo.GetComponent<Collider>());
                _caughtFishArcGo.transform.position = startLocal;
                _caughtFishArcGo.transform.localScale = new Vector3(0.14f, 0.24f, 0.10f);
            }
        }

        private void DestroyCaughtFishArcVisual()
        {
            if (_caughtFishArcGo != null)
            {
                Destroy(_caughtFishArcGo);
                _caughtFishArcGo = null;
            }
        }

        private void UpdateVisualLineAndProps()
        {
            if (_phase == FishingVisualPhase.None) return;

            Vector3 tipLocal = ResolveRodTipLocalPos();
            Vector3 bobWorldTarget = _bobberWorldPos;
            Vector3 bobLocalTarget = _floatingOrigin != null ? _floatingOrigin.ToLocalPosition(bobWorldTarget) : bobWorldTarget;
            float t = Time.time;

            Vector3 lineEndLocal;
            float sag;
            float vibAmp = 0f;

            if (_phase == FishingVisualPhase.Casting)
            {
                float u = 1f - Mathf.Clamp01(_stateTimer / CastDuration);
                float waveY = _isAquiferCast ? bobLocalTarget.y : WaterWaveSampler.SampleWaveHeight(bobWorldTarget.x, bobWorldTarget.z, t);
                Vector3 target = new Vector3(bobLocalTarget.x, waveY, bobLocalTarget.z);
                Vector3 arcPos = Vector3.Lerp(_castStartLocalPos, target, u);
                arcPos.y += Mathf.Sin(u * Mathf.PI) * 1.65f;
                if (_bobberGo != null)
                {
                    if (!_bobberGo.activeSelf) _bobberGo.SetActive(true);
                    _bobberGo.transform.SetPositionAndRotation(arcPos, Quaternion.Euler(u * 160f, 0f, 0f));
                }
                lineEndLocal = arcPos;
                sag = 0.12f;
            }
            else if (_phase == FishingVisualPhase.Waiting)
            {
                float waveY = _isAquiferCast ? bobLocalTarget.y + Mathf.Sin(t * 2.8f) * 0.025f : WaterWaveSampler.SampleWaveHeight(bobWorldTarget.x, bobWorldTarget.z, t);
                Vector3 norm = _isAquiferCast ? Vector3.up : WaterWaveSampler.SampleWaveNormal(bobWorldTarget.x, bobWorldTarget.z, t);
                Vector3 bobPos = new Vector3(bobLocalTarget.x, waveY + 0.015f, bobLocalTarget.z);
                if (_bobberGo != null)
                {
                    if (!_bobberGo.activeSelf) _bobberGo.SetActive(true);
                    _bobberGo.transform.position = bobPos;
                    _bobberGo.transform.rotation = Quaternion.FromToRotation(Vector3.up, norm);
                }
                lineEndLocal = bobPos + Vector3.up * 0.24f;
                sag = 0.34f;
            }
            else if (_phase == FishingVisualPhase.Biting)
            {
                float waveY = _isAquiferCast ? bobLocalTarget.y : WaterWaveSampler.SampleWaveHeight(bobWorldTarget.x, bobWorldTarget.z, t);
                float plunge = -0.15f + Mathf.Sin(t * 28f) * 0.08f;
                Vector3 bobPos = new Vector3(bobLocalTarget.x + Mathf.Sin(t * 36f) * 0.04f, waveY + plunge, bobLocalTarget.z + Mathf.Cos(t * 31f) * 0.04f);
                if (_bobberGo != null)
                {
                    if (!_bobberGo.activeSelf) _bobberGo.SetActive(true);
                    _bobberGo.transform.position = bobPos;
                    _bobberGo.transform.rotation = Quaternion.Euler(Mathf.Sin(t * 42f) * 28f, 0f, Mathf.Cos(t * 34f) * 24f);
                }
                lineEndLocal = bobPos + Vector3.up * 0.20f;
                sag = 0.02f;
                vibAmp = 0.024f;
            }
            else // Reeling
            {
                if (_bobberGo != null && _bobberGo.activeSelf) _bobberGo.SetActive(false);
                float u = 1f - Mathf.Clamp01(_stateTimer / ReelDuration);
                Vector3 handCatchLocal = (_cameraTransform != null ? _cameraTransform.position + _cameraTransform.forward * 0.85f - Vector3.up * 0.25f : transform.position + Vector3.up * 1.3f);
                Vector3 fishPos = Vector3.Lerp(_reelStartLocalPos, handCatchLocal, u);
                fishPos.y += Mathf.Sin(u * Mathf.PI) * 1.15f;
                if (_caughtFishArcGo != null)
                {
                    _caughtFishArcGo.transform.position = fishPos;
                    Vector3 dir = (handCatchLocal - _reelStartLocalPos).normalized;
                    if (dir.sqrMagnitude > 1e-4f)
                    {
                        _caughtFishArcGo.transform.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(Mathf.Sin(t * 32f) * 28f, Mathf.Cos(t * 26f) * 18f, 0f);
                    }
                }
                lineEndLocal = fishPos;
                sag = 0.03f;
            }

            if (_lineRenderer != null)
            {
                if (!_lineRenderer.enabled) _lineRenderer.enabled = true;
                float dt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.04f);
                if (!_verletInitialized || (_verletPos[0] - tipLocal).sqrMagnitude > 9f)
                {
                    for (int i = 0; i < LineSegmentCount; i++)
                    {
                        float u = i / (float)(LineSegmentCount - 1);
                        Vector3 p = Vector3.Lerp(tipLocal, lineEndLocal, u);
                        p.y -= sag * Mathf.Sin(u * Mathf.PI);
                        _verletPos[i] = p;
                        _verletPrev[i] = p;
                    }
                    _verletInitialized = true;
                }

                float span = Vector3.Distance(tipLocal, lineEndLocal);
                float slackFactor = _phase == FishingVisualPhase.Waiting ? 1.07f : (_phase == FishingVisualPhase.Casting ? 1.03f : 1.00f);
                float segLen = Mathf.Max(0.02f, (span * slackFactor) / (LineSegmentCount - 1));
                float grav = _phase == FishingVisualPhase.Waiting ? 9.8f : (_phase == FishingVisualPhase.Casting ? 4.5f : 1.4f);
                Vector3 stepGrav = new Vector3(
                    Mathf.Sin(t * 2.1f) * (_phase == FishingVisualPhase.Waiting ? 0.25f : 0.0f),
                    -grav,
                    Mathf.Cos(t * 1.7f) * (_phase == FishingVisualPhase.Waiting ? 0.20f : 0.0f)) * (dt * dt);

                // Verlet integration
                for (int i = 1; i < LineSegmentCount - 1; i++)
                {
                    Vector3 cur = _verletPos[i];
                    Vector3 vel = (cur - _verletPrev[i]) * 0.92f;
                    _verletPrev[i] = cur;
                    _verletPos[i] = cur + vel + stepGrav;
                }

                // 6 distance constraint iterations pinned to exact RodTipSocket & bobber/fish
                for (int iter = 0; iter < 6; iter++)
                {
                    _verletPos[0] = tipLocal;
                    _verletPos[LineSegmentCount - 1] = lineEndLocal;
                    for (int i = 0; i < LineSegmentCount - 1; i++)
                    {
                        Vector3 delta = _verletPos[i + 1] - _verletPos[i];
                        float dist = delta.magnitude;
                        if (dist < 1e-5f) continue;
                        float diff = (dist - segLen) / dist;
                        if (i == 0) _verletPos[i + 1] -= delta * diff;
                        else if (i == LineSegmentCount - 2) _verletPos[i] += delta * diff;
                        else
                        {
                            Vector3 corr = delta * (0.5f * diff);
                            _verletPos[i] += corr;
                            _verletPos[i + 1] -= corr;
                        }
                    }
                }

                for (int i = 0; i < LineSegmentCount; i++)
                {
                    Vector3 pt = _verletPos[i];
                    if (_phase == FishingVisualPhase.Waiting && i > 0 && i < LineSegmentCount - 1)
                    {
                        float u = i / (float)(LineSegmentCount - 1);
                        Vector3 catPt = Vector3.Lerp(tipLocal, lineEndLocal, u);
                        catPt.y -= sag * Mathf.Sin(u * Mathf.PI);
                        pt = Vector3.Lerp(pt, catPt, 0.45f);
                    }
                    if (vibAmp > 0f && i > 0 && i < LineSegmentCount - 1)
                    {
                        float u = i / (float)(LineSegmentCount - 1);
                        float env = Mathf.Sin(u * Mathf.PI);
                        pt.x += Mathf.Sin(t * 52f + u * 14f) * vibAmp * env;
                    }
                    _linePoints[i] = pt;
                }
                _lineRenderer.SetPositions(_linePoints);
            }
        }

        private void OnDestroy()
        {
            DestroyCaughtFishArcVisual();
            if (_bobberGo != null) Destroy(_bobberGo);
            if (_splashPs != null) Destroy(_splashPs.gameObject);
        }
    }
}
