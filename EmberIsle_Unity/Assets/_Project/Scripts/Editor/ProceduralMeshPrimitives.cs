using System.Collections.Generic;
using UnityEngine;

namespace EmberIsle.Editor
{
    public enum PbrMatId
    {
        BarkPine = 0,
        WoodTimber = 1,
        StoneFlint = 2,
        IronForged = 3,
        IronOre = 4,
        FoliagePine = 5,
        LeatherFabric = 6,
        MeatRaw = 7,
        MeatCooked = 8,
        MeatBurnt = 9,
        SkinBoar = 10,
        SkinStalker = 11,
        SkinHuman = 12,
        CrystalConduit = 13,
        BerryOrganic = 14,
        TerrainGrass = 15,
        EmberGlow = 16,
        PaperParchment = 17,
        StalkerEyeGlow = 18,
        FoliageCard = 19,
        GrassField = 20,
        FernCard = 21,
        BushLeafCard = 22,
        ForestFloor = 23,
        SoilWet = 24,
        FishScale = 25,
        ClothTunic = 26,
        ClothTrousers = 27,
        HairMat = 28,
        EyeSclera = 29,
        EyeIris = 30,
        MetalCopper = 31,
        MetalBronze = 32,
        MetalSteel = 33,
        MetalSilver = 34,
        MetalGold = 35,
        CrystalGem = 36,
        ObsidianGlass = 37,
        WoodNeutral = 38,
        StoneNeutral = 39,
        ProduceRed = 40,
        ProduceOrange = 41,
        ProduceYellow = 42,
        ProduceGreen = 43,
        ProducePurple = 44,
        ProduceCream = 45,
        ProducePeach = 46,
        ProduceBrown = 47,
        ProduceCopper = 48,
        LeafFresh = 49,
        LeafDeep = 50,
        LeafSage = 51,
        LeafWheat = 52,
        PetalRed = 53,
        PetalGold = 54,
        PetalViolet = 55,
        PetalWhite = 56,
        PetalPink = 57,
        FishSilverScale = 58,
        FishReefStripe = 59,
        FishSpottedSkin = 60,
        CrustaceanShell = 61,
        CephalopodWetSkin = 62,
        FishEyeGloss = 63,
        DryGrassStraw = 64,
        DryGrassCard = 65
    }

    public sealed class PbrMeshBuilder
    {
        private readonly List<Vector3> _verts = new List<Vector3>(1024);
        private readonly List<Vector2> _uvs = new List<Vector2>(1024);
        private readonly Dictionary<int, List<int>> _submeshTris = new Dictionary<int, List<int>>(8);
        private readonly List<PbrMatId> _slotOrder = new List<PbrMatId>(8);
        private readonly Dictionary<PbrMatId, int> _matToSubmesh = new Dictionary<PbrMatId, int>(8);

        private int GetSubmesh(PbrMatId mat)
        {
            if (!_matToSubmesh.TryGetValue(mat, out int idx))
            {
                idx = _slotOrder.Count;
                _slotOrder.Add(mat);
                _matToSubmesh[mat] = idx;
                _submeshTris[idx] = new List<int>(256);
            }
            return idx;
        }

        private int AddVertex(Vector3 p, Vector2 uv)
        {
            int idx = _verts.Count;
            _verts.Add(p);
            _uvs.Add(uv);
            return idx;
        }

        private void AddTriIndices(int submesh, int a, int b, int c)
        {
            List<int> list = _submeshTris[submesh];
            list.Add(a);
            list.Add(b);
            list.Add(c);
        }

        public void AddUvBox(Vector3 center, Vector3 size, Quaternion rot, PbrMatId mat, float uvScale = 1.0f)
        {
            int sub = GetSubmesh(mat);
            Vector3 h = size * 0.5f;
            Vector3[] c =
            {
                center + rot * new Vector3(-h.x, -h.y, -h.z),
                center + rot * new Vector3( h.x, -h.y, -h.z),
                center + rot * new Vector3( h.x,  h.y, -h.z),
                center + rot * new Vector3(-h.x,  h.y, -h.z),
                center + rot * new Vector3(-h.x, -h.y,  h.z),
                center + rot * new Vector3( h.x, -h.y,  h.z),
                center + rot * new Vector3( h.x,  h.y,  h.z),
                center + rot * new Vector3(-h.x,  h.y,  h.z)
            };

            AddFaceQuad(sub, c[0], c[3], c[2], c[1], size.x * uvScale, size.y * uvScale);
            AddFaceQuad(sub, c[5], c[6], c[7], c[4], size.x * uvScale, size.y * uvScale);
            AddFaceQuad(sub, c[4], c[7], c[3], c[0], size.z * uvScale, size.y * uvScale);
            AddFaceQuad(sub, c[1], c[2], c[6], c[5], size.z * uvScale, size.y * uvScale);
            AddFaceQuad(sub, c[3], c[7], c[6], c[2], size.x * uvScale, size.z * uvScale);
            AddFaceQuad(sub, c[4], c[0], c[1], c[5], size.x * uvScale, size.z * uvScale);
        }

        private void AddFaceQuad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uSize, float vSize)
        {
            float u = Mathf.Max(0.2f, uSize);
            float v = Mathf.Max(0.2f, vSize);
            int i0 = AddVertex(a, new Vector2(0f, 0f));
            int i1 = AddVertex(b, new Vector2(0f, v));
            int i2 = AddVertex(c, new Vector2(u, v));
            int i3 = AddVertex(d, new Vector2(u, 0f));
            AddTriIndices(sub, i0, i1, i2);
            AddTriIndices(sub, i0, i2, i3);
        }

        public void AddSmoothTube(Vector3[] points, float[] radii, int sides, PbrMatId mat, bool capEnds = true, float uvTiling = 1f)
        {
            if (points == null || points.Length < 2) return;
            int sub = GetSubmesh(mat);
            int rings = points.Length;
            int stride = sides + 1;
            int baseVert = _verts.Count;

            Vector3 prevDir = (points[1] - points[0]).normalized;
            Quaternion prevRot = Quaternion.FromToRotation(Vector3.up, prevDir.sqrMagnitude > 1e-6f ? prevDir : Vector3.up);
            float accumLen = 0f;

            for (int r = 0; r < rings; r++)
            {
                Vector3 dir = r < rings - 1 ? (points[r + 1] - points[r]).normalized : (points[r] - points[r - 1]).normalized;
                if (dir.sqrMagnitude < 1e-6f) dir = Vector3.up;
                if (r > 0)
                {
                    accumLen += Vector3.Distance(points[r], points[r - 1]);
                    prevRot = Quaternion.FromToRotation(prevDir, dir) * prevRot;
                    prevDir = dir;
                }

                float radius = radii != null && r < radii.Length ? radii[r] : 0.05f;
                for (int s = 0; s <= sides; s++)
                {
                    float u = (float)s / sides;
                    float ang = u * Mathf.PI * 2f;
                    Vector3 radial = prevRot * new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    AddVertex(points[r] + radial * radius, new Vector2(u * uvTiling, accumLen * uvTiling * 2f));
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int i00 = baseVert + r * stride + s;
                    int i10 = baseVert + (r + 1) * stride + s;
                    int i11 = baseVert + (r + 1) * stride + s + 1;
                    int i01 = baseVert + r * stride + s + 1;
                    AddTriIndices(sub, i00, i10, i11);
                    AddTriIndices(sub, i00, i11, i01);
                }
            }

            if (capEnds)
            {
                AddCapFan(sub, points[0], radii[0], sides, Quaternion.FromToRotation(Vector3.up, (points[1] - points[0]).normalized), true);
                AddCapFan(sub, points[rings - 1], radii[rings - 1], sides, prevRot, false);
            }
        }

        public void AddSmoothCylinder(Vector3 bottom, Vector3 top, float rBottom, float rTop, int sides, PbrMatId mat, bool capEnds = true, float uvTiling = 1f)
        {
            Vector3 mid = (bottom + top) * 0.5f;
            float rMid = (rBottom + rTop) * 0.5f;
            AddSmoothTube(new[] { bottom, mid, top }, new[] { rBottom, rMid, rTop }, sides, mat, capEnds, uvTiling);
        }

        private void AddCapFan(int sub, Vector3 center, float radius, int sides, Quaternion rot, bool flip)
        {
            if (radius <= 0.002f) return;
            int cIdx = AddVertex(center, new Vector2(0.5f, 0.5f));
            int firstRing = _verts.Count;
            for (int s = 0; s <= sides; s++)
            {
                float ang = ((float)s / sides) * Mathf.PI * 2f;
                Vector3 radial = rot * new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                AddVertex(center + radial * radius, new Vector2(0.5f + Mathf.Cos(ang) * 0.45f, 0.5f + Mathf.Sin(ang) * 0.45f));
            }
            for (int s = 0; s < sides; s++)
            {
                int a = firstRing + s;
                int b = firstRing + s + 1;
                if (flip) AddTriIndices(sub, cIdx, a, b);
                else AddTriIndices(sub, cIdx, b, a);
            }
        }

        public void AddSmoothSphere(Vector3 center, Vector3 scale, Quaternion rot, int latSteps, int lonSteps, PbrMatId mat, int noiseSeed = 0, float noiseAmp = 0f)
        {
            int sub = GetSubmesh(mat);
            int stride = lonSteps + 1;
            int baseVert = _verts.Count;

            for (int lat = 0; lat <= latSteps; lat++)
            {
                float v = (float)lat / latSteps;
                float phi = v * Mathf.PI;
                for (int lon = 0; lon <= lonSteps; lon++)
                {
                    float u = (float)lon / lonSteps;
                    float theta = u * Mathf.PI * 2f;

                    Vector3 unit = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta));

                    float disp = 1f;
                    if (noiseAmp > 0.0001f)
                    {
                        float n1 = Mathf.PerlinNoise(unit.x * 2.1f + noiseSeed * 0.37f, unit.z * 2.1f + unit.y * 1.4f);
                        float n2 = Mathf.PerlinNoise(unit.y * 4.2f - noiseSeed * 0.19f, unit.x * 3.8f);
                        disp += ((n1 * 0.65f + n2 * 0.35f) - 0.5f) * 2f * noiseAmp;
                    }

                    Vector3 local = Vector3.Scale(unit * disp, scale);
                    AddVertex(center + rot * local, new Vector2(u * 2f, v));
                }
            }

            for (int lat = 0; lat < latSteps; lat++)
            {
                for (int lon = 0; lon < lonSteps; lon++)
                {
                    int i00 = baseVert + lat * stride + lon;
                    int i10 = baseVert + (lat + 1) * stride + lon;
                    int i11 = baseVert + (lat + 1) * stride + lon + 1;
                    int i01 = baseVert + lat * stride + lon + 1;
                    AddTriIndices(sub, i00, i01, i11);
                    AddTriIndices(sub, i00, i11, i10);
                }
            }
        }

        public void AddBeveledBlade(Vector3 center, Quaternion rot, float length, float backHeight, float frontHeight, float backThick, float edgeThick, PbrMatId mat)
        {
            int sub = GetSubmesh(mat);
            float hl = length * 0.5f;
            float hb = backHeight * 0.5f;
            float hf = frontHeight * 0.5f;
            float tb = backThick * 0.5f;
            float te = edgeThick * 0.5f;

            Vector3[] p =
            {
                center + rot * new Vector3(-tb, -hb, -hl), // 0 back bottom left
                center + rot * new Vector3( tb, -hb, -hl), // 1 back bottom right
                center + rot * new Vector3( tb,  hb, -hl), // 2 back top right
                center + rot * new Vector3(-tb,  hb, -hl), // 3 back top left
                center + rot * new Vector3(-te, -hf,  hl), // 4 edge bottom left
                center + rot * new Vector3( te, -hf,  hl), // 5 edge bottom right
                center + rot * new Vector3( te,  hf,  hl), // 6 edge top right
                center + rot * new Vector3(-te,  hf,  hl)  // 7 edge top left
            };

            AddFaceQuad(sub, p[0], p[3], p[2], p[1], 0.5f, 0.5f);
            AddFaceQuad(sub, p[5], p[6], p[7], p[4], 0.5f, 0.5f);
            AddFaceQuad(sub, p[4], p[7], p[3], p[0], 0.8f, 0.6f);
            AddFaceQuad(sub, p[1], p[2], p[6], p[5], 0.8f, 0.6f);
            AddFaceQuad(sub, p[3], p[7], p[6], p[2], 0.6f, 0.4f);
            AddFaceQuad(sub, p[4], p[0], p[1], p[5], 0.6f, 0.4f);
        }

        public void AddPineCanopyTier(Vector3 baseCenter, float radius, float height, int fronds, PbrMatId mat, int seed)
        {
            for (int i = 0; i < fronds; i++)
            {
                float ang = (i / (float)fronds) * Mathf.PI * 2f + seed * 0.4f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 start = baseCenter + Vector3.up * (height * 0.55f);
                Vector3 mid = baseCenter + dir * (radius * 0.55f) + Vector3.up * (height * 0.28f);
                Vector3 tip = baseCenter + dir * radius - Vector3.up * 0.18f;
                AddSmoothTube(new[] { start, mid, tip }, new[] { radius * 0.24f, radius * 0.30f, 0.04f }, 7, mat, true, 1.5f);
            }
            AddSmoothSphere(baseCenter + Vector3.up * (height * 0.5f), new Vector3(radius * 0.55f, height * 0.55f, radius * 0.55f), Quaternion.identity, 6, 10, mat, seed, 0.16f);
        }

        public void AddFoliageCard(Vector3 origin, Quaternion rot, float width, float height, float droopBend, PbrMatId mat)
        {
            int sub = GetSubmesh(mat);
            int cols = 2;
            int rows = 3;
            int stride = cols + 1;
            int baseVert = _verts.Count;

            for (int r = 0; r <= rows; r++)
            {
                float v = (float)r / rows;
                float z = v * height;
                float yBend = -droopBend * (v * v);
                for (int c = 0; c <= cols; c++)
                {
                    float u = (float)c / cols;
                    float x = (u - 0.5f) * width;
                    float cup = (1f - Mathf.Abs(u - 0.5f) * 2f) * 0.08f * width;
                    Vector3 local = new Vector3(x, yBend + cup, z);
                    AddVertex(origin + rot * local, new Vector2(u, v));
                }
            }

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int i00 = baseVert + r * stride + c;
                    int i10 = baseVert + (r + 1) * stride + c;
                    int i11 = baseVert + (r + 1) * stride + c + 1;
                    int i01 = baseVert + r * stride + c + 1;
                    AddTriIndices(sub, i00, i10, i11);
                    AddTriIndices(sub, i00, i11, i01);
                }
            }
        }

        public void AddGrassClump(Vector3 basePos, float width, float height, float yawDeg, PbrMatId mat)
        {
            int sub = GetSubmesh(mat);
            for (int b = 0; b < 4; b++)
            {
                float pitchLean = ((b % 2 == 0) ? 10f : -10f);
                Quaternion rot = Quaternion.Euler(pitchLean, yawDeg + b * 45f, 0f);
                Vector3 right = rot * new Vector3(width * 0.5f, 0f, 0f);
                Vector3 lean = rot * new Vector3(0f, 0f, width * 0.16f);

                int i0 = AddVertex(basePos - right, new Vector2(0f, 0f));
                int i1 = AddVertex(basePos + right, new Vector2(1f, 0f));
                int i2 = AddVertex(basePos + right * 0.65f + Vector3.up * (height * 0.55f) + lean * 0.4f, new Vector2(0.88f, 0.52f));
                int i3 = AddVertex(basePos - right * 0.65f + Vector3.up * (height * 0.55f) + lean * 0.4f, new Vector2(0.12f, 0.52f));
                int i4 = AddVertex(basePos + right * 1.15f + Vector3.up * height + lean, new Vector2(1f, 1f));
                int i5 = AddVertex(basePos - right * 1.15f + Vector3.up * height + lean, new Vector2(0f, 1f));
                AddTriIndices(sub, i0, i3, i2);
                AddTriIndices(sub, i0, i2, i1);
                AddTriIndices(sub, i3, i5, i4);
                AddTriIndices(sub, i3, i4, i2);
            }
        }

        public void AddFernClump(Vector3 basePos, float radius, float height, float yawDeg, PbrMatId mat)
        {
            int sub = GetSubmesh(mat);
            int fronds = 6;
            for (int f = 0; f < fronds; f++)
            {
                float yaw = yawDeg + f * (360f / fronds) + ((f % 2 == 0) ? 8f : -8f);
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                float frondLen = radius * (0.85f + (f % 2) * 0.25f);
                float frondWidth = radius * 0.58f;
                float frondArch = height * (0.85f + (f % 3) * 0.14f);

                int rows = 3;
                int cols = 2;
                int stride = cols + 1;
                int baseVert = _verts.Count;
                for (int r = 0; r <= rows; r++)
                {
                    float v = (float)r / rows;
                    float z = v * frondLen;
                    float y = Mathf.Sin(v * Mathf.PI * 0.72f) * frondArch - (v * v) * frondArch * 0.28f;
                    for (int c = 0; c <= cols; c++)
                    {
                        float u = (float)c / cols;
                        float x = (u - 0.5f) * frondWidth * (0.7f + 0.5f * Mathf.Sin(v * Mathf.PI));
                        float cup = (1f - Mathf.Abs(u - 0.5f) * 2f) * 0.04f * frondWidth;
                        Vector3 worldP = basePos + rot * new Vector3(x, y + cup, z);
                        AddVertex(worldP, new Vector2(u, v));
                    }
                }
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int i00 = baseVert + r * stride + c;
                        int i10 = baseVert + (r + 1) * stride + c;
                        int i11 = baseVert + (r + 1) * stride + c + 1;
                        int i01 = baseVert + r * stride + c + 1;
                        AddTriIndices(sub, i00, i10, i11);
                        AddTriIndices(sub, i00, i11, i01);
                    }
                }
            }
        }

        public void AddCraggyRock(Vector3 center, Vector3 scale, Quaternion rot, int seed, PbrMatId mat)
        {
            int sub = GetSubmesh(mat);
            int latSteps = 7;
            int lonSteps = 10;
            int stride = lonSteps + 1;
            int baseVert = _verts.Count;

            for (int lat = 0; lat <= latSteps; lat++)
            {
                float v = (float)lat / latSteps;
                float phi = v * Mathf.PI;
                for (int lon = 0; lon <= lonSteps; lon++)
                {
                    float u = (float)lon / lonSteps;
                    float theta = u * Mathf.PI * 2f;

                    Vector3 unit = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta));

                    // Angular ridge + strata terrace displacement for fractured stone look
                    float n1 = Mathf.PerlinNoise(unit.x * 2.4f + seed * 0.37f, unit.z * 2.4f + unit.y * 1.9f);
                    float ridge = 1f - Mathf.Abs(n1 * 2f - 1f);
                    float strata = Mathf.Round(unit.y * 4f) * 0.08f;
                    float disp = 0.72f + ridge * 0.44f + strata;

                    // Flatten underside slightly so boulders seat firmly into terrain
                    if (unit.y < -0.25f) unit.y *= 0.65f;

                    Vector3 local = Vector3.Scale(unit * disp, scale);
                    AddVertex(center + rot * local, new Vector2(u * 2f, v * 1.5f));
                }
            }

            for (int lat = 0; lat < latSteps; lat++)
            {
                for (int lon = 0; lon < lonSteps; lon++)
                {
                    int i00 = baseVert + lat * stride + lon;
                    int i10 = baseVert + (lat + 1) * stride + lon;
                    int i11 = baseVert + (lat + 1) * stride + lon + 1;
                    int i01 = baseVert + lat * stride + lon + 1;
                    AddTriIndices(sub, i00, i01, i11);
                    AddTriIndices(sub, i00, i11, i10);
                }
            }
        }

        public void AddBeveledBox(Vector3 center, Vector3 size, Quaternion rot, PbrMatId mat, float uvScale = 1.0f)
        {
            Vector3 core = new Vector3(size.x * 0.86f, size.y * 0.86f, size.z * 0.86f);
            AddUvBox(center, core, rot, mat, uvScale);
            Vector3 flange = new Vector3(size.x, size.y * 0.68f, size.z * 0.68f);
            AddUvBox(center, flange, rot, mat, uvScale);
            Vector3 spine = new Vector3(size.x * 0.68f, size.y, size.z * 0.68f);
            AddUvBox(center, spine, rot, mat, uvScale);
        }

        public void AddFacetedCrystal(Vector3 center, float radius, float height, Quaternion rot, int sides, PbrMatId mat)
        {
            int sub = GetSubmesh(mat);
            sides = Mathf.Max(5, sides);
            float halfH = height * 0.5f;
            float waistY = halfH * 0.32f;

            Vector3 tipTop = center + rot * new Vector3(0f, halfH, 0f);
            Vector3 tipBot = center + rot * new Vector3(0f, -halfH, 0f);

            var topRing = new int[sides];
            var botRing = new int[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (float)i / sides * Mathf.PI * 2f;
                Vector3 radial = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                topRing[i] = AddVertex(center + rot * (radial + Vector3.up * waistY), new Vector2((float)i / sides, 0.72f));
                botRing[i] = AddVertex(center + rot * (radial * 0.92f - Vector3.up * waistY), new Vector2((float)i / sides, 0.28f));
            }
            int iTopTip = AddVertex(tipTop, new Vector2(0.5f, 1f));
            int iBotTip = AddVertex(tipBot, new Vector2(0.5f, 0f));

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                AddTriIndices(sub, topRing[i], iTopTip, topRing[next]);
                AddTriIndices(sub, botRing[i], topRing[i], topRing[next]);
                AddTriIndices(sub, botRing[i], topRing[next], botRing[next]);
                AddTriIndices(sub, botRing[next], iBotTip, botRing[i]);
            }
        }

        public void AddTaperedRing(Vector3 center, float outerR, float innerR, float height, Quaternion rot, int sides, PbrMatId mat)
        {
            sides = Mathf.Max(8, sides);
            var pts = new Vector3[sides + 1];
            var rads = new float[sides + 1];
            float tubeR = Mathf.Max(0.01f, (outerR - innerR) * 0.5f);
            float midR = (outerR + innerR) * 0.5f;
            for (int i = 0; i <= sides; i++)
            {
                float a = (float)i / sides * Mathf.PI * 2f;
                pts[i] = center + rot * new Vector3(Mathf.Cos(a) * midR, Mathf.Sin(a) * height * 0.04f, Mathf.Sin(a) * midR);
                rads[i] = tubeR;
            }
            AddSmoothTube(pts, rads, 8, mat, capEnds: false);
        }

        public Mesh Build(string meshName, out PbrMatId[] materialSlots)
        {
            var mesh = new Mesh { name = meshName };
            if (_verts.Count > 65000)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.SetVertices(_verts);
            mesh.SetUVs(0, _uvs);
            mesh.subMeshCount = _slotOrder.Count;
            for (int i = 0; i < _slotOrder.Count; i++)
            {
                mesh.SetTriangles(_submeshTris[i], i);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            materialSlots = _slotOrder.ToArray();
            return mesh;
        }
    }
}
