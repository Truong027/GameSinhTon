using System;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Keeps player and nearby physics geometry within +/-512m of Unity's local origin across the 8km x 8km world,
    /// eliminating float precision jitter while publishing _WorldOriginOffset to shaders globally.
    /// Shifts snap strictly to ChunkSizeXZ (32m) multiples.
    /// </summary>
    public sealed class FloatingOriginManager : MonoBehaviour
    {
        public const float ShiftThreshold = 512f;

        private static readonly int WorldOriginOffsetId = Shader.PropertyToID("_WorldOriginOffset");

        [SerializeField] private Transform _starterWorldRoot;
        [SerializeField] private Transform _storyLandmarksRoot;
        private Transform _managedVegRoot;
        private Transform _managedChunkRoot;
        private Transform _managedStructRoot;
        private Transform _extraWorldRoot;

        public Vector3 WorldOriginOffset { get; private set; }
        public Transform StarterWorldRoot => _starterWorldRoot;
        public Transform StoryLandmarksRoot => _storyLandmarksRoot;

        public event Action<Vector3> OnOriginShifted;

        public void Configure(Transform starterWorldRoot, Transform storyLandmarksRoot = null)
        {
            _starterWorldRoot = starterWorldRoot;
            _storyLandmarksRoot = storyLandmarksRoot;
        }

        public void RegisterManagedRoots(Transform chunkRoot, Transform vegRoot, Transform structRoot = null)
        {
            if (chunkRoot != null) _managedChunkRoot = chunkRoot;
            if (vegRoot != null) _managedVegRoot = vegRoot;
            if (structRoot != null) _managedStructRoot = structRoot;
        }

        public void RegisterExtraWorldRoot(Transform root)
        {
            _extraWorldRoot = root;
        }

        private bool IsUnderManagedRoot(Transform t)
        {
            if (t == null) return false;
            if (_starterWorldRoot != null && t.IsChildOf(_starterWorldRoot)) return true;
            if (_storyLandmarksRoot != null && t.IsChildOf(_storyLandmarksRoot)) return true;
            if (_managedChunkRoot != null && t.IsChildOf(_managedChunkRoot)) return true;
            if (_managedVegRoot != null && t.IsChildOf(_managedVegRoot)) return true;
            if (_managedStructRoot != null && t.IsChildOf(_managedStructRoot)) return true;
            if (_extraWorldRoot != null && t.IsChildOf(_extraWorldRoot)) return true;
            return false;
        }

        private void SyncManagedRootPositions()
        {
            Vector3 neg = -WorldOriginOffset;
            if (_starterWorldRoot != null) _starterWorldRoot.position = neg;
            if (_storyLandmarksRoot != null) _storyLandmarksRoot.position = neg;
        }

        private void Awake()
        {
            Shader.SetGlobalVector(WorldOriginOffsetId, WorldOriginOffset);
            SyncManagedRootPositions();
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(WorldOriginOffsetId, Vector3.zero);
        }

        public Vector3 ToWorldPosition(Vector3 localPos) => localPos + WorldOriginOffset;
        public Vector3 ToLocalPosition(Vector3 worldPos) => worldPos - WorldOriginOffset;

        public void ResetOrigin()
        {
            if (WorldOriginOffset.sqrMagnitude > 0.001f)
            {
                Vector3 delta = WorldOriginOffset;
                WorldOriginOffset = Vector3.zero;
                Shader.SetGlobalVector(WorldOriginOffsetId, Vector3.zero);
                SyncManagedRootPositions();
                if (_extraWorldRoot != null) _extraWorldRoot.position += delta;
                OnOriginShifted?.Invoke(delta);
            }
            else
            {
                WorldOriginOffset = Vector3.zero;
                Shader.SetGlobalVector(WorldOriginOffsetId, Vector3.zero);
                SyncManagedRootPositions();
            }
        }

        public bool CheckAndShiftIfNeeded(Transform playerTransform)
        {
            if (playerTransform == null) return false;
            Vector3 p = playerTransform.position;
            if (Mathf.Abs(p.x) <= ShiftThreshold && Mathf.Abs(p.z) <= ShiftThreshold)
            {
                return false;
            }

            float step = WorldTerrainConfig.ChunkSizeXZ;
            float shiftX = Mathf.Round(p.x / step) * step;
            float shiftZ = Mathf.Round(p.z / step) * step;
            if (Mathf.Abs(shiftX) < step && Mathf.Abs(shiftZ) < step) return false;

            ApplyShift(new Vector3(shiftX, 0f, shiftZ), playerTransform);
            return true;
        }

        public void ApplyShift(Vector3 positiveWorldOffsetDelta, Transform playerTransform)
        {
            Vector3 localMove = -positiveWorldOffsetDelta;
            WorldOriginOffset += positiveWorldOffsetDelta;
            Shader.SetGlobalVector(WorldOriginOffsetId, WorldOriginOffset);

            // Shift player Rigidbody + transform cleanly
            if (playerTransform != null)
            {
                Rigidbody rb = playerTransform.GetComponent<Rigidbody>();
                Vector3 targetPos = playerTransform.position + localMove;
                playerTransform.position = targetPos;
                if (rb != null) rb.position = targetPos;
            }

            SyncManagedRootPositions();

            if (_extraWorldRoot != null)
            {
                _extraWorldRoot.position += localMove;
            }

            // Shift world-space dynamic entities (never UI Canvases, Preview Studios, or children of managed roots!)
            PlacedBuildPieceMarker[] buildings = FindObjectsByType<PlacedBuildPieceMarker>();
            for (int i = 0; i < buildings.Length; i++)
            {
                if (buildings[i] != null && !IsUnderManagedRoot(buildings[i].transform)) buildings[i].transform.position += localMove;
            }

            ResourceNode[] nodes = FindObjectsByType<ResourceNode>();
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && !IsUnderManagedRoot(nodes[i].transform) && nodes[i].transform.parent == null) nodes[i].transform.position += localMove;
            }

            WorldItemPickup[] pickups = FindObjectsByType<WorldItemPickup>();
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null && !IsUnderManagedRoot(pickups[i].transform)) pickups[i].transform.position += localMove;
            }

            NightCreatureAI[] aiList = FindObjectsByType<NightCreatureAI>();
            for (int i = 0; i < aiList.Length; i++)
            {
                if (aiList[i] != null && !IsUnderManagedRoot(aiList[i].transform)) aiList[i].transform.position += localMove;
            }

            DeathPouchInteractable[] pouches = FindObjectsByType<DeathPouchInteractable>();
            for (int i = 0; i < pouches.Length; i++)
            {
                if (pouches[i] != null && !IsUnderManagedRoot(pouches[i].transform)) pouches[i].transform.position += localMove;
            }

            for (int i = 0; i < BoatController.AllBoats.Count; i++)
            {
                BoatController boat = BoatController.AllBoats[i];
                if (boat == null || IsUnderManagedRoot(boat.transform)) continue;
                boat.ApplyOriginShift(localMove);
            }

            OnOriginShifted?.Invoke(localMove);
            Physics.SyncTransforms();
        }
    }
}
