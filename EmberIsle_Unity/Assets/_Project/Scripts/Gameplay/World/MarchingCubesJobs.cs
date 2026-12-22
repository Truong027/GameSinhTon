using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Runs 3D sub-chunk density SDF evaluation (17x17x17 = 4913 samples) off the Main Thread
    /// on Unity's Job Worker Thread pool with zero per-chunk heap allocation.
    /// </summary>
    public struct SampleSubChunkDensityJob : IJob
    {
        public Vector3Int SubChunkCoord;
        public int Seed;
        [ReadOnly] public NativeArray<SavedVoxelEditOp> Edits;
        public int EditCount;
        public NativeArray<float> OutDensities;
        public NativeArray<int> OutFlags; // [0]=anySolid, [1]=anyAir

        public void Execute()
        {
            const int S = WorldTerrainConfig.SamplesPerAxis;
            float baseX = SubChunkCoord.x * WorldTerrainConfig.ChunkSizeXZ;
            float baseY = SubChunkCoord.y * WorldTerrainConfig.SubChunkSizeY;
            float baseZ = SubChunkCoord.z * WorldTerrainConfig.ChunkSizeXZ;
            float step = WorldTerrainConfig.VoxelStep;

            int anySolid = 0;
            int anyAir = 0;
            int idx = 0;

            for (int y = 0; y < S; y++)
            {
                float wy = baseY + y * step;
                for (int z = 0; z < S; z++)
                {
                    float wz = baseZ + z * step;
                    for (int x = 0; x < S; x++)
                    {
                        float wx = baseX + x * step;
                        float d;
                        if (wy <= WorldTerrainConfig.BedrockY)
                        {
                            d = 100f;
                        }
                        else
                        {
                            d = WorldDensitySampler.SampleBaseDensity(wx, wy, wz, Seed);
                            if (EditCount > 0)
                            {
                                for (int i = 0; i < EditCount; i++)
                                {
                                    SavedVoxelEditOp op = Edits[i];
                                    float dx = wx - op.worldCenter.x;
                                    float dy = wy - op.worldCenter.y;
                                    float dz = wz - op.worldCenter.z;
                                    float r = op.radius;
                                    float distSq = dx * dx + dy * dy + dz * dz;
                                    if (distSq < r * r)
                                    {
                                        float t = 1f - Mathf.Sqrt(distSq) / r;
                                        d -= t * t * op.strength;
                                    }
                                }
                            }
                        }

                        OutDensities[idx++] = d;
                        if (d > 0f) anySolid = 1;
                        else anyAir = 1;
                    }
                }
            }

            OutFlags[0] = anySolid;
            OutFlags[1] = anyAir;
        }
    }

    /// <summary>
    /// Pre-bakes a Unity Mesh's triangle collision acceleration structure off the Main Thread
    /// so assigning MeshCollider.sharedMesh does not hitch the frame.
    /// </summary>
    public struct BakeMeshColliderJob : IJob
    {
        public EntityId MeshEntityId;

        public void Execute()
        {
            Physics.BakeMesh(MeshEntityId, false);
        }
    }
}
