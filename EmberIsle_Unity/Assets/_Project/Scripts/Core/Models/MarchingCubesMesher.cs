using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberIsle.Core
{
    public sealed class MarchingCubesScratch
    {
        public readonly float[] Densities = new float[WorldTerrainConfig.SamplesPerAxis * WorldTerrainConfig.SamplesPerAxis * WorldTerrainConfig.SamplesPerAxis];
        public readonly Vector3[] CornerPos = new Vector3[8];
        public readonly float[] CornerVal = new float[8];
        public readonly Vector3[] CornerGrad = new Vector3[8];
        public readonly Vector3[] EdgeVerts = new Vector3[12];
        public readonly Vector3[] EdgeNorms = new Vector3[12];
        public readonly List<Vector3> Vertices = new List<Vector3>(4096);
        public readonly List<Vector3> Normals = new List<Vector3>(4096);
        public readonly List<int> Triangles = new List<int>(8192);

        public void ClearMeshBuffers()
        {
            Vertices.Clear();
            Normals.Clear();
            Triangles.Clear();
        }
    }

    /// <summary>
    /// Smooth, watertight, outward-winding Marching Cubes &amp; LOD skirt mesher with zero per-chunk heap allocation.
    /// </summary>
    public static class MarchingCubesMesher
    {
        private const int S = WorldTerrainConfig.SamplesPerAxis; // 17
        private const int C = WorldTerrainConfig.CellsPerAxis;   // 16

        private static int Index3D(int x, int y, int z) => (y * S + z) * S + x;

        private static Vector3 SampleGradient(float[] d, int x, int y, int z)
        {
            int x0 = x > 0 ? x - 1 : 0;
            int x1 = x < S - 1 ? x + 1 : S - 1;
            int y0 = y > 0 ? y - 1 : 0;
            int y1 = y < S - 1 ? y + 1 : S - 1;
            int z0 = z > 0 ? z - 1 : 0;
            int z1 = z < S - 1 ? z + 1 : S - 1;

            // Density > 0 is solid, <= 0 is air -> outward normal points along -gradient(density)
            float gx = d[Index3D(x0, y, z)] - d[Index3D(x1, y, z)];
            float gy = d[Index3D(x, y0, z)] - d[Index3D(x, y1, z)];
            float gz = d[Index3D(x, y, z0)] - d[Index3D(x, y, z1)];
            Vector3 g = new Vector3(gx, gy, gz);
            float mag = g.magnitude;
            return mag > 1e-5f ? (g / mag) : Vector3.up;
        }

        private static void Interpolate(
            Vector3 pA, Vector3 pB,
            float dA, float dB,
            Vector3 nA, Vector3 nB,
            out Vector3 outP, out Vector3 outN)
        {
            float denom = dB - dA;
            float t = Mathf.Abs(denom) > 1e-6f ? Mathf.Clamp01((0f - dA) / denom) : 0.5f;
            outP = new Vector3(
                pA.x + (pB.x - pA.x) * t,
                pA.y + (pB.y - pA.y) * t,
                pA.z + (pB.z - pA.z) * t);
            Vector3 n = new Vector3(
                nA.x + (nB.x - nA.x) * t,
                nA.y + (nB.y - nA.y) * t,
                nA.z + (nB.z - nA.z) * t);
            float mag = n.magnitude;
            outN = mag > 1e-5f ? (n / mag) : Vector3.up;
        }

        public static void BuildSubChunk(
            Vector3Int subChunkCoord,
            int seed,
            Func<Vector3, float> editDeltaFn,
            MarchingCubesScratch scratch,
            out bool hasGeometry)
        {
            scratch.ClearMeshBuffers();
            hasGeometry = false;

            float baseX = subChunkCoord.x * WorldTerrainConfig.ChunkSizeXZ;
            float baseY = subChunkCoord.y * WorldTerrainConfig.SubChunkSizeY;
            float baseZ = subChunkCoord.z * WorldTerrainConfig.ChunkSizeXZ;
            float step = WorldTerrainConfig.VoxelStep;

            bool anySolid = false;
            bool anyAir = false;
            float[] dens = scratch.Densities;

            for (int y = 0; y < S; y++)
            {
                float wy = baseY + y * step;
                for (int z = 0; z < S; z++)
                {
                    float wz = baseZ + z * step;
                    for (int x = 0; x < S; x++)
                    {
                        float wx = baseX + x * step;
                        float d = WorldDensitySampler.SampleBaseDensity(wx, wy, wz, seed);
                        if (editDeltaFn != null && wy > WorldTerrainConfig.BedrockY)
                        {
                            d += editDeltaFn(new Vector3(wx, wy, wz));
                        }
                        if (wy <= WorldTerrainConfig.BedrockY) d = 100f;
                        dens[Index3D(x, y, z)] = d;
                        if (d > 0f) anySolid = true;
                        else anyAir = true;
                    }
                }
            }

            if (!anySolid || !anyAir)
            {
                return;
            }

            ExtractSurfaceFromDensities(dens, scratch, out hasGeometry);
        }

        public static void BuildSubChunkFromDensities(
            float[] densities,
            bool anySolid,
            bool anyAir,
            MarchingCubesScratch scratch,
            out bool hasGeometry)
        {
            scratch.ClearMeshBuffers();
            hasGeometry = false;
            if (!anySolid || !anyAir) return;
            ExtractSurfaceFromDensities(densities, scratch, out hasGeometry);
        }

        private static void ExtractSurfaceFromDensities(
            float[] dens,
            MarchingCubesScratch scratch,
            out bool hasGeometry)
        {
            hasGeometry = false;
            float step = WorldTerrainConfig.VoxelStep;

            List<Vector3> verts = scratch.Vertices;
            List<Vector3> norms = scratch.Normals;
            List<int> tris = scratch.Triangles;
            Vector3[] edgeV = scratch.EdgeVerts;
            Vector3[] edgeN = scratch.EdgeNorms;
            Vector3[] cGrad = scratch.CornerGrad;

            Vector3[] cPos = scratch.CornerPos;
            float[] cVal = scratch.CornerVal;

            for (int y = 0; y < C; y++)
            {
                for (int z = 0; z < C; z++)
                {
                    for (int x = 0; x < C; x++)
                    {
                        int cubeIdx = 0;
                        for (int c = 0; c < 8; c++)
                        {
                            int cx = x + MarchingCubesTables.CornerX[c];
                            int cy = y + MarchingCubesTables.CornerY[c];
                            int cz = z + MarchingCubesTables.CornerZ[c];
                            float val = dens[Index3D(cx, cy, cz)];
                            cVal[c] = val;
                            if (val > 0f) cubeIdx |= (1 << c);
                        }

                        int edgeMask = MarchingCubesTables.EdgeTable[cubeIdx];
                        if (edgeMask == 0) continue;

                        for (int c = 0; c < 8; c++)
                        {
                            int cx = x + MarchingCubesTables.CornerX[c];
                            int cy = y + MarchingCubesTables.CornerY[c];
                            int cz = z + MarchingCubesTables.CornerZ[c];
                            cPos[c] = new Vector3(cx * step, cy * step, cz * step);
                            cGrad[c] = SampleGradient(dens, cx, cy, cz);
                        }

                        for (int e = 0; e < 12; e++)
                        {
                            if ((edgeMask & (1 << e)) == 0) continue;
                            int a = MarchingCubesTables.EdgeA[e];
                            int b = MarchingCubesTables.EdgeB[e];
                            Interpolate(cPos[a], cPos[b], cVal[a], cVal[b], cGrad[a], cGrad[b], out edgeV[e], out edgeN[e]);
                        }

                        for (int t = 0; t < 16; t += 3)
                        {
                            int e0 = MarchingCubesTables.TriTable[cubeIdx, t];
                            if (e0 < 0) break;
                            int e1 = MarchingCubesTables.TriTable[cubeIdx, t + 1];
                            int e2 = MarchingCubesTables.TriTable[cubeIdx, t + 2];

                            Vector3 v0 = edgeV[e0];
                            Vector3 v1 = edgeV[e1];
                            Vector3 v2 = edgeV[e2];
                            Vector3 n0 = edgeN[e0];
                            Vector3 n1 = edgeN[e1];
                            Vector3 n2 = edgeN[e2];

                            // Enforce strict outward winding in Unity's left-handed frame
                            Vector3 faceN = Vector3.Cross(v1 - v0, v2 - v0);
                            Vector3 avgN = n0 + n1 + n2;
                            int baseIdx = verts.Count;
                            if (Vector3.Dot(faceN, avgN) < 0f)
                            {
                                verts.Add(v0); verts.Add(v2); verts.Add(v1);
                                norms.Add(n0); norms.Add(n2); norms.Add(n1);
                            }
                            else
                            {
                                verts.Add(v0); verts.Add(v1); verts.Add(v2);
                                norms.Add(n0); norms.Add(n1); norms.Add(n2);
                            }
                            tris.Add(baseIdx);
                            tris.Add(baseIdx + 1);
                            tris.Add(baseIdx + 2);
                        }
                    }
                }
            }

            hasGeometry = tris.Count > 0;
        }

        /// <summary>
        /// Builds a lightweight LOD heightfield surface mesh for distant chunks (192m..600m) with downward skirts
        /// to seal seams cleanly between adjacent LOD rings.
        /// </summary>
        public static void BuildLodSurfaceChunk(
            int cx, int cz,
            int seed,
            int sizeMeters,
            int gridRes,
            float skirtDepth,
            MarchingCubesScratch scratch)
        {
            scratch.ClearMeshBuffers();
            List<Vector3> verts = scratch.Vertices;
            List<Vector3> norms = scratch.Normals;
            List<int> tris = scratch.Triangles;

            float baseX = cx * WorldTerrainConfig.ChunkSizeXZ;
            float baseZ = cz * WorldTerrainConfig.ChunkSizeXZ;
            float step = sizeMeters / (float)gridRes;
            int stride = gridRes + 1;

            for (int iz = 0; iz <= gridRes; iz++)
            {
                float lz = iz * step;
                float wz = baseZ + lz;
                for (int ix = 0; ix <= gridRes; ix++)
                {
                    float lx = ix * step;
                    float wx = baseX + lx;
                    float h = WorldDensitySampler.SampleSurfaceHeight(wx, wz, seed);
                    float hx = WorldDensitySampler.SampleSurfaceHeight(wx + 2f, wz, seed) - WorldDensitySampler.SampleSurfaceHeight(wx - 2f, wz, seed);
                    float hz = WorldDensitySampler.SampleSurfaceHeight(wx, wz + 2f, seed) - WorldDensitySampler.SampleSurfaceHeight(wx, wz - 2f, seed);
                    Vector3 n = new Vector3(-hx, 4f, -hz).normalized;
                    verts.Add(new Vector3(lx, h, lz));
                    norms.Add(n);
                }
            }

            for (int iz = 0; iz < gridRes; iz++)
            {
                for (int ix = 0; ix < gridRes; ix++)
                {
                    int a = iz * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            // Downward skirts along all 4 edges so zero cracks show between LOD transitions
            void AddSkirtEdge(int i0, int i1, Vector3 nOut)
            {
                Vector3 p0 = verts[i0];
                Vector3 p1 = verts[i1];
                int bi = verts.Count;
                verts.Add(p0); verts.Add(p1);
                verts.Add(new Vector3(p0.x, p0.y - skirtDepth, p0.z));
                verts.Add(new Vector3(p1.x, p1.y - skirtDepth, p1.z));
                norms.Add(nOut); norms.Add(nOut); norms.Add(nOut); norms.Add(nOut);
                tris.Add(bi); tris.Add(bi + 2); tris.Add(bi + 1);
                tris.Add(bi + 1); tris.Add(bi + 2); tris.Add(bi + 3);
            }

            for (int i = 0; i < gridRes; i++)
            {
                AddSkirtEdge(i, i + 1, Vector3.back);                                       // South edge
                AddSkirtEdge(gridRes * stride + i + 1, gridRes * stride + i, Vector3.forward); // North edge
                AddSkirtEdge((i + 1) * stride, i * stride, Vector3.left);                   // West edge
                AddSkirtEdge(i * stride + gridRes, (i + 1) * stride + gridRes, Vector3.right); // East edge
            }
        }
    }
}
