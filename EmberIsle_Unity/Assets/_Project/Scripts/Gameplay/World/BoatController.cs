using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Buoyant ocean vessel (WoodenRaft & ExplorerSailboat) with exact 4-point Gerstner wave matching,
    /// smooth sandbar sliding collision, [E] board/disembark, [W/A/S/D]+[Shift] sail unfurl/paddle,
    /// [T] bow torch IWarmthSource (repels ShadowStalker, Day/Night shadows), [X] retrieve/pack,
    /// attached 4/12-slot StorageChestStation, and FloatingOriginManager sync.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BoatController : MonoBehaviour, IInteractable, IWarmthSource, IWorldBadgeSource
    {
        public static readonly List<BoatController> AllBoats = new List<BoatController>(16);
        public static BoatController ActivePilotedBoat { get; private set; }

        [Header("Boat Identity & Parts")]
        [SerializeField] private BoatKind _boatKind = BoatKind.WoodenRaft;
        [SerializeField] private string _boatId;
        [SerializeField] private ItemDataSO _boatItemData;
        [SerializeField] private Transform _hullPivot;
        [SerializeField] private Transform _seatAnchor;
        [SerializeField] private Transform _sailMesh;
        [SerializeField] private Light _bowTorchLight;
        [SerializeField] private ParticleSystem _bowTorchFlame;
        [SerializeField] private StorageChestStation _boatChest;

        [Header("Physics Tuning")]
        [SerializeField] private float _maxSpeed = 6.2f;
        [SerializeField] private float _boostSpeed = 8.4f;
        [SerializeField] private float _turnRateDeg = 58f;
        [SerializeField] private float _hullHalfWidth = 1.0f;
        [SerializeField] private float _hullHalfLength = 1.6f;

        [Header("Warmth / Bow Torch")]
        [SerializeField] private float _warmthRadius = 9.5f;
        [SerializeField] private float _warmthBonus = 14f;

        private Rigidbody _rb;
        private Collider[] _boatColliders;
        private PlayerInputReader _input;
        private PlayerSurvivalController _pilot;
        private FirstPersonController _pilotFps;
        private DayNightController _dayNight;
        private WorldChunkManager _chunkManager;
        private FloatingOriginManager _floatingOrigin;
        private GameSessionManager _session;
        private ISfxService _sfx;

        private bool _bowTorchLit;
        private bool _manualTorchOverride;
        private bool _lastNightState;
        private float _sailUnfurl = 0.22f;
        private float _currentSpeed;
        private float _yawDeg;
        private Vector3 _baseSailScale = Vector3.one;
        private int _skipInterpFixedSteps;
        private RigidbodyInterpolation _savedInterp = RigidbodyInterpolation.Interpolate;

        private bool _useSynthetic;
        private Vector2 _synMove;
        private bool _synBoost;

        public BoatKind Kind => _boatKind;
        public string BoatId => _boatId;
        public bool IsPiloted => _pilot != null;
        public bool IsBowTorchLit => _bowTorchLit;
        public float SailUnfurl01 => _sailUnfurl;
        public float CurrentSpeed => _currentSpeed;
        public StorageChestStation BoatChest => _boatChest;
        public Transform SeatAnchor => _seatAnchor != null ? _seatAnchor : transform;
        public Light BowTorchLight => _bowTorchLight;

        // IWarmthSource (Fire-Repels-Stalkers Invariant!)
        public bool IsWarmthActive => _bowTorchLit;
        public float WarmthRadius => _warmthRadius;
        public float WarmthBonus => _warmthBonus;
        public bool RepelsShadowStalkers => _bowTorchLit;
        public Vector3 Position => _bowTorchLight != null ? _bowTorchLight.transform.position : transform.position;

        public void Configure(
            BoatKind kind,
            ItemDataSO boatItemData,
            Transform hullPivot,
            Transform seatAnchor,
            Transform sailMesh,
            Light bowTorchLight,
            ParticleSystem bowTorchFlame,
            StorageChestStation boatChest)
        {
            _boatKind = kind;
            _boatItemData = boatItemData;
            _hullPivot = hullPivot;
            _seatAnchor = seatAnchor;
            _sailMesh = sailMesh;
            _bowTorchLight = bowTorchLight;
            _bowTorchFlame = bowTorchFlame;
            _boatChest = boatChest;

            if (kind == BoatKind.ExplorerSailboat)
            {
                _maxSpeed = 9.2f;
                _boostSpeed = 14.5f;
                _turnRateDeg = 48f;
                _hullHalfWidth = 1.25f;
                _hullHalfLength = 2.45f;
                _warmthRadius = 12.5f;
                _warmthBonus = 18f;
            }
            else
            {
                _maxSpeed = 6.2f;
                _boostSpeed = 8.4f;
                _turnRateDeg = 58f;
                _hullHalfWidth = 1.0f;
                _hullHalfLength = 1.65f;
                _warmthRadius = 9.5f;
                _warmthBonus = 14f;
            }

            if (_sailMesh != null) _baseSailScale = _sailMesh.localScale;
        }

        public void SetSyntheticBoatInput(Vector2 move, bool boost)
        {
            _useSynthetic = true;
            _synMove = Vector2.ClampMagnitude(move, 1f);
            _synBoost = boost;
        }

        public void ClearSyntheticBoatInput()
        {
            _useSynthetic = false;
            _synMove = Vector2.zero;
            _synBoost = false;
        }

        public void InitializeId(string existingId = null)
        {
            if (!string.IsNullOrEmpty(existingId))
            {
                _boatId = existingId;
            }
            else if (string.IsNullOrEmpty(_boatId))
            {
                _boatId = $"boat_{_boatKind}_{System.Guid.NewGuid().ToString("N").Substring(0, 8)}";
            }
        }

        public void ApplyOriginShift(Vector3 localMove)
        {
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                if (_skipInterpFixedSteps <= 0) _savedInterp = _rb.interpolation;
                _rb.interpolation = RigidbodyInterpolation.None;
                _skipInterpFixedSteps = 2;
            }
            Vector3 nextPos = (_rb != null ? _rb.position : transform.position) + localMove;
            transform.position = nextPos;
            if (_rb != null) _rb.position = nextPos;
            Physics.SyncTransforms();

            if (_pilot != null)
            {
                Vector3 seatPos = SeatAnchor.position;
                _pilot.transform.position = seatPos;
                Rigidbody pRb = _pilot.GetComponent<Rigidbody>();
                if (pRb != null) pRb.position = seatPos;
            }
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.linearDamping = 2.4f;
            _rb.angularDamping = 4.0f;
            _boatColliders = GetComponentsInChildren<Collider>(true);
            _yawDeg = transform.eulerAngles.y;

            if (_sailMesh != null) _baseSailScale = _sailMesh.localScale;
            InitializeId(_boatId);

            _dayNight = FindAnyObjectByType<DayNightController>();
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
            _input = FindAnyObjectByType<PlayerInputReader>();

            ApplyBowTorchState(_dayNight != null && _dayNight.IsNight);
        }

        private void OnEnable()
        {
            if (!AllBoats.Contains(this)) AllBoats.Add(this);
        }

        private void OnDisable()
        {
            AllBoats.Remove(this);
            if (ActivePilotedBoat == this) ActivePilotedBoat = null;
        }

        public void SetBowTorchLit(bool lit, bool isManual = true)
        {
            if (isManual) _manualTorchOverride = true;
            ApplyBowTorchState(lit);
        }

        private void ApplyBowTorchState(bool lit)
        {
            _bowTorchLit = lit;
            bool isNight = _dayNight != null && _dayNight.IsNight;
            if (_bowTorchLight != null)
            {
                _bowTorchLight.enabled = lit;
                if (lit)
                {
                    if (isNight)
                    {
                        _bowTorchLight.shadows = LightShadows.Soft;
                        _bowTorchLight.shadowStrength = 0.68f;
                        _bowTorchLight.range = _boatKind == BoatKind.ExplorerSailboat ? 14.5f : 12.0f;
                        _bowTorchLight.intensity = 6.2f;
                    }
                    else
                    {
                        _bowTorchLight.shadows = LightShadows.None;
                        _bowTorchLight.range = 7.0f;
                        _bowTorchLight.intensity = 2.0f;
                    }
                }
            }
            if (_bowTorchFlame != null)
            {
                if (lit && !_bowTorchFlame.isPlaying) _bowTorchFlame.Play();
                else if (!lit && _bowTorchFlame.isPlaying) _bowTorchFlame.Stop();
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            string label = _boatKind == BoatKind.ExplorerSailboat ? "Explorer Sailboat" : "Wooden Raft";
            return IsPiloted ? $"Leave {label}" : $"Board {label}";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            if (IsPiloted) return "[W/A/S/D] Steer · [Shift] Sail/Boost · [T] Torch · [E] Exit";
            int slots = _boatChest != null ? _boatChest.SlotCount : 0;
            return $"[E] Board · {slots}-slot chest · [X] Pack Boat";
        }

        public bool CanInteract(IItemCollector collector) => true;

        public void Interact(IItemCollector collector)
        {
            if (IsPiloted)
            {
                Disembark();
                return;
            }
            PlayerSurvivalController player = FindAnyObjectByType<PlayerSurvivalController>();
            if (player != null) Board(player);
        }

        public bool TryGetWorldBadge(out WorldBadgeSnapshot snapshot)
        {
            string label = _boatKind == BoatKind.ExplorerSailboat ? "Explorer Sailboat" : "Wooden Raft";
            string chestInfo = _boatChest != null ? $"{_boatChest.Model.OccupiedSlotCount}/{_boatChest.SlotCount} chest" : "No chest";
            snapshot = new WorldBadgeSnapshot
            {
                visible = true,
                worldPosition = transform.position + Vector3.up * 1.8f,
                title = label,
                subtitle = _bowTorchLit ? $"{chestInfo} · Torch Lit" : $"{chestInfo} · [E] Board",
                progress = _sailUnfurl,
                showProgress = _boatKind == BoatKind.ExplorerSailboat,
                accentColor = new Color(0.28f, 0.72f, 0.92f, 1f)
            };
            return true;
        }

        public bool Board(PlayerSurvivalController player)
        {
            if (player == null || IsPiloted) return false;
            FirstPersonController fps = player.GetComponent<FirstPersonController>();
            if (fps == null) return false;
            if (fps.BoardedBoat != null && fps.BoardedBoat != this)
            {
                fps.BoardedBoat.Disembark();
            }

            _pilot = player;
            _pilotFps = fps;
            _input = player.GetComponent<PlayerInputReader>();
            ActivePilotedBoat = this;

            Collider pCol = player.GetComponent<Collider>();
            if (pCol != null && _boatColliders != null)
            {
                for (int i = 0; i < _boatColliders.Length; i++)
                {
                    if (_boatColliders[i] != null) Physics.IgnoreCollision(pCol, _boatColliders[i], true);
                }
            }

            fps.SetBoardedBoat(this);
            player.transform.position = SeatAnchor.position;
            _sfx?.PlaySfx(SfxKind.WoodChop, transform.position, 0.42f);
            player.ShowToast(_boatKind == BoatKind.ExplorerSailboat
                ? "Helm taken! [W/A/S/D] Steer · [Shift] Unfurl Sail · [T] Bow Torch · [E] Disembark"
                : "Aboard Raft! [W/A/S/D] Paddle · [Shift] Sprint · [T] Torch · [E] Disembark");
            return true;
        }

        public void Disembark()
        {
            if (_pilot == null) return;
            PlayerSurvivalController player = _pilot;
            FirstPersonController fps = _pilotFps;
            _pilot = null;
            _pilotFps = null;
            if (ActivePilotedBoat == this) ActivePilotedBoat = null;

            Collider pCol = player.GetComponent<Collider>();
            if (pCol != null && _boatColliders != null)
            {
                for (int i = 0; i < _boatColliders.Length; i++)
                {
                    if (_boatColliders[i] != null) Physics.IgnoreCollision(pCol, _boatColliders[i], false);
                }
            }

            Vector3 exitPos = FindSafeExitPosition();
            if (fps != null)
            {
                fps.SetBoardedBoat(null);
                fps.TeleportTo(exitPos);
            }
            else
            {
                player.transform.position = exitPos;
            }
        }

        private Vector3 FindSafeExitPosition()
        {
            int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
            Vector3 origin = transform.position;
            for (int i = 0; i < 8; i++)
            {
                float ang = i * (Mathf.PI * 0.25f);
                Vector3 candidate = origin + new Vector3(Mathf.Cos(ang) * 3.2f, 0f, Mathf.Sin(ang) * 3.2f);
                Vector3 wCand = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(candidate) : candidate;
                float groundY = WorldDensitySampler.SampleSurfaceHeight(wCand.x, wCand.z, seed);
                if (groundY >= -0.05f && groundY < origin.y + 4.5f)
                {
                    return new Vector3(candidate.x, groundY + 0.35f, candidate.z);
                }
            }
            return origin + transform.right * (_hullHalfWidth + 1.35f) + Vector3.up * 0.85f;
        }

        public bool TryRetrieveBoat(PlayerSurvivalController player)
        {
            if (player == null || IsPiloted) return false;
            if (_boatChest != null && !_boatChest.Model.IsEmpty)
            {
                player.ShowToast("Empty the boat chest before packing!");
                return false;
            }
            if (_boatItemData != null && !player.TryAddItem(_boatItemData, 1))
            {
                player.ShowToast("No room in backpack to pack boat!");
                return false;
            }
            _sfx?.PlaySfx(SfxKind.BuildSnap, transform.position, 0.72f);
            Destroy(gameObject);
            return true;
        }

        private void Update()
        {
            bool isNight = _dayNight != null && _dayNight.IsNight;
            if (isNight != _lastNightState)
            {
                _lastNightState = isNight;
                if (!_manualTorchOverride) ApplyBowTorchState(isNight);
                else ApplyBowTorchState(_bowTorchLit);
            }

            if (_bowTorchLit && _bowTorchLight != null)
            {
                float flicker = Mathf.PerlinNoise(Time.time * 8.4f, 1.9f);
                float baseInt = isNight ? 5.6f : 1.85f;
                _bowTorchLight.intensity = baseInt + flicker * (isNight ? 1.5f : 0.45f);
            }

            if (IsPiloted && _input != null && (_session == null || !_session.IsInventoryOrPauseOpen))
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.tKey.wasPressedThisFrame)
                {
                    SetBowTorchLit(!_bowTorchLit, isManual: true);
                    _pilot?.ShowToast(_bowTorchLit ? "Bow torch lit (repels Shadow Stalkers)" : "Bow torch extinguished");
                }
                if (_input.InteractPressed)
                {
                    // Allow clicking the boat chest directly without disembarking
                    bool aimingChest = false;
                    Camera cam = Camera.main;
                    if (cam != null && _boatChest != null && Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, 4.2f))
                    {
                        aimingChest = hit.collider.GetComponentInParent<StorageChestStation>() == _boatChest;
                    }
                    if (!aimingChest)
                    {
                        Disembark();
                        return;
                    }
                }
            }
            else if (!IsPiloted)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.xKey.wasPressedThisFrame && (_session == null || !_session.IsInventoryOrPauseOpen))
                {
                    Camera cam = Camera.main;
                    if (cam != null && Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, 4.8f))
                    {
                        if (hit.collider.GetComponentInParent<BoatController>() == this)
                        {
                            PlayerSurvivalController p = FindAnyObjectByType<PlayerSurvivalController>();
                            TryRetrieveBoat(p);
                        }
                    }
                }
            }
        }

        private void FixedUpdate()
        {
            if (_skipInterpFixedSteps > 0)
            {
                _skipInterpFixedSteps--;
                if (_skipInterpFixedSteps == 0 && _rb != null)
                {
                    _rb.interpolation = _savedInterp;
                }
            }
            float fdt = Time.fixedDeltaTime;
            float t = Time.time;

            // 1. 4-point Gerstner wave buoyancy matching EmberIsle_Water.shader
            Vector3 fwd = Quaternion.Euler(0f, _yawDeg, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, _yawDeg, 0f) * Vector3.right;
            Vector3 wOrigin = _floatingOrigin != null ? _floatingOrigin.WorldOriginOffset : Vector3.zero;
            Vector3 pos = _rb.position;

            float hBow = WaterWaveSampler.SampleWaveHeight(pos.x + wOrigin.x + fwd.x * _hullHalfLength, pos.z + wOrigin.z + fwd.z * _hullHalfLength, t);
            float hStern = WaterWaveSampler.SampleWaveHeight(pos.x + wOrigin.x - fwd.x * _hullHalfLength, pos.z + wOrigin.z - fwd.z * _hullHalfLength, t);
            float hPort = WaterWaveSampler.SampleWaveHeight(pos.x + wOrigin.x - right.x * _hullHalfWidth, pos.z + wOrigin.z - right.z * _hullHalfWidth, t);
            float hStbd = WaterWaveSampler.SampleWaveHeight(pos.x + wOrigin.x + right.x * _hullHalfWidth, pos.z + wOrigin.z + right.z * _hullHalfWidth, t);

            float avgWaveY = (hBow + hStern + hPort + hStbd) * 0.25f;
            float draftOffset = _boatKind == BoatKind.ExplorerSailboat ? 0.08f : 0.04f;
            float targetY = avgWaveY + draftOffset;
            float newY = Mathf.Lerp(pos.y, targetY, 1f - Mathf.Exp(-8.5f * fdt));

            // 2. Steering & propulsion
            Vector2 move = Vector2.zero;
            bool boost = false;
            if (IsPiloted && (_session == null || !_session.IsInventoryOrPauseOpen))
            {
                if (_useSynthetic)
                {
                    move = _synMove;
                    boost = _synBoost;
                }
                else if (_input != null)
                {
                    move = _input.Move;
                    boost = _input.SprintHeld;
                }
            }

            float targetSpeed = move.y * (boost && move.y > 0.05f ? _boostSpeed : _maxSpeed);
            if (move.y < -0.05f) targetSpeed *= 0.45f;
            _currentSpeed = Mathf.Lerp(_currentSpeed, targetSpeed, 1f - Mathf.Exp(-2.8f * fdt));

            if (Mathf.Abs(move.x) > 0.01f)
            {
                float turnAuthority = Mathf.Lerp(0.65f, 1.0f, Mathf.Clamp01(Mathf.Abs(_currentSpeed) / 3.5f));
                float dirSign = move.y < -0.1f ? -1f : 1f;
                _yawDeg += move.x * _turnRateDeg * turnAuthority * dirSign * fdt;
            }

            fwd = Quaternion.Euler(0f, _yawDeg, 0f) * Vector3.forward;
            Vector3 desiredVel = fwd * _currentSpeed;

            // 3. Smooth shore / sandbar sliding collision (never sink into or stick to beaches)
            int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
            float probeDist = _hullHalfLength + 0.9f;
            float sign = _currentSpeed >= 0f ? 1f : -1f;
            Vector3 probePos = pos + fwd * (probeDist * sign);
            float probeGroundY = WorldDensitySampler.SampleSurfaceHeight(probePos.x + wOrigin.x, probePos.z + wOrigin.z, seed);
            if (probeGroundY > -0.32f && Mathf.Abs(_currentSpeed) > 0.05f)
            {
                // Compute approximate shore normal from terrain gradient so boat glides along beach
                float gx = WorldDensitySampler.SampleSurfaceHeight(probePos.x + wOrigin.x + 1.5f, probePos.z + wOrigin.z, seed)
                         - WorldDensitySampler.SampleSurfaceHeight(probePos.x + wOrigin.x - 1.5f, probePos.z + wOrigin.z, seed);
                float gz = WorldDensitySampler.SampleSurfaceHeight(probePos.x + wOrigin.x, probePos.z + wOrigin.z + 1.5f, seed)
                         - WorldDensitySampler.SampleSurfaceHeight(probePos.x + wOrigin.x, probePos.z + wOrigin.z - 1.5f, seed);
                Vector3 inlandDir = new Vector3(gx, 0f, gz);
                if (inlandDir.sqrMagnitude > 1e-4f)
                {
                    inlandDir.Normalize();
                    float intoShore = Vector3.Dot(desiredVel, inlandDir);
                    if (intoShore > 0f)
                    {
                        desiredVel -= inlandDir * intoShore;
                        _currentSpeed *= 0.65f;
                    }
                }
                else
                {
                    desiredVel = Vector3.zero;
                    _currentSpeed = 0f;
                }
            }

            float vy = (newY - pos.y) / Mathf.Max(0.001f, fdt);
            _rb.linearVelocity = new Vector3(desiredVel.x, Mathf.Clamp(vy, -4f, 4f), desiredVel.z);
            _rb.MoveRotation(Quaternion.Euler(0f, _yawDeg, 0f));

            // 4. Visual pitch/roll & Sail unfurl
            if (_hullPivot != null)
            {
                float pitchDeg = Mathf.Atan2(hStern - hBow, Mathf.Max(0.5f, _hullHalfLength * 2f)) * Mathf.Rad2Deg * 1.4f;
                float rollDeg = Mathf.Atan2(hPort - hStbd, Mathf.Max(0.5f, _hullHalfWidth * 2f)) * Mathf.Rad2Deg * 1.4f;
                float throttleLean = Mathf.Clamp(_currentSpeed / _boostSpeed, -1f, 1f) * -2.2f;
                Quaternion targetTilt = Quaternion.Euler(pitchDeg + throttleLean, 0f, rollDeg + move.x * -2.8f);
                _hullPivot.localRotation = Quaternion.Slerp(_hullPivot.localRotation, targetTilt, 1f - Mathf.Exp(-7f * fdt));
            }

            if (_sailMesh != null)
            {
                float targetUnfurl = (IsPiloted && move.y > 0.05f) ? (boost ? 1.0f : 0.72f) : 0.22f;
                _sailUnfurl = Mathf.Lerp(_sailUnfurl, targetUnfurl, 1f - Mathf.Exp(-4.5f * fdt));
                float billow = 1f + Mathf.Sin(t * 2.8f) * 0.05f * _sailUnfurl;
                _sailMesh.localScale = new Vector3(_baseSailScale.x, _baseSailScale.y * _sailUnfurl, _baseSailScale.z * billow);
            }
        }

        private void LateUpdate()
        {
            if (_pilot != null)
            {
                _pilot.transform.position = SeatAnchor.position;
            }
        }
    }
}
