using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.UI
{
    public sealed class CompassAndMapHud : MonoBehaviour
    {
        [Header("Top Compass & Discovery Banner")]
        [SerializeField] private Text _compassBearingText;
        [SerializeField] private Text _regionNameText;
        [SerializeField] private Text _nearestPoiText;
        [SerializeField] private GameObject _discoveryBannerRoot;
        [SerializeField] private Text _discoveryTitleText;
        [SerializeField] private Text _discoverySubText;
        [SerializeField] private CanvasGroup _discoveryCanvasGroup;

        [Header("Interactive Island Map [M]")]
        [SerializeField] private GameObject _mapPanelRoot;
        [SerializeField] private RawImage _mapImage;
        [SerializeField] private RectTransform _playerArrowRt;
        [SerializeField] private Text _mapStatsText;
        [SerializeField] private RectTransform[] _regionPinRts;
        [SerializeField] private Text[] _regionPinTexts;

        private WorldExplorationManager _exploration;
        private FirstPersonController _fps;
        private Texture2D _mapTexture;
        private float _bannerTimer;
        private readonly StringBuilder _compassSb = new StringBuilder(64);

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
            Text[] regionPinTexts)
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
        }

        private void Awake()
        {
            _exploration = FindAnyObjectByType<WorldExplorationManager>();
            _fps = FindAnyObjectByType<FirstPersonController>();
        }

        private void OnEnable()
        {
            if (_exploration != null)
            {
                _exploration.OnRegionDiscovered += HandleRegionDiscovered;
                _exploration.OnRegionChanged += HandleRegionChanged;
                _exploration.OnMapToggled += HandleMapToggled;
            }
        }

        private void OnDisable()
        {
            if (_exploration != null)
            {
                _exploration.OnRegionDiscovered -= HandleRegionDiscovered;
                _exploration.OnRegionChanged -= HandleRegionChanged;
                _exploration.OnMapToggled -= HandleMapToggled;
            }
        }

        private void Start()
        {
            if (_discoveryBannerRoot != null) _discoveryBannerRoot.SetActive(false);
            if (_mapPanelRoot != null) _mapPanelRoot.SetActive(false);

            BuildTopographicMapTexture();
            if (_mapImage != null && _mapTexture != null)
            {
                _mapImage.texture = _mapTexture;
            }
            if (_exploration != null)
            {
                HandleRegionChanged(IslandRegionCatalog.GetRegion(_exploration.CurrentRegion));
            }
        }

        private void OnDestroy()
        {
            if (_mapTexture != null) Destroy(_mapTexture);
        }

        private void Update()
        {
            UpdateCompassStrip();
            UpdateDiscoveryBanner(Time.unscaledDeltaTime);
            if (_mapPanelRoot != null && _mapPanelRoot.activeSelf)
            {
                UpdateMapOverlay();
            }
        }

        private static readonly ProfilerMarker CompassMarker = new ProfilerMarker("EmberIsle.CompassHud");
        private static readonly string[] CompassDirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        private readonly StringBuilder _poiSb = new StringBuilder(64);
        private int _lastYawBucket = -1;
        private int _lastPoiRegionId = -1;
        private int _lastPoiDistInt = -1;
        private int _lastPoiCardIdx = -1;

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

            if (_nearestPoiText != null)
            {
                Vector3 pos = _fps.transform.position;
                Vector2 xz = new Vector2(pos.x, pos.z);
                IslandRegionInfo best = IslandRegionCatalog.AllRegions[0];
                float bestDist = float.MaxValue;
                for (int i = 0; i < IslandRegionCatalog.AllRegions.Length; i++)
                {
                    IslandRegionInfo reg = IslandRegionCatalog.AllRegions[i];
                    if (_exploration != null && reg.id == _exploration.CurrentRegion) continue;
                    float d = Vector2.Distance(xz, reg.centerXZ);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = reg;
                    }
                }
                Vector2 dirVec = best.centerXZ - xz;
                float bearing = Mathf.Repeat(Mathf.Atan2(dirVec.x, dirVec.y) * Mathf.Rad2Deg, 360f);
                int cardIdx = Mathf.RoundToInt(bearing / 45f) % 8;
                int distInt = Mathf.RoundToInt(bestDist);
                int regId = (int)best.id;
                if (regId != _lastPoiRegionId || distInt != _lastPoiDistInt || cardIdx != _lastPoiCardIdx)
                {
                    _lastPoiRegionId = regId;
                    _lastPoiDistInt = distInt;
                    _lastPoiCardIdx = cardIdx;
                    _poiSb.Clear();
                    _poiSb.Append("Nearest: ").Append(best.displayName).Append(' ').Append(distInt).Append("m ").Append(CompassDirs[cardIdx]);
                    _nearestPoiText.text = _poiSb.ToString();
                }
            }
        }

        private void HandleRegionChanged(IslandRegionInfo info)
        {
            if (_regionNameText != null)
            {
                _regionNameText.text = $"{info.displayName.ToUpperInvariant()} · [M] Map";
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
            if (open) UpdateMapOverlay();
        }

        private void UpdateMapOverlay()
        {
            if (_mapImage == null) return;
            Rect mapRect = _mapImage.rectTransform.rect;
            float halfW = mapRect.width * 0.5f;
            float halfH = mapRect.height * 0.5f;
            float worldSpan = IslandTopology.TerrainHalfSize;

            if (_fps != null && _playerArrowRt != null)
            {
                Vector3 p = _fps.transform.position;
                _playerArrowRt.anchoredPosition = new Vector2(
                    Mathf.Clamp(p.x / worldSpan, -1f, 1f) * halfW,
                    Mathf.Clamp(p.z / worldSpan, -1f, 1f) * halfH);
                _playerArrowRt.localRotation = Quaternion.Euler(0f, 0f, -_fps.YawDegrees);
            }

            IslandRegionInfo[] all = IslandRegionCatalog.AllRegions;
            if (_regionPinRts != null)
            {
                int count = Mathf.Min(all.Length, _regionPinRts.Length);
                for (int i = 0; i < count; i++)
                {
                    if (_regionPinRts[i] != null)
                    {
                        _regionPinRts[i].anchoredPosition = new Vector2(
                            (all[i].centerXZ.x / worldSpan) * halfW,
                            (all[i].centerXZ.y / worldSpan) * halfH);
                    }
                    if (_regionPinTexts != null && i < _regionPinTexts.Length && _regionPinTexts[i] != null)
                    {
                        bool known = _exploration == null || _exploration.IsRegionDiscovered(all[i].id);
                        _regionPinTexts[i].text = known ? all[i].displayName : "??? Unexplored";
                        _regionPinTexts[i].color = known ? all[i].mapColor : new Color(0.65f, 0.70f, 0.78f, 0.8f);
                    }
                }
            }

            if (_mapStatsText != null && _exploration != null)
            {
                _mapStatsText.text = $"Regions Explored: {_exploration.DiscoveredCount} / {all.Length}  |  Press [M] or [Esc] to close";
            }
        }

        private void BuildTopographicMapTexture()
        {
            const int res = 256;
            _mapTexture = new Texture2D(res, res, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[res * res];
            float half = IslandTopology.TerrainHalfSize;

            for (int y = 0; y < res; y++)
            {
                float wz = Mathf.Lerp(-half, half, y / (float)(res - 1));
                for (int x = 0; x < res; x++)
                {
                    float wx = Mathf.Lerp(-half, half, x / (float)(res - 1));
                    float h = IslandTopology.SampleHeight(wx, wz);

                    Color c;
                    if (h < -1.2f) c = new Color(0.05f, 0.16f, 0.28f, 1f);
                    else if (h < 0.0f) c = Color.Lerp(new Color(0.08f, 0.28f, 0.40f), new Color(0.14f, 0.50f, 0.52f), Mathf.InverseLerp(-1.2f, 0f, h));
                    else if (h < 1.55f) c = new Color(0.76f, 0.68f, 0.48f, 1f);
                    else if (h < 6.5f) c = new Color(0.22f, 0.42f, 0.20f, 1f);
                    else if (h < 11.5f) c = new Color(0.36f, 0.39f, 0.34f, 1f);
                    else c = new Color(0.46f, 0.47f, 0.49f, 1f);

                    float lagDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(-102f, -8f));
                    if (lagDist < 22f && h < 0.1f) c = new Color(0.12f, 0.68f, 0.54f, 1f);

                    float calDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(-88f, 92f));
                    if (calDist < 42f && h > 1.5f)
                    {
                        float tCal = 1f - IslandTopology.SmoothRange(14f, 42f, calDist);
                        c = Color.Lerp(c, calDist < 14f ? new Color(0.78f, 0.28f, 0.10f) : new Color(0.24f, 0.22f, 0.24f), tCal * 0.85f);
                    }

                    // Crisp elevation contour lines every 2.5m above water
                    if (h > 0.2f && Mathf.Abs(Mathf.Repeat(h, 2.5f) - 1.25f) > 1.13f)
                    {
                        c *= 0.84f;
                        c.a = 1f;
                    }

                    pixels[y * res + x] = c;
                }
            }

            _mapTexture.SetPixels(pixels);
            _mapTexture.Apply(false, true);
        }
    }
}
