using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Spatial index of Minecraft-style spherical SDF voxel edits (carves), stored in true world coordinates
    /// so edits survive Floating Origin shifts and serialize cleanly into EmberIsleSaveData.
    /// </summary>
    public sealed class VoxelEditStore
    {
        private readonly List<SavedVoxelEditOp> _allOps = new List<SavedVoxelEditOp>(64);
        private readonly Dictionary<Vector3Int, List<SavedVoxelEditOp>> _bySubChunk = new Dictionary<Vector3Int, List<SavedVoxelEditOp>>(64);

        public int Count => _allOps.Count;

        public void Clear()
        {
            _allOps.Clear();
            _bySubChunk.Clear();
        }

        public void ExportTo(List<SavedVoxelEditOp> dest)
        {
            if (dest == null) return;
            dest.Clear();
            for (int i = 0; i < _allOps.Count; i++) dest.Add(_allOps[i]);
        }

        public void LoadFrom(List<SavedVoxelEditOp> src)
        {
            Clear();
            if (src == null) return;
            var ignored = new List<Vector3Int>(8);
            for (int i = 0; i < src.Count; i++)
            {
                AddOp(src[i], ignored);
            }
        }

        public void AddOp(SavedVoxelEditOp op, List<Vector3Int> affectedOut)
        {
            if (affectedOut != null) affectedOut.Clear();
            _allOps.Add(op);

            float pad = op.radius + WorldTerrainConfig.VoxelStep * 1.5f;
            int minX = Mathf.FloorToInt((op.worldCenter.x - pad) / WorldTerrainConfig.ChunkSizeXZ);
            int maxX = Mathf.FloorToInt((op.worldCenter.x + pad) / WorldTerrainConfig.ChunkSizeXZ);
            int minY = Mathf.Max(WorldTerrainConfig.MinSubChunkY, Mathf.FloorToInt((op.worldCenter.y - pad) / WorldTerrainConfig.SubChunkSizeY));
            int maxY = Mathf.Min(WorldTerrainConfig.MaxSubChunkY, Mathf.FloorToInt((op.worldCenter.y + pad) / WorldTerrainConfig.SubChunkSizeY));
            int minZ = Mathf.FloorToInt((op.worldCenter.z - pad) / WorldTerrainConfig.ChunkSizeXZ);
            int maxZ = Mathf.FloorToInt((op.worldCenter.z + pad) / WorldTerrainConfig.ChunkSizeXZ);

            for (int cy = minY; cy <= maxY; cy++)
            {
                for (int cz = minZ; cz <= maxZ; cz++)
                {
                    for (int cx = minX; cx <= maxX; cx++)
                    {
                        var key = new Vector3Int(cx, cy, cz);
                        if (!_bySubChunk.TryGetValue(key, out List<SavedVoxelEditOp> bucket))
                        {
                            bucket = new List<SavedVoxelEditOp>(4);
                            _bySubChunk[key] = bucket;
                        }
                        bucket.Add(op);
                        affectedOut?.Add(key);
                    }
                }
            }
        }

        public List<SavedVoxelEditOp> GetOpsForSubChunk(Vector3Int key)
        {
            return _bySubChunk.TryGetValue(key, out List<SavedVoxelEditOp> bucket) ? bucket : null;
        }

        public static float EvaluateDelta(Vector3 worldPos, List<SavedVoxelEditOp> chunkOps)
        {
            if (chunkOps == null || chunkOps.Count == 0 || worldPos.y <= WorldTerrainConfig.BedrockY)
            {
                return 0f;
            }

            float delta = 0f;
            for (int i = 0; i < chunkOps.Count; i++)
            {
                SavedVoxelEditOp op = chunkOps[i];
                float dx = worldPos.x - op.worldCenter.x;
                float dy = worldPos.y - op.worldCenter.y;
                float dz = worldPos.z - op.worldCenter.z;
                float distSq = dx * dx + dy * dy + dz * dz;
                float rSq = op.radius * op.radius;
                if (distSq < rSq)
                {
                    float dist = Mathf.Sqrt(distSq);
                    float falloff = 1f - (dist / Mathf.Max(0.1f, op.radius));
                    delta -= op.strength * falloff;
                }
            }
            return delta;
        }
    }
}
