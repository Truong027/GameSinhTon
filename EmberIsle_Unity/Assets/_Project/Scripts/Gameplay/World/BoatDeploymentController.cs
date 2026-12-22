using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Displays a green/red ghost preview when holding a WoodenRaft or ExplorerSailboat item
    /// and deploys it onto open water (groundY &lt;= -0.55m) on [LMB].
    /// </summary>
    public sealed class BoatDeploymentController : MonoBehaviour
    {
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private GameObject _woodenRaftPrefab;
        [SerializeField] private GameObject _explorerSailboatPrefab;
        [SerializeField] private Material _validGhostMat;
        [SerializeField] private Material _invalidGhostMat;

        private static readonly Collider[] ClearanceBuf = new Collider[12];

        private PlayerInputReader _input;
        private PlayerSurvivalController _player;
        private FirstPersonController _fps;
        private GameSessionManager _session;
        private WorldChunkManager _chunkManager;
        private FloatingOriginManager _floatingOrigin;
        private ISfxService _sfx;

        private GameObject _ghostRaft;
        private GameObject _ghostSailboat;
        private Renderer[] _ghostRaftRends;
        private Renderer[] _ghostSailRends;
        private bool _lastValid;
        private Vector3 _lastDeployPos;
        private float _lastDeployYaw;

        public void Configure(
            Transform cameraTransform,
            GameObject woodenRaftPrefab,
            GameObject explorerSailboatPrefab,
            Material validGhostMat,
            Material invalidGhostMat)
        {
            _cameraTransform = cameraTransform;
            _woodenRaftPrefab = woodenRaftPrefab;
            _explorerSailboatPrefab = explorerSailboatPrefab;
            _validGhostMat = validGhostMat;
            _invalidGhostMat = invalidGhostMat;
        }

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _player = GetComponent<PlayerSurvivalController>();
            _fps = GetComponent<FirstPersonController>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
        }

        private void Update()
        {
            if (_player == null || _input == null || _cameraTransform == null)
            {
                HideGhosts();
                return;
            }
            if ((_session != null && _session.IsInventoryOrPauseOpen) || (_fps != null && _fps.IsOnBoat))
            {
                HideGhosts();
                return;
            }

            ItemDataSO held = _player.ActiveHeldItem;
            BoatKind kind = held != null ? held.deployBoatKind : BoatKind.None;
            if (kind == BoatKind.None)
            {
                HideGhosts();
                return;
            }

            Vector3 fwd = _cameraTransform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = transform.forward;
            fwd.Normalize();
            float dist = kind == BoatKind.ExplorerSailboat ? 6.5f : 4.8f;
            Vector3 candidate = transform.position + fwd * dist;
            candidate.y = IslandTopology.WaterLevel;

            int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
            Vector3 wCand = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(candidate) : candidate;
            float groundY = WorldDensitySampler.SampleSurfaceHeight(wCand.x, wCand.z, seed);
            bool deepEnough = groundY <= -0.55f;

            float clearanceR = kind == BoatKind.ExplorerSailboat ? 1.85f : 1.25f;
            int hits = Physics.OverlapSphereNonAlloc(candidate + Vector3.up * 0.9f, clearanceR, ClearanceBuf, ~0, QueryTriggerInteraction.Ignore);
            bool clear = true;
            for (int i = 0; i < hits; i++)
            {
                if (ClearanceBuf[i] == null) continue;
                if (ClearanceBuf[i].transform.IsChildOf(transform)) continue;
                if (ClearanceBuf[i].GetComponentInParent<BoatController>() != null) { clear = false; break; }
            }

            _lastValid = deepEnough && clear;
            _lastDeployPos = candidate;
            _lastDeployYaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;

            ShowGhost(kind, _lastDeployPos, _lastDeployYaw, _lastValid);

            if (_input.PrimaryPressed)
            {
                if (_lastValid)
                {
                    TryDeployBoatAt(kind, _lastDeployPos, _lastDeployYaw, consumeActiveItem: true);
                }
                else
                {
                    _player.ShowToast(deepEnough ? "Area blocked by another boat." : "Aim at deeper ocean water to launch boat!");
                }
            }
        }

        public BoatController TryDeployBoatAt(BoatKind kind, Vector3 localPos, float yawDeg, bool consumeActiveItem = false, string existingBoatId = null)
        {
            GameObject prefab = kind == BoatKind.ExplorerSailboat ? _explorerSailboatPrefab : _woodenRaftPrefab;
            if (prefab == null) return null;

            if (consumeActiveItem && (_player == null || !_player.TryConsumeActiveItem(1)))
            {
                return null;
            }

            Vector3 spawnPos = new Vector3(localPos.x, IslandTopology.WaterLevel, localPos.z);
            GameObject go = Instantiate(prefab, spawnPos, Quaternion.Euler(0f, yawDeg, 0f));
            BoatController bc = go.GetComponent<BoatController>();
            if (bc != null)
            {
                bc.InitializeId(existingBoatId);
            }
            _sfx?.PlaySfx(SfxKind.WaterSplash, spawnPos, 0.85f);
            _sfx?.PlaySfx(SfxKind.BuildSnap, spawnPos, 0.65f);
            if (consumeActiveItem)
            {
                _player?.ShowToast(kind == BoatKind.ExplorerSailboat ? "Explorer Sailboat launched! Press [E] to board." : "Wooden Raft launched! Press [E] to board.");
            }
            HideGhosts();
            return bc;
        }

        private void HideGhosts()
        {
            if (_ghostRaft != null && _ghostRaft.activeSelf) _ghostRaft.SetActive(false);
            if (_ghostSailboat != null && _ghostSailboat.activeSelf) _ghostSailboat.SetActive(false);
        }

        private void ShowGhost(BoatKind kind, Vector3 pos, float yawDeg, bool valid)
        {
            EnsureGhost(kind);
            bool isSail = kind == BoatKind.ExplorerSailboat;
            if (_ghostRaft != null) _ghostRaft.SetActive(!isSail);
            if (_ghostSailboat != null) _ghostSailboat.SetActive(isSail);

            GameObject active = isSail ? _ghostSailboat : _ghostRaft;
            Renderer[] rends = isSail ? _ghostSailRends : _ghostRaftRends;
            if (active == null) return;
            active.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yawDeg, 0f));
            Material mat = valid ? _validGhostMat : _invalidGhostMat;
            if (mat != null && rends != null)
            {
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i] == null) continue;
                    var arr = rends[i].sharedMaterials;
                    bool diff = false;
                    for (int m = 0; m < arr.Length; m++) if (arr[m] != mat) { diff = true; break; }
                    if (diff)
                    {
                        var repl = new Material[arr.Length];
                        for (int m = 0; m < repl.Length; m++) repl[m] = mat;
                        rends[i].sharedMaterials = repl;
                    }
                }
            }
        }

        private void EnsureGhost(BoatKind kind)
        {
            if (kind == BoatKind.WoodenRaft && _ghostRaft == null && _woodenRaftPrefab != null)
            {
                _ghostRaft = CreateGhostClone(_woodenRaftPrefab, "Ghost_WoodenRaft");
                _ghostRaftRends = _ghostRaft.GetComponentsInChildren<Renderer>(true);
            }
            else if (kind == BoatKind.ExplorerSailboat && _ghostSailboat == null && _explorerSailboatPrefab != null)
            {
                _ghostSailboat = CreateGhostClone(_explorerSailboatPrefab, "Ghost_ExplorerSailboat");
                _ghostSailRends = _ghostSailboat.GetComponentsInChildren<Renderer>(true);
            }
        }

        private static GameObject CreateGhostClone(GameObject prefab, string name)
        {
            GameObject g = Instantiate(prefab);
            g.name = name;
            foreach (var bc in g.GetComponentsInChildren<BoatController>(true)) Destroy(bc);
            foreach (var st in g.GetComponentsInChildren<StorageChestStation>(true)) Destroy(st);
            foreach (var rb in g.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
            foreach (var col in g.GetComponentsInChildren<Collider>(true)) Destroy(col);
            foreach (var l in g.GetComponentsInChildren<Light>(true)) Destroy(l);
            foreach (var ps in g.GetComponentsInChildren<ParticleSystem>(true)) Destroy(ps);
            g.SetActive(false);
            return g;
        }

        private void OnDestroy()
        {
            if (_ghostRaft != null) Destroy(_ghostRaft);
            if (_ghostSailboat != null) Destroy(_ghostSailboat);
        }
    }
}
