using UnityEngine;

namespace EmberIsle.Editor
{
    public static class ProceduralCharacterMeshBuilder
    {
        // Preset 0: Nam ran roi | 1: Nam vam vo | 2: Nu linh hoat | 3: Nu manh me
        public static Mesh BuildCharacterBodyMesh(int bodyPreset, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            bool isFemale = bodyPreset == 2 || bodyPreset == 3;
            bool isMuscular = bodyPreset == 1 || bodyPreset == 3;

            float shoulderX = isFemale ? (isMuscular ? 0.21f : 0.185f) : (isMuscular ? 0.255f : 0.23f);
            float hipX = isFemale ? 0.118f : 0.105f;
            float waistScale = isFemale ? (isMuscular ? 0.90f : 0.82f) : (isMuscular ? 1.04f : 0.95f);
            float chestScale = isFemale ? (isMuscular ? 0.98f : 0.90f) : (isMuscular ? 1.14f : 1.04f);
            float armThick = isMuscular ? 1.12f : (isFemale ? 0.88f : 1.0f);

            // Crisp Boots w/ thick tread soles & ankle cuff (LeatherFabric)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.10f;
                mb.AddBeveledBox(new Vector3(x, 0.025f, 0.030f), new Vector3(0.118f, 0.048f, 0.225f), Quaternion.identity, PbrMatId.LeatherFabric);
                mb.AddSmoothCylinder(new Vector3(x, 0.04f, 0f), new Vector3(x, 0.25f, 0f), 0.070f, 0.064f, 14, PbrMatId.LeatherFabric);
                mb.AddSmoothCylinder(new Vector3(x, 0.22f, 0f), new Vector3(x, 0.26f, 0f), 0.068f, 0.070f, 14, PbrMatId.LeatherFabric);
            }

            // Sculpted Trousers / Legs w/ knee articulation (ClothTrousers)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * hipX;
                mb.AddSmoothTube(
                    new[] { new Vector3(side * 0.10f, 0.23f, 0f), new Vector3(side * 0.102f, 0.54f, 0.015f), new Vector3(x, 0.90f, 0f) },
                    new[] { 0.065f, 0.078f * armThick, 0.092f * armThick }, 14, PbrMatId.ClothTrousers);
            }
            mb.AddSmoothSphere(new Vector3(0f, 0.91f, 0f), new Vector3(hipX * 1.50f, 0.118f, 0.128f), Quaternion.identity, 8, 16, PbrMatId.ClothTrousers);

            // Tunic / Torso + Shoulder Collar + Survival Belt + Beveled Iron Buckle
            mb.AddSmoothCylinder(new Vector3(0f, 0.90f, 0f), new Vector3(0f, 1.18f, 0f), 0.156f * waistScale, 0.172f * waistScale, 16, PbrMatId.ClothTunic);
            mb.AddSmoothCylinder(new Vector3(0f, 1.16f, 0f), new Vector3(0f, 1.44f, 0f), 0.172f * waistScale, 0.204f * chestScale, 16, PbrMatId.ClothTunic);
            mb.AddSmoothSphere(new Vector3(0f, 1.42f, 0f), new Vector3(shoulderX * 1.06f, 0.088f, 0.138f), Quaternion.identity, 8, 16, PbrMatId.ClothTunic);
            // High collar + chest V-lapel & survival chest strap
            mb.AddSmoothCylinder(new Vector3(0f, 1.42f, -0.005f), new Vector3(0f, 1.485f, -0.005f), 0.092f, 0.084f, 14, PbrMatId.ClothTunic);
            mb.AddBeveledBox(new Vector3(0f, 1.33f, 0.140f * chestScale), new Vector3(0.055f, 0.12f, 0.025f), Quaternion.identity, PbrMatId.LeatherFabric);
            mb.AddSmoothCylinder(new Vector3(0f, 0.94f, 0f), new Vector3(0f, 1.01f, 0f), 0.174f * waistScale, 0.174f * waistScale, 16, PbrMatId.LeatherFabric);
            mb.AddBeveledBox(new Vector3(0f, 0.975f, 0.165f * waistScale), new Vector3(0.068f, 0.058f, 0.028f), Quaternion.identity, PbrMatId.IronForged);

            // Sleeves, Rolled Cuffs, Wrist Wraps & Forearms + Sculpted Hands
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * shoulderX;
                mb.AddSmoothSphere(new Vector3(sx * 0.92f, 1.39f, 0f), new Vector3(0.068f * armThick, 0.068f * armThick, 0.074f), Quaternion.identity, 8, 14, PbrMatId.ClothTunic);
                mb.AddSmoothTube(
                    new[] { new Vector3(sx * 0.88f, 1.39f, 0f), new Vector3(sx + side * 0.04f, 1.24f, 0.01f), new Vector3(sx + side * 0.06f, 1.12f, 0.03f) },
                    new[] { 0.062f * armThick, 0.055f * armThick, 0.050f * armThick }, 14, PbrMatId.ClothTunic);
                // Rolled cuff & forearm
                mb.AddSmoothCylinder(new Vector3(sx + side * 0.058f, 1.14f, 0.028f), new Vector3(sx + side * 0.062f, 1.105f, 0.034f), 0.054f * armThick, 0.052f * armThick, 12, PbrMatId.ClothTunic);
                mb.AddSmoothTube(
                    new[] { new Vector3(sx + side * 0.06f, 1.11f, 0.03f), new Vector3(sx + side * 0.072f, 0.96f, 0.06f), new Vector3(sx + side * 0.078f, 0.85f, 0.07f) },
                    new[] { 0.045f * armThick, 0.038f * armThick, 0.032f * armThick }, 12, PbrMatId.SkinHuman);
                mb.AddSmoothCylinder(new Vector3(sx + side * 0.075f, 0.90f, 0.066f), new Vector3(sx + side * 0.078f, 0.86f, 0.070f), 0.037f * armThick, 0.035f * armThick, 12, PbrMatId.LeatherFabric);
                mb.AddSmoothSphere(new Vector3(sx + side * 0.078f, 0.815f, 0.075f), new Vector3(0.038f, 0.048f, 0.036f), Quaternion.identity, 6, 10, PbrMatId.SkinHuman);
            }

            // Sculpted Neck + Jaw/Cheekbones + Ears + Nose Bridge + Brow + Expressive Eyes (Sclera + Iris)
            mb.AddSmoothCylinder(new Vector3(0f, 1.45f, 0f), new Vector3(0f, 1.56f, 0.004f), 0.062f, 0.055f, 14, PbrMatId.SkinHuman);
            float headW = isFemale ? 0.104f : 0.114f;
            mb.AddSmoothSphere(new Vector3(0f, 1.665f, 0.008f), new Vector3(headW, 0.132f, 0.120f), Quaternion.identity, 10, 18, PbrMatId.SkinHuman);
            // Jawline/Chin & Ears
            mb.AddSmoothSphere(new Vector3(0f, 1.572f, 0.036f), new Vector3(isFemale ? 0.066f : 0.076f, 0.044f, 0.076f), Quaternion.identity, 6, 12, PbrMatId.SkinHuman);
            mb.AddSmoothSphere(new Vector3(-headW * 0.98f, 1.655f, 0.002f), new Vector3(0.016f, 0.030f, 0.022f), Quaternion.Euler(0f, 0f, -8f), 5, 8, PbrMatId.SkinHuman);
            mb.AddSmoothSphere(new Vector3( headW * 0.98f, 1.655f, 0.002f), new Vector3(0.016f, 0.030f, 0.022f), Quaternion.Euler(0f, 0f,  8f), 5, 8, PbrMatId.SkinHuman);
            // Brow ridge & Nose bridge
            mb.AddSmoothCylinder(new Vector3(-0.048f, 1.696f, 0.106f), new Vector3(0.048f, 1.696f, 0.106f), 0.013f, 0.013f, 8, PbrMatId.SkinHuman);
            mb.AddSmoothCylinder(new Vector3(0f, 1.676f, 0.116f), new Vector3(0f, 1.630f, 0.130f), 0.012f, 0.016f, 8, PbrMatId.SkinHuman);
            // Crisp Sclera + Tinted Iris + Dark Pupil per eye
            for (int side = -1; side <= 1; side += 2)
            {
                float ex = side * 0.038f;
                mb.AddSmoothSphere(new Vector3(ex, 1.674f, 0.108f), new Vector3(0.018f, 0.013f, 0.012f), Quaternion.identity, 6, 10, PbrMatId.EyeSclera);
                mb.AddSmoothSphere(new Vector3(ex, 1.674f, 0.115f), new Vector3(0.011f, 0.011f, 0.008f), Quaternion.identity, 6, 10, PbrMatId.EyeIris);
                mb.AddSmoothSphere(new Vector3(ex, 1.674f, 0.120f), new Vector3(0.005f, 0.005f, 0.004f), Quaternion.identity, 4, 8, PbrMatId.MeatBurnt);
            }

            return mb.Build($"Mesh_Character_Body_{bodyPreset}", out mats);
        }

        public static Mesh BuildHairMesh(int styleIndex, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            switch (styleIndex)
            {
                case 1: // Tied Bun
                    mb.AddSmoothSphere(new Vector3(0f, 1.71f, -0.006f), new Vector3(0.118f, 0.104f, 0.126f), Quaternion.identity, 8, 14, PbrMatId.HairMat, 11, 0.06f);
                    mb.AddSmoothSphere(new Vector3(0f, 1.725f, -0.138f), new Vector3(0.064f, 0.062f, 0.062f), Quaternion.identity, 7, 12, PbrMatId.HairMat, 12, 0.08f);
                    mb.AddSmoothCylinder(new Vector3(0f, 1.69f, -0.105f), new Vector3(0f, 1.73f, -0.115f), 0.036f, 0.036f, 10, PbrMatId.LeatherFabric);
                    break;
                case 2: // Wavy Tousled
                    mb.AddSmoothSphere(new Vector3(0f, 1.715f, -0.01f), new Vector3(0.128f, 0.112f, 0.134f), Quaternion.identity, 8, 14, PbrMatId.HairMat, 19, 0.14f);
                    mb.AddSmoothSphere(new Vector3(-0.08f, 1.64f, -0.04f), new Vector3(0.056f, 0.095f, 0.075f), Quaternion.identity, 6, 10, PbrMatId.HairMat, 20, 0.12f);
                    mb.AddSmoothSphere(new Vector3( 0.08f, 1.64f, -0.04f), new Vector3(0.056f, 0.095f, 0.075f), Quaternion.identity, 6, 10, PbrMatId.HairMat, 21, 0.12f);
                    mb.AddSmoothSphere(new Vector3(0f, 1.62f, -0.095f), new Vector3(0.095f, 0.105f, 0.055f), Quaternion.identity, 6, 10, PbrMatId.HairMat, 22, 0.12f);
                    break;
                case 3: // Buzz Cut
                    mb.AddSmoothSphere(new Vector3(0f, 1.706f, -0.002f), new Vector3(0.114f, 0.094f, 0.120f), Quaternion.identity, 8, 14, PbrMatId.HairMat, 31, 0.03f);
                    break;
                case 4: // Long Flowing
                    mb.AddSmoothSphere(new Vector3(0f, 1.715f, -0.008f), new Vector3(0.124f, 0.108f, 0.130f), Quaternion.identity, 8, 14, PbrMatId.HairMat, 41, 0.06f);
                    mb.AddSmoothTube(new[] { new Vector3(0f, 1.70f, -0.08f), new Vector3(0f, 1.56f, -0.115f), new Vector3(0f, 1.42f, -0.110f) }, new[] { 0.102f, 0.096f, 0.084f }, 12, PbrMatId.HairMat);
                    mb.AddSmoothTube(new[] { new Vector3(-0.092f, 1.68f, -0.02f), new Vector3(-0.102f, 1.52f, -0.03f) }, new[] { 0.042f, 0.034f }, 10, PbrMatId.HairMat);
                    mb.AddSmoothTube(new[] { new Vector3( 0.092f, 1.68f, -0.02f), new Vector3( 0.102f, 1.52f, -0.03f) }, new[] { 0.042f, 0.034f }, 10, PbrMatId.HairMat);
                    break;
                case 5: // High Ponytail
                    mb.AddSmoothSphere(new Vector3(0f, 1.715f, -0.005f), new Vector3(0.118f, 0.104f, 0.126f), Quaternion.identity, 8, 14, PbrMatId.HairMat, 51, 0.05f);
                    mb.AddSmoothCylinder(new Vector3(0f, 1.74f, -0.10f), new Vector3(0f, 1.76f, -0.125f), 0.032f, 0.034f, 10, PbrMatId.LeatherFabric);
                    mb.AddSmoothTube(new[] { new Vector3(0f, 1.76f, -0.12f), new Vector3(0f, 1.68f, -0.165f), new Vector3(0f, 1.52f, -0.145f) }, new[] { 0.048f, 0.058f, 0.030f }, 10, PbrMatId.HairMat);
                    break;
                case 6: // Mohawk Ridge
                    mb.AddSmoothSphere(new Vector3(0f, 1.710f, -0.005f), new Vector3(0.113f, 0.094f, 0.119f), Quaternion.identity, 6, 12, PbrMatId.SkinHuman);
                    mb.AddBeveledBox(new Vector3(0f, 1.815f, 0.012f), new Vector3(0.052f, 0.092f, 0.215f), Quaternion.Euler(-8f, 0f, 0f), PbrMatId.HairMat);
                    mb.AddBeveledBox(new Vector3(0f, 1.760f, -0.105f), new Vector3(0.046f, 0.110f, 0.055f), Quaternion.Euler(14f, 0f, 0f), PbrMatId.HairMat);
                    break;
                case 7: // Swept Bob w/ Side Fringe
                    mb.AddSmoothSphere(new Vector3(0f, 1.720f, -0.005f), new Vector3(0.124f, 0.106f, 0.130f), Quaternion.identity, 8, 14, PbrMatId.HairMat, 71, 0.08f);
                    mb.AddSmoothSphere(new Vector3(-0.048f, 1.738f, 0.082f), new Vector3(0.072f, 0.048f, 0.056f), Quaternion.Euler(16f, -24f, 10f), 6, 10, PbrMatId.HairMat, 72, 0.08f);
                    mb.AddSmoothSphere(new Vector3(0f, 1.645f, -0.068f), new Vector3(0.108f, 0.082f, 0.078f), Quaternion.identity, 6, 10, PbrMatId.HairMat);
                    break;
                default: // 0: Short Crop
                    mb.AddSmoothSphere(new Vector3(0f, 1.716f, -0.005f), new Vector3(0.121f, 0.106f, 0.128f), Quaternion.identity, 8, 14, PbrMatId.HairMat, 7, 0.09f);
                    mb.AddSmoothSphere(new Vector3(0f, 1.758f, 0.058f), new Vector3(0.078f, 0.046f, 0.068f), Quaternion.Euler(14f, 0f, 0f), 6, 10, PbrMatId.HairMat, 8, 0.11f);
                    break;
            }
            return mb.Build($"Mesh_Character_Hair_{styleIndex}", out mats);
        }

        public static Mesh BuildFacialHairMesh(int index, out PbrMatId[] mats)
        {
            if (index <= 0)
            {
                mats = System.Array.Empty<PbrMatId>();
                return null;
            }

            var mb = new PbrMeshBuilder();
            switch (index)
            {
                case 1: // Rau lun phun (Trimmed Stubble Beard)
                    mb.AddSmoothSphere(new Vector3(0f, 1.592f, 0.048f), new Vector3(0.078f, 0.052f, 0.068f), Quaternion.identity, 6, 12, PbrMatId.HairMat, 101, 0.04f);
                    mb.AddSmoothCylinder(new Vector3(-0.045f, 1.622f, 0.086f), new Vector3(0.045f, 1.622f, 0.086f), 0.015f, 0.015f, 8, PbrMatId.HairMat);
                    break;
                case 2: // Rau quai non (Full Explorer Beard)
                    mb.AddSmoothSphere(new Vector3(0f, 1.576f, 0.046f), new Vector3(0.088f, 0.082f, 0.078f), Quaternion.identity, 8, 14, PbrMatId.HairMat, 102, 0.10f);
                    mb.AddSmoothTube(new[] { new Vector3(-0.082f, 1.650f, 0.024f), new Vector3(0f, 1.545f, 0.082f), new Vector3(0.082f, 1.650f, 0.024f) }, new[] { 0.024f, 0.042f, 0.024f }, 10, PbrMatId.HairMat);
                    break;
                default: // 3: Rau de (Goatee & Mustache)
                    mb.AddSmoothCylinder(new Vector3(-0.046f, 1.620f, 0.094f), new Vector3(0.046f, 1.620f, 0.094f), 0.014f, 0.014f, 8, PbrMatId.HairMat);
                    mb.AddSmoothCylinder(new Vector3(0f, 1.588f, 0.096f), new Vector3(0f, 1.522f, 0.082f), 0.032f, 0.016f, 10, PbrMatId.HairMat);
                    break;
            }
            return mb.Build($"Mesh_Character_FacialHair_{index}", out mats);
        }

        public static Mesh BuildAccessoryMesh(int index, out PbrMatId[] mats)
        {
            if (index <= 0)
            {
                mats = System.Array.Empty<PbrMatId>();
                return null;
            }

            var mb = new PbrMeshBuilder();
            switch (index)
            {
                case 1: // Khan tran (Survivor Forehead Bandana + Back Tails)
                    mb.AddSmoothCylinder(new Vector3(0f, 1.712f, 0.005f), new Vector3(0f, 1.752f, 0.005f), 0.123f, 0.121f, 16, PbrMatId.ClothTunic);
                    mb.AddBeveledBox(new Vector3(0.022f, 1.696f, -0.132f), new Vector3(0.038f, 0.085f, 0.024f), Quaternion.Euler(22f, 14f, -12f), PbrMatId.ClothTunic);
                    break;
                case 2: // Mu tham hiem (Explorer Wide-Brim Hat)
                    mb.AddSmoothCylinder(new Vector3(0f, 1.735f, 0.004f), new Vector3(0f, 1.752f, 0.004f), 0.215f, 0.205f, 18, PbrMatId.LeatherFabric);
                    mb.AddSmoothCylinder(new Vector3(0f, 1.748f, 0.004f), new Vector3(0f, 1.845f, 0.004f), 0.126f, 0.106f, 16, PbrMatId.LeatherFabric);
                    mb.AddSmoothCylinder(new Vector3(0f, 1.754f, 0.004f), new Vector3(0f, 1.776f, 0.004f), 0.128f, 0.125f, 16, PbrMatId.ClothTunic);
                    break;
                default: // 3: Khan choang (Neck Travel Scarf)
                    mb.AddSmoothCylinder(new Vector3(0f, 1.445f, 0.004f), new Vector3(0f, 1.525f, 0.006f), 0.118f, 0.095f, 16, PbrMatId.ClothTunic);
                    mb.AddBeveledBox(new Vector3(-0.045f, 1.335f, 0.172f), new Vector3(0.078f, 0.220f, 0.028f), Quaternion.Euler(10f, 0f, -6f), PbrMatId.ClothTunic);
                    break;
            }
            return mb.Build($"Mesh_Character_Accessory_{index}", out mats);
        }
    }
}
