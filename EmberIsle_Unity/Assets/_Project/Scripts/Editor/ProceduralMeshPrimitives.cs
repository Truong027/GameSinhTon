using System.Collections.Generic;
using UnityEngine;

namespace EmberIsle.Editor
{
    public sealed class LowPolyMeshBuilder
    {
        private readonly List<Vector3> _verts = new List<Vector3>(512);
        private readonly List<Color> _colors = new List<Color>(512);
        private readonly List<int> _tris = new List<int>(512);

        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int idx = _verts.Count;
            _verts.Add(a);
            _verts.Add(b);
            _verts.Add(c);
            _colors.Add(color);
            _colors.Add(color);
            _colors.Add(color);
            _tris.Add(idx);
            _tris.Add(idx + 1);
            _tris.Add(idx + 2);
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            AddTriangle(a, b, c, color);
            AddTriangle(a, c, d, color);
        }

        public void AddBox(Vector3 center, Vector3 size, Quaternion rotation, Color color)
        {
            Vector3 h = size * 0.5f;
            Vector3[] p =
            {
                center + rotation * new Vector3(-h.x, -h.y, -h.z),
                center + rotation * new Vector3( h.x, -h.y, -h.z),
                center + rotation * new Vector3( h.x,  h.y, -h.z),
                center + rotation * new Vector3(-h.x,  h.y, -h.z),
                center + rotation * new Vector3(-h.x, -h.y,  h.z),
                center + rotation * new Vector3( h.x, -h.y,  h.z),
                center + rotation * new Vector3( h.x,  h.y,  h.z),
                center + rotation * new Vector3(-h.x,  h.y,  h.z)
            };

            AddQuad(p[0], p[3], p[2], p[1], color); // back
            AddQuad(p[5], p[6], p[7], p[4], color); // front
            AddQuad(p[4], p[7], p[3], p[0], color); // left
            AddQuad(p[1], p[2], p[6], p[5], color); // right
            AddQuad(p[3], p[7], p[6], p[2], color); // top
            AddQuad(p[4], p[0], p[1], p[5], color); // bottom
        }

        public void AddCylinder(Vector3 bottomCenter, Vector3 topCenter, float bottomRadius, float topRadius, int sides, Color color)
        {
            Vector3 axis = topCenter - bottomCenter;
            if (axis.sqrMagnitude < 1e-6f) return;

            Quaternion rot = Quaternion.FromToRotation(Vector3.up, axis.normalized);
            Vector3[] bPts = new Vector3[sides];
            Vector3[] tPts = new Vector3[sides];

            for (int i = 0; i < sides; i++)
            {
                float ang = (i / (float)sides) * Mathf.PI * 2f;
                Vector3 dir = rot * new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                bPts[i] = bottomCenter + dir * bottomRadius;
                tPts[i] = topCenter + dir * topRadius;
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                AddQuad(bPts[i], tPts[i], tPts[next], bPts[next], color);
                if (bottomRadius > 0.001f) AddTriangle(bottomCenter, bPts[i], bPts[next], color * 0.9f);
                if (topRadius > 0.001f) AddTriangle(topCenter, tPts[next], tPts[i], color * 1.05f);
            }
        }

        public void AddCone(Vector3 baseCenter, Vector3 tip, float radius, int sides, Color color)
        {
            AddCylinder(baseCenter, tip, radius, 0.001f, sides, color);
        }

        public void AddOctahedron(Vector3 center, Vector3 scale, Quaternion rot, Color color)
        {
            Vector3 px = center + rot * new Vector3(scale.x, 0f, 0f);
            Vector3 nx = center + rot * new Vector3(-scale.x, 0f, 0f);
            Vector3 py = center + rot * new Vector3(0f, scale.y, 0f);
            Vector3 ny = center + rot * new Vector3(0f, -scale.y, 0f);
            Vector3 pz = center + rot * new Vector3(0f, 0f, scale.z);
            Vector3 nz = center + rot * new Vector3(0f, 0f, -scale.z);

            AddTriangle(py, pz, px, color);
            AddTriangle(py, px, nz, color * 0.96f);
            AddTriangle(py, nz, nx, color * 0.92f);
            AddTriangle(py, nx, pz, color * 0.98f);
            AddTriangle(ny, px, pz, color * 0.85f);
            AddTriangle(ny, nz, px, color * 0.82f);
            AddTriangle(ny, nx, nz, color * 0.80f);
            AddTriangle(ny, pz, nx, color * 0.84f);
        }

        public void AddRock(Vector3 center, Vector3 scale, int seed, Color color)
        {
            var rng = new System.Random(seed);
            Vector3[] dirs =
            {
                new Vector3(0f, 1f, 0f),
                new Vector3(0f, -1f, 0f),
                new Vector3(1f, 0.15f, 0.2f),
                new Vector3(-1f, 0.1f, -0.15f),
                new Vector3(0.2f, 0.15f, 1f),
                new Vector3(-0.15f, 0.2f, -1f)
            };

            for (int i = 0; i < dirs.Length; i++)
            {
                float jitter = 0.78f + (float)rng.NextDouble() * 0.42f;
                dirs[i] = center + Vector3.Scale(dirs[i].normalized * jitter, scale);
            }

            AddTriangle(dirs[0], dirs[4], dirs[2], color);
            AddTriangle(dirs[0], dirs[2], dirs[5], color * 0.94f);
            AddTriangle(dirs[0], dirs[5], dirs[3], color * 0.90f);
            AddTriangle(dirs[0], dirs[3], dirs[4], color * 0.96f);
            AddTriangle(dirs[1], dirs[2], dirs[4], color * 0.84f);
            AddTriangle(dirs[1], dirs[5], dirs[2], color * 0.80f);
            AddTriangle(dirs[1], dirs[3], dirs[5], color * 0.78f);
            AddTriangle(dirs[1], dirs[4], dirs[3], color * 0.82f);
        }

        public Mesh Build(string meshName)
        {
            var mesh = new Mesh { name = meshName };
            if (_verts.Count > 65000)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.SetVertices(_verts);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
