using UnityEngine;

namespace EmberIsle.Editor
{
    public static class ProceduralCharacterMeshBuilder
    {
        public static Mesh BuildCharacterBodyMesh(bool isFemale, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            float shoulderX = isFemale ? 0.19f : 0.23f;
            float hipX = isFemale ? 0.115f : 0.105f;
            float waistScale = isFemale ? 0.84f : 0.96f;
            float chestScale = isFemale ? 0.90f : 1.04f;

            // Boots (LeatherFabric)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.10f;
                mb.AddSmoothCylinder(new Vector3(x, 0.0f, 0f), new Vector3(x, 0.24f, 0f), 0.072f, 0.062f, 10, PbrMatId.LeatherFabric);
                mb.AddSmoothSphere(new Vector3(x, 0.045f, 0.055f), new Vector3(0.068f, 0.045f, 0.115f), Quaternion.identity, 5, 8, PbrMatId.LeatherFabric);
            }

            // Trousers / Legs (ClothTrousers)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * hipX;
                mb.AddSmoothTube(
                    new[] { new Vector3(side * 0.10f, 0.22f, 0f), new Vector3(side * 0.102f, 0.52f, 0.01f), new Vector3(x, 0.90f, 0f) },
                    new[] { 0.064f, 0.074f, 0.088f }, 10, PbrMatId.ClothTrousers);
            }
            mb.AddSmoothSphere(new Vector3(0f, 0.91f, 0f), new Vector3(hipX * 1.48f, 0.115f, 0.125f), Quaternion.identity, 6, 12, PbrMatId.ClothTrousers);

            // Tunic / Torso (ClothTunic) + Belt (LeatherFabric)
            mb.AddSmoothCylinder(new Vector3(0f, 0.90f, 0f), new Vector3(0f, 1.18f, 0f), 0.155f * waistScale, 0.168f * waistScale, 12, PbrMatId.ClothTunic);
            mb.AddSmoothCylinder(new Vector3(0f, 1.16f, 0f), new Vector3(0f, 1.44f, 0f), 0.168f * waistScale, 0.198f * chestScale, 12, PbrMatId.ClothTunic);
            mb.AddSmoothSphere(new Vector3(0f, 1.42f, 0f), new Vector3(shoulderX * 1.05f, 0.085f, 0.135f), Quaternion.identity, 6, 12, PbrMatId.ClothTunic);
            mb.AddSmoothCylinder(new Vector3(0f, 0.94f, 0f), new Vector3(0f, 1.01f, 0f), 0.172f * waistScale, 0.172f * waistScale, 12, PbrMatId.LeatherFabric);
            mb.AddUvBox(new Vector3(0f, 0.975f, 0.160f * waistScale), new Vector3(0.06f, 0.055f, 0.024f), Quaternion.identity, PbrMatId.IronForged);

            // Smooth Shoulder Caps + Sleeves + Forearms + Hands (ClothTunic -> SkinHuman)
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * shoulderX;
                mb.AddSmoothSphere(new Vector3(sx * 0.92f, 1.39f, 0f), new Vector3(0.066f, 0.066f, 0.072f), Quaternion.identity, 6, 10, PbrMatId.ClothTunic);
                mb.AddSmoothTube(
                    new[] { new Vector3(sx * 0.88f, 1.39f, 0f), new Vector3(sx + side * 0.04f, 1.24f, 0.01f), new Vector3(sx + side * 0.06f, 1.12f, 0.03f) },
                    new[] { 0.060f, 0.054f, 0.048f }, 10, PbrMatId.ClothTunic);
                mb.AddSmoothTube(
                    new[] { new Vector3(sx + side * 0.06f, 1.12f, 0.03f), new Vector3(sx + side * 0.072f, 0.96f, 0.06f), new Vector3(sx + side * 0.078f, 0.85f, 0.07f) },
                    new[] { 0.044f, 0.037f, 0.031f }, 10, PbrMatId.SkinHuman);
                mb.AddSmoothSphere(new Vector3(sx + side * 0.078f, 0.82f, 0.075f), new Vector3(0.036f, 0.046f, 0.034f), Quaternion.identity, 5, 8, PbrMatId.SkinHuman);
            }

            // Neck, Head, Nose, Brows & Eyes (SkinHuman + MeatBurnt eyes)
            mb.AddSmoothCylinder(new Vector3(0f, 1.45f, 0f), new Vector3(0f, 1.56f, 0f), 0.062f, 0.054f, 10, PbrMatId.SkinHuman);
            float headW = isFemale ? 0.104f : 0.112f;
            mb.AddSmoothSphere(new Vector3(0f, 1.66f, 0.01f), new Vector3(headW, 0.132f, 0.120f), Quaternion.identity, 8, 14, PbrMatId.SkinHuman);
            mb.AddSmoothSphere(new Vector3(0f, 1.64f, 0.125f), new Vector3(0.018f, 0.025f, 0.022f), Quaternion.identity, 4, 8, PbrMatId.SkinHuman);
            mb.AddSmoothSphere(new Vector3(-0.040f, 1.675f, 0.108f), new Vector3(0.016f, 0.013f, 0.012f), Quaternion.identity, 4, 8, PbrMatId.MeatBurnt);
            mb.AddSmoothSphere(new Vector3( 0.040f, 1.675f, 0.108f), new Vector3(0.016f, 0.013f, 0.012f), Quaternion.identity, 4, 8, PbrMatId.MeatBurnt);

            return mb.Build(isFemale ? "Mesh_Character_Female" : "Mesh_Character_Male", out mats);
        }

        public static Mesh BuildHairMesh(int styleIndex, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            switch (styleIndex)
            {
                case 1: // Tied Bun
                    mb.AddSmoothSphere(new Vector3(0f, 1.71f, -0.005f), new Vector3(0.118f, 0.104f, 0.126f), Quaternion.identity, 7, 12, PbrMatId.HairMat, 11, 0.06f);
                    mb.AddSmoothSphere(new Vector3(0f, 1.72f, -0.135f), new Vector3(0.064f, 0.062f, 0.062f), Quaternion.identity, 6, 10, PbrMatId.HairMat, 12, 0.08f);
                    mb.AddSmoothCylinder(new Vector3(0f, 1.68f, -0.105f), new Vector3(0f, 1.73f, -0.115f), 0.036f, 0.036f, 8, PbrMatId.LeatherFabric);
                    break;
                case 2: // Wavy Tousled
                    mb.AddSmoothSphere(new Vector3(0f, 1.71f, -0.01f), new Vector3(0.128f, 0.112f, 0.134f), Quaternion.identity, 7, 12, PbrMatId.HairMat, 19, 0.14f);
                    mb.AddSmoothSphere(new Vector3(-0.08f, 1.64f, -0.04f), new Vector3(0.056f, 0.095f, 0.075f), Quaternion.identity, 5, 8, PbrMatId.HairMat, 20, 0.12f);
                    mb.AddSmoothSphere(new Vector3( 0.08f, 1.64f, -0.04f), new Vector3(0.056f, 0.095f, 0.075f), Quaternion.identity, 5, 8, PbrMatId.HairMat, 21, 0.12f);
                    mb.AddSmoothSphere(new Vector3(0f, 1.62f, -0.095f), new Vector3(0.095f, 0.105f, 0.055f), Quaternion.identity, 5, 8, PbrMatId.HairMat, 22, 0.12f);
                    break;
                case 3: // Buzz Cut
                    mb.AddSmoothSphere(new Vector3(0f, 1.705f, -0.002f), new Vector3(0.113f, 0.095f, 0.120f), Quaternion.identity, 6, 12, PbrMatId.HairMat, 31, 0.03f);
                    break;
                default: // 0: Short Crop
                    mb.AddSmoothSphere(new Vector3(0f, 1.715f, -0.005f), new Vector3(0.121f, 0.106f, 0.128f), Quaternion.identity, 7, 12, PbrMatId.HairMat, 7, 0.10f);
                    mb.AddSmoothSphere(new Vector3(0f, 1.755f, 0.055f), new Vector3(0.075f, 0.045f, 0.068f), Quaternion.Euler(14f, 0f, 0f), 5, 8, PbrMatId.HairMat, 8, 0.12f);
                    break;
            }
            return mb.Build($"Mesh_Character_Hair_{styleIndex}", out mats);
        }
    }
}
