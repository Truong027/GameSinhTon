using UnityEngine;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.Editor
{
    public static class ProceduralItemMeshGenerator
    {
        public static Mesh BuildItemMesh(ItemMeshShape shape, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();

            switch (shape)
            {
                case ItemMeshShape.WoodLog:
                    mb.AddSmoothTube(
                        new[] { new Vector3(0, 0, -0.28f), new Vector3(0.01f, 0.005f, 0f), new Vector3(0, 0, 0.28f) },
                        new[] { 0.115f, 0.11f, 0.105f }, 14, PbrMatId.BarkPine, false, 1.4f);
                    mb.AddSmoothCylinder(new Vector3(0, 0, -0.282f), new Vector3(0, 0, -0.265f), 0.11f, 0.11f, 14, PbrMatId.WoodTimber, true, 1f);
                    mb.AddSmoothCylinder(new Vector3(0, 0, 0.265f), new Vector3(0, 0, 0.282f), 0.102f, 0.102f, 14, PbrMatId.WoodTimber, true, 1f);
                    break;

                case ItemMeshShape.StickBundle:
                    mb.AddSmoothTube(new[] { new Vector3(-0.04f, -0.02f, -0.26f), new Vector3(-0.02f, 0.01f, 0f), new Vector3(-0.03f, 0.02f, 0.26f) }, new[] { 0.028f, 0.025f, 0.020f }, 10, PbrMatId.BarkPine);
                    mb.AddSmoothTube(new[] { new Vector3(0.04f, -0.01f, -0.25f), new Vector3(0.03f, -0.02f, 0f), new Vector3(0.02f, -0.01f, 0.25f) }, new[] { 0.026f, 0.024f, 0.019f }, 10, PbrMatId.BarkPine);
                    mb.AddSmoothTube(new[] { new Vector3(0f, 0.035f, -0.22f), new Vector3(0.01f, 0.045f, 0.02f), new Vector3(0.015f, 0.055f, 0.24f) }, new[] { 0.024f, 0.022f, 0.017f }, 10, PbrMatId.WoodTimber);
                    mb.AddSmoothCylinder(new Vector3(0f, 0.005f, -0.035f), new Vector3(0f, 0.005f, 0.035f), 0.068f, 0.068f, 12, PbrMatId.LeatherFabric);
                    break;

                case ItemMeshShape.FlintStone:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.16f, 0.10f, 0.21f), Quaternion.Euler(8, 15, 0), 7, 12, PbrMatId.StoneFlint, 17, 0.26f);
                    break;

                case ItemMeshShape.IronOre:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.19f, 0.15f, 0.18f), Quaternion.identity, 7, 12, PbrMatId.IronOre, 29, 0.28f);
                    break;

                case ItemMeshShape.IronIngot:
                    mb.AddBeveledBlade(Vector3.zero, Quaternion.identity, 0.28f, 0.075f, 0.075f, 0.13f, 0.09f, PbrMatId.IronForged);
                    break;

                case ItemMeshShape.PlantFiber:
                    for (int i = -2; i <= 2; i++)
                    {
                        float x = i * 0.026f;
                        mb.AddSmoothTube(
                            new[] { new Vector3(x, -0.15f, 0f), new Vector3(x * 1.15f, 0.02f, (i % 2) * 0.02f), new Vector3(x * 1.5f, 0.19f, (i % 2) * 0.05f) },
                            new[] { 0.024f, 0.020f, 0.004f }, 8, PbrMatId.FoliagePine);
                    }
                    mb.AddSmoothCylinder(new Vector3(0f, -0.04f, 0f), new Vector3(0f, 0.02f, 0f), 0.075f, 0.075f, 12, PbrMatId.LeatherFabric);
                    break;

                case ItemMeshShape.StoneAxe:
                    // Curved ergonomic timber haft
                    mb.AddSmoothTube(
                        new[] { new Vector3(0f, -0.32f, -0.03f), new Vector3(0f, -0.10f, 0.01f), new Vector3(0f, 0.12f, 0.02f), new Vector3(0f, 0.30f, 0f) },
                        new[] { 0.027f, 0.022f, 0.024f, 0.028f }, 12, PbrMatId.WoodTimber, true, 1.5f);
                    // Leather grip + head binding
                    mb.AddSmoothCylinder(new Vector3(0f, -0.26f, -0.02f), new Vector3(0f, -0.14f, 0.0f), 0.030f, 0.028f, 12, PbrMatId.LeatherFabric);
                    mb.AddSmoothCylinder(new Vector3(0f, 0.18f, 0.01f), new Vector3(0f, 0.27f, 0.01f), 0.042f, 0.042f, 12, PbrMatId.LeatherFabric);
                    // Chipped flint bevel axe head
                    mb.AddBeveledBlade(new Vector3(0f, 0.225f, 0.10f), Quaternion.Euler(6f, 0f, 0f), 0.19f, 0.075f, 0.135f, 0.042f, 0.008f, PbrMatId.StoneFlint);
                    break;

                case ItemMeshShape.StonePickaxe:
                    mb.AddSmoothTube(
                        new[] { new Vector3(0f, -0.32f, 0f), new Vector3(0f, 0f, 0.015f), new Vector3(0f, 0.29f, 0f) },
                        new[] { 0.026f, 0.023f, 0.029f }, 12, PbrMatId.WoodTimber);
                    mb.AddSmoothCylinder(new Vector3(0f, 0.19f, 0f), new Vector3(0f, 0.27f, 0f), 0.044f, 0.044f, 12, PbrMatId.LeatherFabric);
                    mb.AddSmoothTube(
                        new[] { new Vector3(0f, 0.19f, -0.21f), new Vector3(0f, 0.235f, 0f), new Vector3(0f, 0.18f, 0.24f) },
                        new[] { 0.008f, 0.038f, 0.006f }, 10, PbrMatId.IronForged);
                    break;

                case ItemMeshShape.Torch:
                    mb.AddSmoothTube(
                        new[] { new Vector3(0f, -0.28f, 0f), new Vector3(0f, 0.0f, 0f), new Vector3(0f, 0.20f, 0f) },
                        new[] { 0.024f, 0.028f, 0.035f }, 12, PbrMatId.BarkPine);
                    mb.AddSmoothCylinder(new Vector3(0f, 0.14f, 0f), new Vector3(0f, 0.25f, 0f), 0.046f, 0.054f, 14, PbrMatId.LeatherFabric);
                    mb.AddSmoothSphere(new Vector3(0f, 0.28f, 0f), new Vector3(0.052f, 0.075f, 0.052f), Quaternion.identity, 6, 10, PbrMatId.EmberGlow, 5, 0.22f);
                    break;

                case ItemMeshShape.HuntingBow:
                    mb.AddSmoothTube(
                        new[]
                        {
                            new Vector3(0f, -0.38f, -0.14f),
                            new Vector3(0f, -0.20f, -0.02f),
                            new Vector3(0f,  0.00f,  0.02f),
                            new Vector3(0f,  0.20f, -0.02f),
                            new Vector3(0f,  0.38f, -0.14f)
                        },
                        new[] { 0.012f, 0.020f, 0.024f, 0.020f, 0.012f }, 12, PbrMatId.WoodTimber);
                    mb.AddSmoothCylinder(new Vector3(0f, -0.06f, 0.015f), new Vector3(0f, 0.06f, 0.015f), 0.028f, 0.028f, 12, PbrMatId.LeatherFabric);
                    mb.AddSmoothCylinder(new Vector3(0f, -0.37f, -0.14f), new Vector3(0f, 0.37f, -0.14f), 0.004f, 0.004f, 6, PbrMatId.PaperParchment);
                    break;

                case ItemMeshShape.WoodArrow:
                    mb.AddSmoothCylinder(new Vector3(0f, 0f, -0.30f), new Vector3(0f, 0f, 0.22f), 0.010f, 0.010f, 10, PbrMatId.WoodTimber);
                    mb.AddBeveledBlade(new Vector3(0f, 0f, 0.26f), Quaternion.Euler(0, 0, 90), 0.10f, 0.042f, 0.006f, 0.016f, 0.004f, PbrMatId.IronForged);
                    mb.AddUvBox(new Vector3(0f, 0f, -0.25f), new Vector3(0.05f, 0.004f, 0.08f), Quaternion.identity, PbrMatId.BerryOrganic);
                    mb.AddUvBox(new Vector3(0f, 0f, -0.25f), new Vector3(0.004f, 0.05f, 0.08f), Quaternion.identity, PbrMatId.BerryOrganic);
                    break;

                case ItemMeshShape.CampfireKit:
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * Mathf.PI * 2f / 7f;
                        mb.AddSmoothSphere(new Vector3(Mathf.Cos(a) * 0.15f, -0.04f, Mathf.Sin(a) * 0.15f), new Vector3(0.055f, 0.042f, 0.055f), Quaternion.identity, 5, 8, PbrMatId.StoneFlint, i + 7, 0.24f);
                    }
                    mb.AddSmoothCylinder(new Vector3(-0.11f, -0.02f, -0.11f), new Vector3(0.11f, 0.08f, 0.11f), 0.026f, 0.022f, 8, PbrMatId.BarkPine);
                    mb.AddSmoothCylinder(new Vector3(0.11f, -0.02f, -0.11f), new Vector3(-0.11f, 0.08f, 0.11f), 0.026f, 0.022f, 8, PbrMatId.BarkPine);
                    break;

                case ItemMeshShape.RawMeat:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.13f, 0.042f, 0.095f), Quaternion.Euler(0, 15, 0), 7, 12, PbrMatId.MeatRaw, 31, 0.18f);
                    mb.AddSmoothCylinder(new Vector3(0.07f, 0f, 0f), new Vector3(0.16f, 0.01f, 0.02f), 0.020f, 0.026f, 8, PbrMatId.PaperParchment);
                    break;

                case ItemMeshShape.CookedMeat:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.13f, 0.044f, 0.095f), Quaternion.Euler(0, 15, 0), 7, 12, PbrMatId.MeatCooked, 33, 0.16f);
                    mb.AddSmoothCylinder(new Vector3(0.07f, 0f, 0f), new Vector3(0.16f, 0.01f, 0.02f), 0.020f, 0.026f, 8, PbrMatId.PaperParchment);
                    break;

                case ItemMeshShape.BurntMeat:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.11f, 0.036f, 0.08f), Quaternion.Euler(0, 15, 0), 6, 10, PbrMatId.MeatBurnt, 35, 0.25f);
                    break;

                case ItemMeshShape.WildBerry:
                    mb.AddSmoothSphere(new Vector3(-0.045f, 0f, 0.01f), Vector3.one * 0.052f, Quaternion.identity, 6, 10, PbrMatId.BerryOrganic);
                    mb.AddSmoothSphere(new Vector3(0.045f, 0.01f, 0.03f), Vector3.one * 0.048f, Quaternion.identity, 6, 10, PbrMatId.BerryOrganic);
                    mb.AddSmoothSphere(new Vector3(0f, 0.03f, -0.045f), Vector3.one * 0.046f, Quaternion.identity, 6, 10, PbrMatId.BerryOrganic);
                    mb.AddUvBox(new Vector3(0f, 0.078f, 0f), new Vector3(0.11f, 0.010f, 0.055f), Quaternion.Euler(12, 22, 0), PbrMatId.FoliagePine);
                    break;

                case ItemMeshShape.GlowMushroom:
                    mb.AddSmoothTube(new[] { new Vector3(0f, -0.14f, 0f), new Vector3(0.01f, -0.04f, 0f), new Vector3(0f, 0.05f, 0f) }, new[] { 0.038f, 0.028f, 0.026f }, 12, PbrMatId.PaperParchment);
                    mb.AddSmoothSphere(new Vector3(0f, 0.06f, 0f), new Vector3(0.13f, 0.065f, 0.13f), Quaternion.identity, 7, 14, PbrMatId.CrystalConduit, 12, 0.10f);
                    break;

                case ItemMeshShape.MushroomSoup:
                    mb.AddSmoothCylinder(new Vector3(0f, -0.08f, 0f), new Vector3(0f, 0.045f, 0f), 0.085f, 0.145f, 16, PbrMatId.WoodTimber);
                    mb.AddSmoothCylinder(new Vector3(0f, 0.025f, 0f), new Vector3(0f, 0.038f, 0f), 0.13f, 0.13f, 16, PbrMatId.CrystalConduit);
                    mb.AddSmoothCylinder(new Vector3(0.04f, 0.03f, 0f), new Vector3(0.14f, 0.15f, 0f), 0.012f, 0.012f, 8, PbrMatId.WoodTimber);
                    break;

                case ItemMeshShape.WaterFlask:
                    mb.AddSmoothSphere(new Vector3(0f, -0.02f, 0f), new Vector3(0.105f, 0.125f, 0.075f), Quaternion.identity, 8, 14, PbrMatId.LeatherFabric);
                    mb.AddSmoothCylinder(new Vector3(0f, 0.09f, 0f), new Vector3(0f, 0.15f, 0f), 0.035f, 0.032f, 12, PbrMatId.IronForged);
                    mb.AddSmoothCylinder(new Vector3(0f, 0.15f, 0f), new Vector3(0f, 0.185f, 0f), 0.026f, 0.029f, 10, PbrMatId.WoodTimber);
                    break;

                case ItemMeshShape.HerbBandage:
                    mb.AddSmoothCylinder(new Vector3(0f, -0.07f, 0f), new Vector3(0f, 0.07f, 0f), 0.085f, 0.085f, 16, PbrMatId.PaperParchment);
                    mb.AddUvBox(new Vector3(0f, 0.01f, 0.082f), new Vector3(0.075f, 0.085f, 0.012f), Quaternion.Euler(0, 0, 12), PbrMatId.FoliagePine);
                    break;

                case ItemMeshShape.BerrySeed:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.045f, 0.075f, 0.045f), Quaternion.identity, 6, 10, PbrMatId.WoodTimber);
                    mb.AddUvBox(new Vector3(0.045f, 0.055f, 0f), new Vector3(0.075f, 0.010f, 0.036f), Quaternion.Euler(0, 0, 26), PbrMatId.FoliagePine);
                    break;

                case ItemMeshShape.AncientShard:
                    mb.AddBeveledBlade(Vector3.zero, Quaternion.Euler(8, 22, 0), 0.34f, 0.09f, 0.015f, 0.09f, 0.015f, PbrMatId.CrystalConduit);
                    mb.AddSmoothCylinder(new Vector3(0f, -0.14f, 0f), new Vector3(0f, -0.05f, 0f), 0.065f, 0.055f, 8, PbrMatId.IronForged);
                    break;

                case ItemMeshShape.RadioBattery:
                    mb.AddUvBox(Vector3.zero, new Vector3(0.18f, 0.20f, 0.13f), Quaternion.identity, PbrMatId.IronForged);
                    mb.AddUvBox(new Vector3(0f, 0.02f, 0f), new Vector3(0.184f, 0.09f, 0.134f), Quaternion.identity, PbrMatId.EmberGlow);
                    mb.AddSmoothCylinder(new Vector3(-0.048f, 0.10f, 0f), new Vector3(-0.048f, 0.145f, 0f), 0.018f, 0.018f, 10, PbrMatId.IronForged);
                    mb.AddSmoothCylinder(new Vector3(0.048f, 0.10f, 0f), new Vector3(0.048f, 0.145f, 0f), 0.018f, 0.018f, 10, PbrMatId.BerryOrganic);
                    break;

                case ItemMeshShape.CastawayJournal:
                    mb.AddUvBox(Vector3.zero, new Vector3(0.22f, 0.045f, 0.28f), Quaternion.identity, PbrMatId.LeatherFabric);
                    mb.AddUvBox(new Vector3(0.012f, 0f, 0f), new Vector3(0.195f, 0.032f, 0.255f), Quaternion.identity, PbrMatId.PaperParchment);
                    mb.AddUvBox(new Vector3(0.095f, 0f, 0f), new Vector3(0.03f, 0.048f, 0.05f), Quaternion.identity, PbrMatId.IronForged);
                    break;
            }

            return mb.Build($"Mesh_Item_{shape}", out mats);
        }

        public static Mesh BuildBuildPieceMesh(BuildPieceType type, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            switch (type)
            {
                case BuildPieceType.Floor:
                    mb.AddUvBox(new Vector3(0f, 0.08f, 0f), new Vector3(3.0f, 0.16f, 3.0f), Quaternion.identity, PbrMatId.WoodTimber, 0.8f);
                    mb.AddUvBox(new Vector3(0f, 0.08f, -1.36f), new Vector3(3.0f, 0.19f, 0.18f), Quaternion.identity, PbrMatId.BarkPine, 0.8f);
                    mb.AddUvBox(new Vector3(0f, 0.08f, 1.36f), new Vector3(3.0f, 0.19f, 0.18f), Quaternion.identity, PbrMatId.BarkPine, 0.8f);
                    break;

                case BuildPieceType.Wall:
                    mb.AddUvBox(new Vector3(0f, 1.25f, 0f), new Vector3(3.0f, 2.5f, 0.22f), Quaternion.identity, PbrMatId.WoodTimber, 0.7f);
                    mb.AddUvBox(new Vector3(-1.38f, 1.25f, 0f), new Vector3(0.24f, 2.55f, 0.28f), Quaternion.identity, PbrMatId.BarkPine, 0.8f);
                    mb.AddUvBox(new Vector3(1.38f, 1.25f, 0f), new Vector3(0.24f, 2.55f, 0.28f), Quaternion.identity, PbrMatId.BarkPine, 0.8f);
                    break;

                case BuildPieceType.Doorway:
                    mb.AddUvBox(new Vector3(-1.02f, 1.25f, 0f), new Vector3(0.96f, 2.5f, 0.22f), Quaternion.identity, PbrMatId.WoodTimber, 0.7f);
                    mb.AddUvBox(new Vector3(1.02f, 1.25f, 0f), new Vector3(0.96f, 2.5f, 0.22f), Quaternion.identity, PbrMatId.WoodTimber, 0.7f);
                    mb.AddUvBox(new Vector3(0f, 2.25f, 0f), new Vector3(1.10f, 0.50f, 0.24f), Quaternion.identity, PbrMatId.BarkPine, 0.7f);
                    break;

                case BuildPieceType.Roof:
                    mb.AddUvBox(new Vector3(0f, 0.12f, 0f), new Vector3(3.15f, 0.20f, 3.15f), Quaternion.identity, PbrMatId.BarkPine, 0.75f);
                    break;

                case BuildPieceType.Campfire:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI * 2f / 8f;
                        mb.AddSmoothSphere(new Vector3(Mathf.Cos(a) * 0.54f, 0.12f, Mathf.Sin(a) * 0.54f), new Vector3(0.18f, 0.13f, 0.18f), Quaternion.identity, 5, 8, PbrMatId.StoneFlint, i + 9, 0.22f);
                    }
                    mb.AddSmoothCylinder(new Vector3(-0.35f, 0.12f, -0.35f), new Vector3(0.35f, 0.24f, 0.35f), 0.075f, 0.068f, 10, PbrMatId.BarkPine);
                    mb.AddSmoothCylinder(new Vector3(0.35f, 0.12f, -0.35f), new Vector3(-0.35f, 0.24f, 0.35f), 0.075f, 0.068f, 10, PbrMatId.BarkPine);
                    mb.AddUvBox(new Vector3(0f, 0.50f, 0f), new Vector3(0.92f, 0.035f, 0.55f), Quaternion.identity, PbrMatId.IronForged);
                    mb.AddSmoothCylinder(new Vector3(-0.44f, 0f, 0f), new Vector3(-0.44f, 0.52f, 0f), 0.025f, 0.022f, 8, PbrMatId.IronForged);
                    mb.AddSmoothCylinder(new Vector3(0.44f, 0f, 0f), new Vector3(0.44f, 0.52f, 0f), 0.025f, 0.022f, 8, PbrMatId.IronForged);
                    break;

                case BuildPieceType.Workbench:
                    mb.AddUvBox(new Vector3(0f, 0.85f, 0f), new Vector3(1.8f, 0.14f, 0.9f), Quaternion.identity, PbrMatId.WoodTimber);
                    mb.AddUvBox(new Vector3(-0.75f, 0.42f, -0.35f), new Vector3(0.14f, 0.84f, 0.14f), Quaternion.identity, PbrMatId.BarkPine);
                    mb.AddUvBox(new Vector3( 0.75f, 0.42f, -0.35f), new Vector3(0.14f, 0.84f, 0.14f), Quaternion.identity, PbrMatId.BarkPine);
                    mb.AddUvBox(new Vector3(-0.75f, 0.42f,  0.35f), new Vector3(0.14f, 0.84f, 0.14f), Quaternion.identity, PbrMatId.BarkPine);
                    mb.AddUvBox(new Vector3( 0.75f, 0.42f,  0.35f), new Vector3(0.14f, 0.84f, 0.14f), Quaternion.identity, PbrMatId.BarkPine);
                    mb.AddUvBox(new Vector3(0.35f, 0.98f, 0f), new Vector3(0.42f, 0.14f, 0.26f), Quaternion.identity, PbrMatId.IronForged);
                    break;

                case BuildPieceType.RespawnBed:
                    mb.AddUvBox(new Vector3(0f, 0.22f, 0f), new Vector3(1.1f, 0.22f, 2.0f), Quaternion.identity, PbrMatId.BarkPine);
                    mb.AddUvBox(new Vector3(0f, 0.40f, 0.1f), new Vector3(0.96f, 0.16f, 1.82f), Quaternion.identity, PbrMatId.LeatherFabric);
                    mb.AddUvBox(new Vector3(0f, 0.52f, -0.68f), new Vector3(0.74f, 0.14f, 0.34f), Quaternion.identity, PbrMatId.PaperParchment);
                    break;

                case BuildPieceType.StorageChest:
                    mb.AddUvBox(new Vector3(0f, 0.35f, 0f), new Vector3(1.05f, 0.65f, 0.65f), Quaternion.identity, PbrMatId.WoodTimber);
                    mb.AddUvBox(new Vector3(0f, 0.68f, 0f), new Vector3(1.08f, 0.12f, 0.68f), Quaternion.identity, PbrMatId.BarkPine);
                    mb.AddUvBox(new Vector3(0f, 0.45f, 0.34f), new Vector3(0.18f, 0.18f, 0.05f), Quaternion.identity, PbrMatId.IronForged);
                    break;

                case BuildPieceType.SpikeTrap:
                    mb.AddUvBox(new Vector3(0f, 0.06f, 0f), new Vector3(1.6f, 0.12f, 1.6f), Quaternion.identity, PbrMatId.BarkPine);
                    for (int x = -1; x <= 1; x++)
                    {
                        for (int z = -1; z <= 1; z++)
                        {
                            mb.AddSmoothCylinder(new Vector3(x * 0.45f, 0.10f, z * 0.45f), new Vector3(x * 0.45f, 0.85f, z * 0.45f), 0.08f, 0.01f, 8, PbrMatId.WoodTimber);
                            mb.AddSmoothCylinder(new Vector3(x * 0.45f, 0.72f, z * 0.45f), new Vector3(x * 0.45f, 0.92f, z * 0.45f), 0.03f, 0.002f, 8, PbrMatId.IronForged);
                        }
                    }
                    break;

                case BuildPieceType.CropPlot:
                    mb.AddUvBox(new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.30f, 1.6f), Quaternion.identity, PbrMatId.WoodTimber);
                    mb.AddUvBox(new Vector3(0f, 0.24f, 0f), new Vector3(1.38f, 0.18f, 1.38f), Quaternion.identity, PbrMatId.TerrainGrass);
                    break;

                case BuildPieceType.StoneSmelter:
                    mb.AddSmoothCylinder(Vector3.zero, new Vector3(0f, 1.3f, 0f), 0.66f, 0.46f, 14, PbrMatId.StoneFlint);
                    mb.AddSmoothCylinder(new Vector3(0f, 1.3f, 0f), new Vector3(0f, 1.95f, 0f), 0.29f, 0.25f, 12, PbrMatId.StoneFlint);
                    mb.AddUvBox(new Vector3(0f, 0.32f, 0.48f), new Vector3(0.38f, 0.42f, 0.25f), Quaternion.identity, PbrMatId.EmberGlow);
                    break;
            }
            return mb.Build($"Mesh_Build_{type}", out mats);
        }

        public static Mesh BuildResourceNodeMesh(ResourceNodeKind kind, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            switch (kind)
            {
                case ResourceNodeKind.PineTree:
                    // Flared root buttresses + curved realistic pine trunk
                    for (int r = 0; r < 4; r++)
                    {
                        float ang = r * Mathf.PI * 0.5f + 0.4f;
                        Vector3 rd = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                        mb.AddSmoothTube(
                            new[] { rd * 0.65f + Vector3.down * 0.12f, rd * 0.25f + Vector3.up * 0.35f, Vector3.up * 0.9f },
                            new[] { 0.14f, 0.20f, 0.26f }, 8, PbrMatId.BarkPine);
                    }
                    mb.AddSmoothTube(
                        new[] { Vector3.down * 0.1f, new Vector3(0.06f, 1.8f, 0.03f), new Vector3(0.02f, 3.8f, -0.03f), new Vector3(0f, 6.2f, 0f) },
                        new[] { 0.36f, 0.25f, 0.16f, 0.05f }, 12, PbrMatId.BarkPine, true, 1.8f);

                    // 14 real branching limbs + layered alpha-clipped needle cards
                    int[] tierCounts = { 8, 7, 6, 5, 4 };
                    float[] tierHeights = { 2.15f, 3.05f, 3.95f, 4.85f, 5.55f };
                    float[] tierRadii = { 2.15f, 1.80f, 1.45f, 1.05f, 0.65f };
                    for (int t = 0; t < tierHeights.Length; t++)
                    {
                        int branches = tierCounts[t];
                        float ty = tierHeights[t];
                        float tr = tierRadii[t];
                        for (int b = 0; b < branches; b++)
                        {
                            float yaw = (b / (float)branches) * 360f + t * 27f;
                            Quaternion qYaw = Quaternion.Euler(0f, yaw, 0f);
                            Vector3 dir = qYaw * Vector3.forward;
                            Vector3 bStart = new Vector3(0f, ty, 0f);
                            Vector3 bMid = bStart + dir * (tr * 0.52f) + Vector3.down * 0.08f;
                            Vector3 bEnd = bStart + dir * (tr * 0.92f) + Vector3.down * 0.28f;
                            if (t < 3)
                            {
                                mb.AddSmoothTube(new[] { bStart, bMid, bEnd }, new[] { 0.075f, 0.045f, 0.018f }, 6, PbrMatId.BarkPine);
                            }

                            // Two intersecting/tilted pine needle cards per branch for volumetric depth
                            mb.AddFoliageCard(bStart + dir * 0.22f, Quaternion.Euler(18f, yaw, 8f), tr * 0.95f, tr * 1.05f, tr * 0.22f, PbrMatId.FoliageCard);
                            mb.AddFoliageCard(bMid, Quaternion.Euler(24f, yaw + 14f, -14f), tr * 0.85f, tr * 0.85f, tr * 0.18f, PbrMatId.FoliageCard);
                        }
                    }
                    // Crown tip needle cards
                    for (int c = 0; c < 4; c++)
                    {
                        mb.AddFoliageCard(new Vector3(0f, 5.85f, 0f), Quaternion.Euler(-52f, c * 90f, 0f), 0.72f, 0.92f, 0.10f, PbrMatId.FoliageCard);
                    }
                    break;

                case ResourceNodeKind.FlintBoulder:
                    mb.AddCraggyRock(new Vector3(0f, 0.42f, 0f), new Vector3(1.25f, 0.82f, 1.12f), Quaternion.Euler(4, 18, -3), 41, PbrMatId.StoneFlint);
                    mb.AddCraggyRock(new Vector3(0.62f, 0.28f, 0.45f), new Vector3(0.68f, 0.50f, 0.62f), Quaternion.Euler(-6, 54, 14), 42, PbrMatId.StoneFlint);
                    mb.AddCraggyRock(new Vector3(-0.55f, 0.24f, -0.35f), new Vector3(0.55f, 0.42f, 0.52f), Quaternion.Euler(8, -32, 6), 43, PbrMatId.StoneFlint);
                    break;

                case ResourceNodeKind.IronVein:
                    mb.AddCraggyRock(new Vector3(0f, 0.48f, 0f), new Vector3(1.30f, 0.92f, 1.18f), Quaternion.Euler(6, 12, 0), 73, PbrMatId.IronOre);
                    mb.AddCraggyRock(new Vector3(-0.46f, 0.58f, 0.38f), new Vector3(0.50f, 0.40f, 0.44f), Quaternion.Euler(14, 42, -10), 74, PbrMatId.IronForged);
                    mb.AddCraggyRock(new Vector3(0.52f, 0.34f, -0.32f), new Vector3(0.58f, 0.46f, 0.52f), Quaternion.Euler(-8, 70, 5), 75, PbrMatId.IronOre);
                    break;

                case ResourceNodeKind.BerryBush:
                    for (int s = 0; s < 5; s++)
                    {
                        float yaw = s * 72f;
                        Vector3 d = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                        mb.AddSmoothTube(new[] { Vector3.down * 0.05f, d * 0.32f + Vector3.up * 0.38f, d * 0.55f + Vector3.up * 0.62f }, new[] { 0.045f, 0.030f, 0.015f }, 6, PbrMatId.BarkPine);
                        mb.AddFoliageCard(Vector3.up * 0.28f, Quaternion.Euler(26f, yaw, 12f), 0.78f, 0.85f, 0.16f, PbrMatId.FoliageCard);
                        mb.AddFoliageCard(Vector3.up * 0.35f, Quaternion.Euler(14f, yaw + 36f, -18f), 0.70f, 0.78f, 0.14f, PbrMatId.FoliageCard);
                    }
                    mb.AddSmoothSphere(new Vector3(0.32f, 0.52f, 0.32f), Vector3.one * 0.075f, Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    mb.AddSmoothSphere(new Vector3(-0.34f, 0.56f, 0.24f), Vector3.one * 0.070f, Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    mb.AddSmoothSphere(new Vector3(0.10f, 0.62f, -0.35f), Vector3.one * 0.075f, Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    mb.AddSmoothSphere(new Vector3(-0.18f, 0.48f, -0.28f), Vector3.one * 0.068f, Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    break;

                case ResourceNodeKind.MushroomCluster:
                    mb.AddSmoothTube(new[] { Vector3.zero, new Vector3(0.02f, 0.18f, 0f), new Vector3(0f, 0.34f, 0f) }, new[] { 0.085f, 0.065f, 0.055f }, 10, PbrMatId.PaperParchment);
                    mb.AddSmoothSphere(new Vector3(0f, 0.35f, 0f), new Vector3(0.28f, 0.12f, 0.28f), Quaternion.identity, 6, 12, PbrMatId.CrystalConduit);
                    mb.AddSmoothTube(new[] { new Vector3(0.26f, 0f, 0.18f), new Vector3(0.28f, 0.22f, 0.20f) }, new[] { 0.06f, 0.045f }, 10, PbrMatId.PaperParchment);
                    mb.AddSmoothSphere(new Vector3(0.28f, 0.23f, 0.20f), new Vector3(0.18f, 0.08f, 0.18f), Quaternion.identity, 6, 10, PbrMatId.CrystalConduit);
                    break;
            }
            return mb.Build($"Mesh_Node_{kind}", out mats);
        }

        public static Mesh BuildBoarTorso(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // Muscular barrel chest + tapered hindquarters + dorsal bristle ridge + tail
            mb.AddSmoothTube(
                new[]
                {
                    new Vector3(0f, -0.02f, -0.58f),
                    new Vector3(0f,  0.02f, -0.24f),
                    new Vector3(0f,  0.07f,  0.18f),
                    new Vector3(0f,  0.06f,  0.48f)
                },
                new[] { 0.16f, 0.31f, 0.37f, 0.28f }, 14, PbrMatId.SkinBoar, true, 1.4f);
            mb.AddSmoothTube(
                new[] { new Vector3(0f, 0.26f, -0.35f), new Vector3(0f, 0.38f, 0.08f), new Vector3(0f, 0.34f, 0.42f) },
                new[] { 0.06f, 0.11f, 0.08f }, 10, PbrMatId.BarkPine);
            mb.AddSmoothTube(
                new[] { new Vector3(0f, 0.04f, -0.56f), new Vector3(0.02f, -0.08f, -0.72f) },
                new[] { 0.032f, 0.015f }, 8, PbrMatId.SkinBoar);
            return mb.Build("Mesh_Boar_Torso", out mats);
        }

        public static Mesh BuildBoarHead(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // Sloped heavy skull + flat rooting snout + pointed ears + curved ivory tusks
            mb.AddSmoothTube(
                new[] { new Vector3(0f, 0.02f, -0.04f), new Vector3(0f, -0.01f, 0.22f), new Vector3(0f, -0.06f, 0.44f), new Vector3(0f, -0.07f, 0.56f) },
                new[] { 0.23f, 0.20f, 0.12f, 0.095f }, 12, PbrMatId.SkinBoar);
            // Ears
            mb.AddUvBox(new Vector3(-0.17f, 0.16f, 0.08f), new Vector3(0.07f, 0.15f, 0.10f), Quaternion.Euler(20f, 0f, 34f), PbrMatId.SkinBoar);
            mb.AddUvBox(new Vector3( 0.17f, 0.16f, 0.08f), new Vector3(0.07f, 0.15f, 0.10f), Quaternion.Euler(20f, 0f, -34f), PbrMatId.SkinBoar);
            // Curved tusks
            mb.AddSmoothTube(new[] { new Vector3(-0.08f, -0.08f, 0.42f), new Vector3(-0.14f, -0.04f, 0.49f), new Vector3(-0.15f, 0.05f, 0.51f) }, new[] { 0.026f, 0.018f, 0.004f }, 8, PbrMatId.PaperParchment);
            mb.AddSmoothTube(new[] { new Vector3( 0.08f, -0.08f, 0.42f), new Vector3( 0.14f, -0.04f, 0.49f), new Vector3( 0.15f, 0.05f, 0.51f) }, new[] { 0.026f, 0.018f, 0.004f }, 8, PbrMatId.PaperParchment);
            return mb.Build("Mesh_Boar_Head", out mats);
        }

        public static Mesh BuildBoarLeg(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothTube(new[] { Vector3.zero, new Vector3(0f, -0.18f, -0.02f), new Vector3(0f, -0.42f, 0.01f) }, new[] { 0.092f, 0.062f, 0.048f }, 10, PbrMatId.SkinBoar);
            mb.AddSmoothCylinder(new Vector3(0f, -0.42f, 0.01f), new Vector3(0f, -0.49f, 0.01f), 0.052f, 0.056f, 10, PbrMatId.StoneFlint);
            return mb.Build("Mesh_Boar_Leg", out mats);
        }

        public static Mesh BuildStalkerTorso(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // Gaunt hunched ribcage + tapered waist + shoulder blades
            mb.AddSmoothTube(new[] { new Vector3(0f, -0.46f, 0f), new Vector3(0f, -0.10f, 0.03f), new Vector3(0f, 0.25f, 0.07f), new Vector3(0f, 0.48f, 0.11f) }, new[] { 0.15f, 0.19f, 0.29f, 0.25f }, 12, PbrMatId.SkinStalker);
            for (int r = 0; r < 3; r++)
            {
                float y = 0.02f + r * 0.12f;
                mb.AddSmoothCylinder(new Vector3(-0.24f, y, 0.05f), new Vector3(0.24f, y, 0.05f), 0.035f, 0.035f, 8, PbrMatId.PaperParchment);
            }
            return mb.Build("Mesh_Stalker_Torso", out mats);
        }

        public static Mesh BuildStalkerHead(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(0f, 0.15f, 0.05f), new Vector3(0.18f, 0.23f, 0.22f), Quaternion.Euler(14, 0, 0), 7, 12, PbrMatId.SkinStalker, 91, 0.14f);
            // Branched dark antlers
            mb.AddSmoothTube(new[] { new Vector3(-0.10f, 0.30f, 0.02f), new Vector3(-0.24f, 0.54f, -0.05f), new Vector3(-0.30f, 0.76f, 0.06f) }, new[] { 0.034f, 0.022f, 0.008f }, 8, PbrMatId.BarkPine);
            mb.AddSmoothTube(new[] { new Vector3( 0.10f, 0.30f, 0.02f), new Vector3( 0.24f, 0.54f, -0.05f), new Vector3( 0.30f, 0.76f, 0.06f) }, new[] { 0.034f, 0.022f, 0.008f }, 8, PbrMatId.BarkPine);
            // Glowing predator eyes
            mb.AddSmoothSphere(new Vector3(-0.075f, 0.17f, 0.22f), Vector3.one * 0.038f, Quaternion.identity, 5, 8, PbrMatId.StalkerEyeGlow);
            mb.AddSmoothSphere(new Vector3( 0.075f, 0.17f, 0.22f), Vector3.one * 0.038f, Quaternion.identity, 5, 8, PbrMatId.StalkerEyeGlow);
            return mb.Build("Mesh_Stalker_Head", out mats);
        }

        public static Mesh BuildStalkerLimb(bool isArm, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            float len = isArm ? 0.88f : 0.94f;
            mb.AddSmoothTube(
                new[] { Vector3.zero, new Vector3(0f, -len * 0.48f, isArm ? 0.10f : -0.04f), new Vector3(0f, -len, isArm ? 0.18f : 0.02f) },
                new[] { 0.085f, 0.060f, 0.028f }, 10, PbrMatId.SkinStalker);
            if (isArm)
            {
                mb.AddSmoothTube(new[] { new Vector3(0f, -len, 0.18f), new Vector3(0f, -len - 0.16f, 0.24f) }, new[] { 0.020f, 0.003f }, 6, PbrMatId.StoneFlint);
            }
            return mb.Build(isArm ? "Mesh_Stalker_Arm" : "Mesh_Stalker_Leg", out mats);
        }

        public static Mesh BuildCoastalRockOutcropMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddCraggyRock(new Vector3(0f, 0.65f, 0f), new Vector3(2.4f, 1.6f, 2.0f), Quaternion.Euler(6, 22, -4), 112, PbrMatId.StoneFlint);
            mb.AddCraggyRock(new Vector3(1.2f, 0.40f, 0.7f), new Vector3(1.4f, 1.0f, 1.2f), Quaternion.Euler(-8, 65, 10), 113, PbrMatId.StoneFlint);
            return mb.Build("Mesh_Coastal_Outcrop", out mats);
        }

        public static Mesh BuildIslandGrassFieldMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            var rng = new System.Random(4099);
            int placed = 0;
            for (int i = 0; i < 2400 && placed < 900; i++)
            {
                float x = Mathf.Lerp(-54f, 54f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-36f, 50f, (float)rng.NextDouble());
                // Keep starter campfire spot clear
                if (Vector2.Distance(new Vector2(x, z), new Vector2(3.2f, -23.5f)) < 2.5f) continue;

                float y = SampleIslandHeight(x, z);
                if (y < 1.45f || y > 5.2f) continue;

                float w = Mathf.Lerp(0.85f, 1.45f, (float)rng.NextDouble());
                float h = Mathf.Lerp(0.45f, 0.92f, (float)rng.NextDouble());
                float yaw = (float)rng.NextDouble() * 360f;
                mb.AddGrassClump(new Vector3(x, y - 0.04f, z), w, h, yaw, PbrMatId.GrassField);
                placed++;
            }
            return mb.Build("Mesh_EmberIsle_GrassField", out mats);
        }

        public static Mesh BuildFirstPersonArmsMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // Right forearm (sleeved cuff -> wrist -> palm gripping tool socket at (0,0,0))
            mb.AddSmoothTube(
                new[] { new Vector3(0.20f, -0.30f, -0.45f), new Vector3(0.08f, -0.15f, -0.22f) },
                new[] { 0.072f, 0.056f }, 12, PbrMatId.LeatherFabric);
            mb.AddSmoothTube(
                new[] { new Vector3(0.08f, -0.15f, -0.22f), new Vector3(0.01f, -0.05f, -0.04f) },
                new[] { 0.050f, 0.044f }, 12, PbrMatId.SkinHuman);
            mb.AddSmoothSphere(new Vector3(0.005f, -0.03f, 0.01f), new Vector3(0.046f, 0.048f, 0.056f), Quaternion.identity, 6, 10, PbrMatId.SkinHuman);

            // Subtle Left support forearm resting low on left edge of camera view
            mb.AddSmoothTube(
                new[] { new Vector3(-0.68f, -0.34f, -0.42f), new Vector3(-0.56f, -0.20f, -0.18f) },
                new[] { 0.070f, 0.055f }, 12, PbrMatId.LeatherFabric);
            mb.AddSmoothTube(
                new[] { new Vector3(-0.56f, -0.20f, -0.18f), new Vector3(-0.46f, -0.11f, -0.02f) },
                new[] { 0.048f, 0.042f }, 12, PbrMatId.SkinHuman);

            return mb.Build("Mesh_FirstPerson_Arms", out mats);
        }

        public static float SampleIslandHeight(float x, float z)
        {
            float dist = Mathf.Sqrt(x * x + z * z);
            float islandMask = Mathf.Clamp01(1f - Mathf.Pow(dist / 78f, 2.2f));
            float ridge = Mathf.PerlinNoise((x + 120f) * 0.032f, (z + 120f) * 0.032f) * 8.5f;
            float detail = Mathf.PerlinNoise((x - 40f) * 0.09f, (z + 85f) * 0.09f) * 1.6f;

            float starterFlat = Mathf.Clamp01(Vector2.Distance(new Vector2(x, z), new Vector2(0f, -26f)) / 14f);
            float rawHeight = (islandMask * (2.6f + ridge + detail)) - 2.4f;
            float starterHeight = 1.4f;
            return Mathf.Lerp(starterHeight, rawHeight, starterFlat * 0.85f + 0.15f);
        }

        public static Mesh BuildIslandTerrainMesh(float halfSize = 95f, int res = 112)
        {
            int stride = res + 1;
            int vertCount = stride * stride;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[res * res * 6];

            float step = (halfSize * 2f) / res;
            for (int gz = 0; gz <= res; gz++)
            {
                for (int gx = 0; gx <= res; gx++)
                {
                    float x = -halfSize + gx * step;
                    float z = -halfSize + gz * step;
                    int idx = gz * stride + gx;
                    verts[idx] = new Vector3(x, SampleIslandHeight(x, z), z);
                    uvs[idx] = new Vector2(gx / (float)res, gz / (float)res);
                }
            }

            int t = 0;
            for (int gz = 0; gz < res; gz++)
            {
                for (int gx = 0; gx < res; gx++)
                {
                    int i00 = gz * stride + gx;
                    int i10 = i00 + 1;
                    int i01 = i00 + stride;
                    int i11 = i01 + 1;

                    tris[t++] = i00; tris[t++] = i01; tris[t++] = i11;
                    tris[t++] = i00; tris[t++] = i11; tris[t++] = i10;
                }
            }

            var mesh = new Mesh { name = "Mesh_EmberIsle_Terrain" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
