using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.UI
{
    public sealed class CompassAndMapHud : MonoBehaviour
    {
        private const int MapResolution = 256;
        private const float LocalMapHalfSpan = 220f;
        private const float AtlasMapHalfSpan = WorldTerrainConfig.WorldHalfSize;

        [Header("Top Compass & Discovery Banner")]
        [SerializeField] private Text _compassBearingText;
        [SerializeField] private Text _regionNameText;
        [SerializeField] private Text _nearestPoiText;
        [SerializeField] private GameObject _discoveryBannerRoot;
        [SerializeField] private Text _discoveryTitleText;
        [SerializeField] private Text _discoverySubText;
        [SerializeField] private CanvasGroup _discoveryCanvasGroup;

        [Header("Interactive Island / 8km Atlas Map [M]")]
        [SerializeField] private GameObject _mapPanelRoot;
        [SerializeField] private RawImage _mapImage;
        [SerializeField] private RectTransform _playerArrowRt;
        [SerializeField] private Text _mapStatsText;
        [SerializeField] private RectTransform[] _regionPinRts;
        [SerializeField] private Text[] _regionPinTexts;
        [SerializeField] private Button _zoomToggleButton;
        [SerializeField] private Text _zoomToggleLabel;
        [SerializeField] private Text _mapTitleText;

        private WorldExplorationManager _exploration;
        private WorldChunkManager _chunkManager;
        private FloatingOriginManager _floatingOrigin;
        private FirstPersonController _fps;
        private Texture2D _mapTexture;
        private Color[] _mapPixels;
        private float _bannerTimer;
        private bool _isAtlasMode;
        private int _builtSeed = int.MinValue;
        private bool _builtAtlasMode;
        private Vector2 _builtCenterXZ;

        private readonly StringBuilder _compassSb = new StringBuilder(64);
        private readonly StringBuilder _regionSb = new StringBuilder(96);
        private readonly StringBuilder _poiSb = new StringBuilder(80);
        private static readonly ProfilerMarker CompassMarker = new ProfilerMarker("EmberIsle.CompassHud");
        private static readonly string[] CompassDirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        private int _lastYawBucket = -1;
        private int _lastPoiIdx = -1;
        private int _lastPoiDistInt = -1;
        private int _lastPoiCardIdx = -1;
        private int _lastRegionId = -1;
        private int _lastBiomeId = -1;
        private int _lastCoordX = int.MinValue;
        private int _lastCoordY = int.MinValue;
        private int _lastCoordZ = int.MinValue;
        private int _lastSeedShown = int.MinValue;

        public bool IsAtlasMode => _isAtlasMode;

        public void Configure(
            Text compassBearingText,
            Text regionNameText,
            Text nearestPoiText,
            GameObject discoveryBannerRoot,
            Text discoveryTitleText,
            Text discoverySubText,
            CanvasGroup discoveryCanvasGroup,
            GameObject mapPanelRoot,
            RawImage mapImage,
            RectTransform playerArrowRt,
            Text mapStatsText,
            RectTransform[] regionPinRts,
            Text[] regionPinTexts,
            Button zoomToggleButton = null,
            Text zoomToggleLabel = null,
            Text mapTitleText = null)
        {
            _compassBearingText = compassBearingText;
            _regionNameText = regionNameText;
            _nearestPoiText = nearestPoiText;
            _discoveryBannerRoot = discoveryBannerRoot;
            _discoveryTitleText = discoveryTitleText;
            _discoverySubText = discoverySubText;
            _discoveryCanvasGroup = discoveryCanvasGroup;
            _mapPanelRoot = mapPanelRoot;
            _mapImage = mapImage;
            _playerArrowRt = playerArrowRt;
            _mapStatsText = mapStatsText;
            _regionPinRts = regionPinRts;
            _regionPinTexts = regionPinTexts;
            _zoomToggleButton = zoomToggleButton;
            _zoomToggleLabel = zoomToggleLabel;
            _mapTitleText = mapTitleText;
        }

        private void Awake()
        {
            _exploration = FindAnyObjectByType<WorldExplorationManager>();
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            _fps = FindAnyObjectByType<FirstPersonController>();
            _mapPixels = new Color[MapResolution * MapResolution];
        }

        private void OnEnable()
        {
            if (_exploration != null)
            {
                _exploration.OnRegionDiscovered += HandleRegionDiscovered;
                _exploration.OnRegionChanged += HandleRegionChanged;
                _exploration.OnBiomeChanged += HandleBiomeChanged;
                _exploration.OnSeedRefreshed += HandleSeedRefreshed;
                _exploration.OnMapToggled += HandleMapToggled;
            }
        }

        private void OnDisable()
        {
            if (_exploration != null)
            {
                _exploration.OnRegionDiscovered -= HandleRegionDiscovered;
                _exploration.OnRegionChanged -= HandleRegionChanged;
                _exploration.OnBiomeChanged -= HandleBiomeChanged;
                _exploration.OnSeedRefreshed -= HandleSeedRefreshed;
                _exploration.OnMapToggled -= HandleMapToggled;
            }
        }

        private void Start()
        {
            if (_discoveryBannerRoot != null) _discoveryBannerRoot.SetActive(false);
            if (_mapPanelRoot != null) _mapPanelRoot.SetActive(false);

            if (_zoomToggleButton != null)
            {
                _zoomToggleButton.onClick.AddListener(ToggleMapZoomMode);
            }

            _mapTexture = new Texture2D(MapResolution, MapResolution, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            if (_mapImage != null) _mapImage.texture = _mapTexture;

            RebuildMapTextureIfNeeded(force: true);
            SyncZoomLabels();
            if (_exploration != null)
            {
                HandleRegionChanged(IslandRegionCatalog.GetRegion(_exploration.CurrentRegion));
            }
        }

        private void OnDestroy()
        {
            if (_mapTexture != null) Destroy(_mapTexture);
        }

        public void ToggleMapZoomMode()
        {
            SetMapAtlasMode(!_isAtlasMode);
        }

        public void SetMapAtlasMode(bool atlas)
        {
            if (_isAtlasMode == atlas && _builtAtlasMode == atlas && _builtSeed == GetActiveSeed())
            {
                SyncZoomLabels();
                return;
            }
            _isAtlasMode = atlas;
            SyncZoomLabels();
            RebuildMapTextureIfNeeded(force: true);
            if (_mapPanelRoot != null && _mapPanelRoot.activeSelf)
            {
                UpdateMapOverlay();
            }
        }

        private void SyncZoomLabels()
        {
            if (_zoomToggleLabel != null)
            {
                _zoomToggleLabel.text = _isAtlasMode ? "LOCAL [Z]" : "8KM ATLAS [Z]";
            }
            if (_mapTitleText != null)
            {
                _mapTitleText.text = _isAtlasMode
                    ? "EMBERISLE — 8KM × 8KM WORLD ATLAS"
                    : "EMBERISLE — LOCAL TOPOGRAPHIC MAP";
            }
        }

        private void Update()
        {
            UpdateCompassStrip();
            UpdateDiscoveryBanner(Time.unscaledDeltaTime);
            if (_mapPanelRoot != null && _mapPanelRoot.activeSelf)
            {
                if (Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame)
                {
                    ToggleMapZoomMode();
                }
                UpdateMapOverlay();
            }
        }

        private int GetActiveSeed()
        {
            return _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
        }

        private Vector3 GetPlayerWorldPos()
        {
            if (_fps == null) return Vector3.zero;
            return _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(_fps.transform.position) : _fps.transform.position;
        }

        private void UpdateCompassStrip()
        {
            if (_fps == null || _compassBearingText == null) return;
            using var _cm = CompassMarker.Auto();

            float yaw = Mathf.Repeat(_fps.YawDegrees, 360f);
            int yawBucket = Mathf.RoundToInt(yaw / 3f) % 120;
            if (yawBucket != _lastYawBucket)
            {
                _lastYawBucket = yawBucket;
                _compassSb.Clear();
                for (int offset = -3; offset <= 3; offset++)
                {
                    float angle = Mathf.Repeat(yaw + offset * 22.5f, 360f);
                    int idx = Mathf.RoundToInt(angle / 45f) % 8;
                    bool cardinal = Mathf.Abs(Mathf.DeltaAngle(angle, idx * 45f)) < 11.25f;
                    string tok = cardinal ? CompassDirs[idx] : "·";
                    if (offset == 0) _compassSb.Append('[').Append(tok).Append(']');
                    else _compassSb.Append(' ').Append(tok).Append(' ');
                }
                _compassBearingText.text = _compassSb.ToString();
            }

            Vector3 wPos = GetPlayerWorldPos();
            int seed = GetActiveSeed();
            int ix = Mathf.RoundToInt(wPos.x);
            int iy = Mathf.RoundToInt(wPos.y);
            int iz = Mathf.RoundToInt(wPos.z);
            int regId = _exploration != null ? (int)_exploration.CurrentRegion : 0;
            int bioId = _exploration != null ? (int)_exploration.CurrentBiome : 0;

            if (_regionNameText != null && (regId != _lastRegionId || bioId != _lastBiomeId || ix != _lastCoordX || iy != _lastCoordY || iz != _lastCoordZ || seed != _lastSeedShown))
            {
                _lastRegionId = regId;
                _lastBiomeId = bioId;
                _lastCoordX = ix;
                _lastCoordY = iy;
                _lastCoordZ = iz;
                _lastSeedShown = seed;
                IslandRegionInfo rInfo = IslandRegionCatalog.GetRegion((RegionId)regId);
                string biomeName = BiomeFieldSampler.GetDisplayName((OpenWorldBiome)bioId);
                _regionSb.Clear();
                _regionSb.Append(rInfo.displayName.ToUpperInvariant())
                         .Append(" · ").Append(biomeName).Append(" [M]");
                _regionNameText.text = _regionSb.ToString();
            }

            if (_nearestPoiText != null)
            {
                Vector2 xz = new Vector2(wPos.x, wPos.z);
                WorldLandmarkInfo[] landmarks = _exploration != null && _exploration.ActiveLandmarks != null
                    ? _exploration.ActiveLandmarks
                    : null;

                string bestName = "Whispering Pines";
                Vector2 bestXZ = new Vector2(-5f, -10f);
                float bestDist = float.MaxValue;
                int bestIdx = 0;

                if (landmarks != null && landmarks.Length > 0)
                {
                    for (int i = 0; i < landmarks.Length; i++)
                    {
                        if (_exploration != null && landmarks[i].regionId == _exploration.CurrentRegion) continue;
                        float d = Vector2.Distance(xz, landmarks[i].worldXZ);
                        if (d < bestDist)
                        {
                            bestDist = d;
                            bestName = landmarks[i].displayName;
                            bestXZ = landmarks[i].worldXZ;
                            bestIdx = i;
                        }
                    }
                    WorldLandmarkInfo[] outer = _exploration.OuterPois;
                    if (outer != null)
                    {
                        for (int i = 0; i < outer.Length; i++)
                        {
                            float d = Vector2.Distance(xz, outer[i].worldXZ);
                            if (d > 25f && d < bestDist)
                            {
                                bestDist = d;
                                bestName = outer[i].displayName;
                                bestXZ = outer[i].worldXZ;
                                bestIdx = 100 + i;
                            }
                        }
                    }
                }
                else
                {
                    IslandRegionInfo[] fallback = IslandRegionCatalog.AllRegions;
                    for (int i = 0; i < fallback.Length; i++)
                    {
                        if (_exploration != null && fallback[i].id == _exploration.CurrentRegion) continue;
                        float d = Vector2.Distance(xz, fallback[i].centerXZ);
                        if (d < bestDist)
                        {
                            bestDist = d;
                            bestName = fallback[i].displayName;
                            bestXZ = fallback[i].centerXZ;
                            bestIdx = i;
                        }
                    }
                }

                Vector2 dirVec = bestXZ - xz;
                float bearing = Mathf.Repeat(Mathf.Atan2(dirVec.x, dirVec.y) * Mathf.Rad2Deg, 360f);
                int cardIdx = Mathf.RoundToInt(bearing / 45f) % 8;
                int distInt = Mathf.RoundToInt(bestDist);
                if (bestIdx != _lastPoiIdx || distInt != _lastPoiDistInt || cardIdx != _lastPoiCardIdx)
                {
                    _lastPoiIdx = bestIdx;
                    _lastPoiDistInt = distInt;
                    _lastPoiCardIdx = cardIdx;
                    _poiSb.Clear();
                    _poiSb.Append("Nearest: ").Append(bestName).Append(' ').Append(distInt).Append("m ").Append(CompassDirs[cardIdx]);
                    _nearestPoiText.text = _poiSb.ToString();
                }
            }
        }

        private void HandleRegionChanged(IslandRegionInfo info)
        {
            _lastRegionId = -1;
        }

        private void HandleBiomeChanged(OpenWorldBiome biome)
        {
            _lastBiomeId = -1;
        }

        private void HandleSeedRefreshed(int seed)
        {
            _builtSeed = int.MinValue;
            _lastSeedShown = int.MinValue;
            if (_mapPanelRoot != null && _mapPanelRoot.activeSelf)
            {
                RebuildMapTextureIfNeeded(force: true);
                UpdateMapOverlay();
            }
        }

        private void HandleRegionDiscovered(IslandRegionInfo info)
        {
            if (_discoveryBannerRoot == null) return;
            _discoveryBannerRoot.SetActive(true);
            if (_discoveryTitleText != null) _discoveryTitleText.text = $"DISCOVERED: {info.displayName.ToUpperInvariant()}";
            if (_discoverySubText != null) _discoverySubText.text = info.subtitle;
            _bannerTimer = 4.2f;
        }

        private void UpdateDiscoveryBanner(float dt)
        {
            if (_bannerTimer <= 0f || _discoveryBannerRoot == null) return;
            _bannerTimer -= dt;
            if (_discoveryCanvasGroup != null)
            {
                float alpha = _bannerTimer > 3.6f ? Mathf.InverseLerp(4.2f, 3.6f, _bannerTimer) : Mathf.Clamp01(_bannerTimer / 0.8f);
                _discoveryCanvasGroup.alpha = alpha;
            }
            if (_bannerTimer <= 0f)
            {
                _discoveryBannerRoot.SetActive(false);
            }
        }

        private void HandleMapToggled(bool open)
        {
            if (_mapPanelRoot != null) _mapPanelRoot.SetActive(open);
            if (open)
            {
                SyncZoomLabels();
                RebuildMapTextureIfNeeded(force: false);
                UpdateMapOverlay();
            }
        }

        private Vector2 GetCurrentMapCenterXZ()
        {
            if (_isAtlasMode) return Vector2.zero;
            Vector3 wPos = GetPlayerWorldPos();
            float r = Mathf.Sqrt(wPos.x * wPos.x + wPos.z * wPos.z);
            return r <= 185f ? Vector2.zero : new Vector2(wPos.x, wPos.z);
        }

        private void RebuildMapTextureIfNeeded(bool force)
        {
            if (_mapTexture == null || _mapPixels == null) return;
            int seed = GetActiveSeed();
            Vector2 center = GetCurrentMapCenterXZ();
            bool movedFar = !_isAtlasMode && Vector2.Distance(center, _builtCenterXZ) > 40f;
            if (!force && _builtSeed == seed && _builtAtlasMode == _isAtlasMode && !movedFar) return;

            _builtSeed = seed;
            _builtAtlasMode = _isAtlasMode;
            _builtCenterXZ = center;

            float half = _isAtlasMode ? AtlasMapHalfSpan : LocalMapHalfSpan;
            float contourStep = _isAtlasMode ? 40f : 3.0f;

            for (int y = 0; y < MapResolution; y++)
            {
                float wz = Mathf.Lerp(center.y - half, center.y + half, y / (float)(MapResolution - 1));
                for (int x = 0; x < MapResolution; x++)
                {
                    float wx = Mathf.Lerp(center.x - half, center.x + half, x / (float)(MapResolution - 1));
                    BiomeSample s = BiomeFieldSampler.Sample(wx, wz, seed);
                    Color c = BiomeFieldSampler.GetMapColor(s.biome);

                    if (s.biome == OpenWorldBiome.Ocean)
                    {
                        float depthT = Mathf.InverseLerp(-24f, 0f, s.elevation);
                        c = Color.Lerp(new Color(0.03f, 0.11f, 0.22f, 1f), new Color(0.11f, 0.44f, 0.50f, 1f), depthT);
                    }
                    else if (s.biome == OpenWorldBiome.HighlandPeaks && s.elevation > 180f)
                    {
                        c = Color.Lerp(c, new Color(0.84f, 0.87f, 0.90f, 1f), Mathf.InverseLerp(180f, 300f, s.elevation));
                    }

                    // Crisp elevation contour lines
                    if (s.elevation > 0.25f)
                    {
                        float mod = Mathf.Repeat(s.elevation, contourStep) / contourStep;
                        if (Mathf.Abs(mod - 0.5f) > 0.44f)
                        {
                            c *= 0.82f;
                            c.a = 1f;
                        }
                    }

                    // Subtle coordinate grid in 8km Atlas mode (every 1000m)
                    if (_isAtlasMode)
                    {
                        float gx = Mathf.Abs(Mathf.Repeat(wx + 500f, 1000f) - 500f);
                        float gz = Mathf.Abs(Mathf.Repeat(wz + 500f, 1000f) - 500f);
                        if (gx < 22f || gz < 22f)
                        {
                            c = Color.Lerp(c, new Color(0.85f, 0.92f, 0.98f, 1f), 0.18f);
                        }
                    }

                    _mapPixels[y * MapResolution + x] = c;
                }
            }

            _mapTexture.SetPixels(_mapPixels);
            _mapTexture.Apply(false, false);
        }

        private void UpdateMapOverlay()
        {
            if (_mapImage == null) return;
            Rect mapRect = _mapImage.rectTransform.rect;
            float halfW = mapRect.width * 0.5f;
            float halfH = mapRect.height * 0.5f;
            float worldSpan = _isAtlasMode ? AtlasMapHalfSpan : LocalMapHalfSpan;
            Vector2 center = _builtCenterXZ;
            Vector3 wPos = GetPlayerWorldPos();
            int seed = GetActiveSeed();

            if (_fps != null && _playerArrowRt != null)
            {
                _playerArrowRt.anchoredPosition = new Vector2(
                    Mathf.Clamp((wPos.x - center.x) / worldSpan, -0.98f, 0.98f) * halfW,
                    Mathf.Clamp((wPos.z - center.y) / worldSpan, -0.98f, 0.98f) * halfH);
                _playerArrowRt.localRotation = Quaternion.Euler(0f, 0f, -_fps.YawDegrees);
            }

            WorldLandmarkInfo[] landmarks = _exploration != null && _exploration.ActiveLandmarks != null
                ? _exploration.ActiveLandmarks
                : WorldLandmarkRegistry.ResolveForSeed(seed);

            if (_regionPinRts != null)
            {
                if (_isAtlasMode && _exploration != null && _exploration.OuterPois != null && _exploration.OuterPois.Length > 0)
                {
                    // In 8km Atlas mode show 1 Starter Isle pin + the 4 spread-out outer POIs (no overlapping starter sub-pins!)
                    WorldLandmarkInfo[] outer = _exploration.OuterPois;
                    for (int i = 0; i < _regionPinRts.Length; i++)
                    {
                        if (_regionPinRts[i] == null) continue;
                        if (i == 0)
                        {
                            _regionPinRts[i].gameObject.SetActive(true);
                            _regionPinRts[i].anchoredPosition = Vector2.zero;
                            if (_regionPinTexts != null && i < _regionPinTexts.Length && _regionPinTexts[i] != null)
                            {
                                _regionPinTexts[i].text = "Starter Isle";
                                _regionPinTexts[i].color = new Color(1.0f, 0.88f, 0.42f, 1f);
                            }
                        }
                        else if (i - 1 < outer.Length)
                        {
                            WorldLandmarkInfo poi = outer[i - 1];
                            Vector2 rel = (poi.worldXZ - center) / worldSpan;
                            bool visible = Mathf.Abs(rel.x) <= 0.94f && Mathf.Abs(rel.y) <= 0.94f;
                            _regionPinRts[i].gameObject.SetActive(visible);
                            if (visible)
                            {
                                _regionPinRts[i].anchoredPosition = new Vector2(rel.x * halfW, rel.y * halfH);
                                if (_regionPinTexts != null && i < _regionPinTexts.Length && _regionPinTexts[i] != null)
                                {
                                    _regionPinTexts[i].text = poi.displayName;
                                    _regionPinTexts[i].color = poi.mapColor;
                                }
                            }
                        }
                        else
                        {
                            _regionPinRts[i].gameObject.SetActive(false);
                        }
                    }
                }
                else
                {
                    int count = Mathf.Min(landmarks.Length, _regionPinRts.Length);
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 rel = (landmarks[i].worldXZ - center) / worldSpan;
                        bool visible = Mathf.Abs(rel.x) <= 0.96f && Mathf.Abs(rel.y) <= 0.96f;
                        if (_regionPinRts[i] != null)
                        {
                            _regionPinRts[i].gameObject.SetActive(visible);
                            if (visible)
                            {
                                _regionPinRts[i].anchoredPosition = new Vector2(rel.x * halfW, rel.y * halfH);
                            }
                        }
                        if (visible && _regionPinTexts != null && i < _regionPinTexts.Length && _regionPinTexts[i] != null)
                        {
                            bool known = _exploration == null || _exploration.IsRegionDiscovered(landmarks[i].regionId);
                            _regionPinTexts[i].text = known ? landmarks[i].displayName : "??? Unexplored";
                            _regionPinTexts[i].color = known ? landmarks[i].mapColor : new Color(0.68f, 0.72f, 0.80f, 0.85f);
                        }
                    }
                }
            }

            if (_mapStatsText != null && _exploration != null)
            {
                string biomeLabel = BiomeFieldSampler.GetDisplayName(_exploration.CurrentBiome);
                string toggleHint = _isAtlasMode ? "Local" : "8km Atlas";
                _mapStatsText.text = $"Seed: {seed}  |  {biomeLabel}  |  ({Mathf.RoundToInt(wPos.x)}, {Mathf.RoundToInt(wPos.y)}, {Mathf.RoundToInt(wPos.z)})  |  Regions: {_exploration.DiscoveredCount}/{landmarks.Length}  |  [Z] {toggleHint}  |  [M] Close";
            }
        }
    }
}
