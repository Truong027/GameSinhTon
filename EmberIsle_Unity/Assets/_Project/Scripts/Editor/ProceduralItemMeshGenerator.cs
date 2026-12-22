using UnityEngine;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.Editor
{
    public static class ProceduralItemMeshGenerator
    {
        public static Mesh BuildItemMesh(ItemMeshShape shape, out PbrMatId[] mats)
        {
            if ((int)shape >= 83 && (int)shape <= 132)
            {
                return ProceduralArchetypeMeshBuilderBatch2.BuildBatch2Mesh(shape, out mats);
            }
            if ((int)shape >= 33)
            {
                return ProceduralArchetypeMeshBuilder.BuildBatch1Mesh(shape, out mats);
            }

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

                case ItemMeshShape.EmberHerbSeed:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.050f, 0.078f, 0.050f), Quaternion.identity, 6, 10, PbrMatId.EmberGlow);
                    mb.AddUvBox(new Vector3(0.040f, 0.052f, 0f), new Vector3(0.080f, 0.012f, 0.042f), Quaternion.Euler(0, 0, 28), PbrMatId.FoliagePine);
                    break;

                case ItemMeshShape.EmberHerb:
                    for (int s = -1; s <= 1; s++)
                    {
                        mb.AddSmoothCylinder(new Vector3(s * 0.025f, -0.14f, 0f), new Vector3(s * 0.048f, 0.12f, 0f), 0.014f, 0.008f, 6, PbrMatId.FoliagePine);
                        mb.AddSmoothSphere(new Vector3(s * 0.052f, 0.14f, 0f), new Vector3(0.032f, 0.044f, 0.032f), Quaternion.identity, 5, 8, PbrMatId.EmberGlow);
                    }
                    mb.AddSmoothCylinder(new Vector3(0f, -0.05f, 0f), new Vector3(0f, -0.01f, 0f), 0.038f, 0.038f, 8, PbrMatId.LeatherFabric);
                    break;

                case ItemMeshShape.SunRootSeed:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.052f, 0.072f, 0.052f), Quaternion.identity, 6, 10, PbrMatId.WoodTimber);
                    mb.AddSmoothCylinder(new Vector3(0f, 0.05f, 0f), new Vector3(0.02f, 0.12f, 0f), 0.014f, 0.006f, 6, PbrMatId.FoliagePine);
                    break;

                case ItemMeshShape.SunRoot:
                    mb.AddSmoothCylinder(new Vector3(0f, -0.16f, 0f), new Vector3(0f, 0.06f, 0f), 0.018f, 0.064f, 10, PbrMatId.WoodTimber);
                    mb.AddSmoothSphere(new Vector3(0f, 0.04f, 0f), new Vector3(0.075f, 0.065f, 0.075f), Quaternion.identity, 6, 10, PbrMatId.WoodTimber, 21, 0.12f);
                    mb.AddUvBox(new Vector3(-0.04f, 0.11f, 0f), new Vector3(0.09f, 0.014f, 0.045f), Quaternion.Euler(0, 0, -24), PbrMatId.FoliagePine);
                    mb.AddUvBox(new Vector3( 0.04f, 0.11f, 0f), new Vector3(0.09f, 0.014f, 0.045f), Quaternion.Euler(0, 0,  24), PbrMatId.FoliagePine);
                    break;

                case ItemMeshShape.FishingRod:
                    mb.AddSmoothCylinder(new Vector3(0f, -0.32f, 0f), new Vector3(0f, -0.06f, 0f), 0.026f, 0.022f, 8, PbrMatId.LeatherFabric);
                    mb.AddSmoothTube(
                        new[] { new Vector3(0f, -0.06f, 0f), new Vector3(0f, 0.36f, 0.06f), new Vector3(0f, 0.72f, 0.24f), new Vector3(0f, 0.92f, 0.44f) },
                        new[] { 0.020f, 0.015f, 0.010f, 0.005f }, 8, PbrMatId.WoodTimber);
                    mb.AddSmoothCylinder(new Vector3(0.028f, -0.02f, 0.02f), new Vector3(-0.028f, -0.02f, 0.02f), 0.032f, 0.032f, 10, PbrMatId.IronForged);
                    mb.AddSmoothSphere(new Vector3(0f, 0.64f, 0.44f), new Vector3(0.036f, 0.045f, 0.036f), Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    break;

                case ItemMeshShape.CoastalTrout:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.062f, 0.095f, 0.26f), Quaternion.identity, 7, 12, PbrMatId.FishScale);
                    mb.AddUvBox(new Vector3(0f, 0.01f, -0.25f), new Vector3(0.014f, 0.13f, 0.10f), Quaternion.Euler(22, 0, 0), PbrMatId.FishScale);
                    mb.AddUvBox(new Vector3(0f, 0.085f, 0.01f), new Vector3(0.012f, 0.065f, 0.11f), Quaternion.Euler(-15, 0, 0), PbrMatId.FoliagePine);
                    break;

                case ItemMeshShape.LagoonPerch:
                    mb.AddSmoothSphere(Vector3.zero, new Vector3(0.078f, 0.125f, 0.22f), Quaternion.identity, 7, 12, PbrMatId.FishScale);
                    mb.AddUvBox(new Vector3(0f, 0.01f, -0.22f), new Vector3(0.014f, 0.14f, 0.09f), Quaternion.Euler(18, 0, 0), PbrMatId.FishScale);
                    mb.AddUvBox(new Vector3(0f, 0.11f, 0.02f), new Vector3(0.014f, 0.075f, 0.12f), Quaternion.Euler(-10, 0, 0), PbrMatId.EmberGlow);
                    break;

                case ItemMeshShape.GrilledFish:
                    mb.AddSmoothCylinder(new Vector3(0f, -0.22f, 0f), new Vector3(0f, 0.24f, 0f), 0.012f, 0.008f, 6, PbrMatId.WoodTimber);
                    mb.AddSmoothSphere(new Vector3(0f, 0.04f, 0f), new Vector3(0.065f, 0.19f, 0.048f), Quaternion.identity, 7, 10, PbrMatId.MeatCooked, 17, 0.10f);
                    break;

                case ItemMeshShape.HeartyStew:
                    mb.AddSmoothCylinder(new Vector3(0f, -0.06f, 0f), new Vector3(0f, 0.05f, 0f), 0.11f, 0.16f, 14, PbrMatId.WoodTimber);
                    mb.AddSmoothCylinder(new Vector3(0f, 0.028f, 0f), new Vector3(0f, 0.046f, 0f), 0.138f, 0.138f, 14, PbrMatId.EmberGlow);
                    mb.AddSmoothSphere(new Vector3(-0.04f, 0.05f, 0.02f), new Vector3(0.04f, 0.028f, 0.04f), Quaternion.identity, 5, 8, PbrMatId.MeatCooked);
                    mb.AddSmoothSphere(new Vector3( 0.04f, 0.05f, -0.02f), new Vector3(0.036f, 0.024f, 0.036f), Quaternion.identity, 5, 8, PbrMatId.FoliagePine);
                    mb.AddSmoothCylinder(new Vector3(0.03f, 0.04f, 0f), new Vector3(0.14f, 0.16f, 0f), 0.012f, 0.010f, 6, PbrMatId.WoodTimber);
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
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * Mathf.PI * 2f / 10f + (i % 2) * 0.08f;
                        float rad = 0.52f + (i % 3) * 0.03f;
                        mb.AddCraggyRock(
                            new Vector3(Mathf.Cos(a) * rad, 0.06f, Mathf.Sin(a) * rad),
                            new Vector3(0.18f + (i % 2) * 0.04f, 0.18f, 0.16f + (i % 3) * 0.03f),
                            Quaternion.Euler(i * 12f, i * 38f, 0f), i + 9, PbrMatId.StoneFlint);
                    }
                    // Charred organic ash ring + glowing ember core bed (anchored below ground for sloped beaches)
                    mb.AddSmoothSphere(new Vector3(0f, -0.04f, 0f), new Vector3(0.64f, 0.10f, 0.64f), Quaternion.identity, 5, 12, PbrMatId.MeatBurnt, 13, 0.18f);
                    mb.AddSmoothSphere(new Vector3(0f, -0.02f, 0f), new Vector3(0.36f, 0.12f, 0.36f), Quaternion.identity, 5, 10, PbrMatId.EmberGlow, 7, 0.15f);
                    // 5 crossed firewood logs
                    for (int l = 0; l < 5; l++)
                    {
                        float la = l * Mathf.PI * 2f / 5f + 0.3f;
                        Vector3 d = new Vector3(Mathf.Cos(la), 0f, Mathf.Sin(la));
                        mb.AddSmoothCylinder(-d * 0.38f + Vector3.up * 0.08f, d * 0.24f + Vector3.up * 0.26f, 0.068f, 0.054f, 9, PbrMatId.BarkPine);
                    }
                    // Forged iron 6-bar grate + support posts
                    mb.AddSmoothCylinder(new Vector3(-0.44f, 0.52f, -0.24f), new Vector3(0.44f, 0.52f, -0.24f), 0.018f, 0.018f, 8, PbrMatId.IronForged);
                    mb.AddSmoothCylinder(new Vector3(-0.44f, 0.52f,  0.24f), new Vector3(0.44f, 0.52f,  0.24f), 0.018f, 0.018f, 8, PbrMatId.IronForged);
                    mb.AddSmoothCylinder(new Vector3(-0.44f, 0.52f, -0.24f), new Vector3(-0.44f, 0.52f, 0.24f), 0.018f, 0.018f, 8, PbrMatId.IronForged);
                    mb.AddSmoothCylinder(new Vector3( 0.44f, 0.52f, -0.24f), new Vector3( 0.44f, 0.52f, 0.24f), 0.018f, 0.018f, 8, PbrMatId.IronForged);
                    for (int g = 0; g < 6; g++)
                    {
                        float gz = Mathf.Lerp(-0.18f, 0.18f, g / 5f);
                        mb.AddSmoothCylinder(new Vector3(-0.44f, 0.52f, gz), new Vector3(0.44f, 0.52f, gz), 0.011f, 0.011f, 6, PbrMatId.IronForged);
                    }
                    mb.AddSmoothCylinder(new Vector3(-0.44f, -0.25f, 0f), new Vector3(-0.44f, 0.54f, 0f), 0.024f, 0.020f, 8, PbrMatId.IronForged);
                    mb.AddSmoothCylinder(new Vector3(0.44f, -0.25f, 0f), new Vector3(0.44f, 0.54f, 0f), 0.024f, 0.020f, 8, PbrMatId.IronForged);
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

                case BuildPieceType.DeadfallTrap:
                    // A-frame support uprights + trigger stake
                    mb.AddSmoothCylinder(new Vector3(-0.92f, 0f, -0.45f), new Vector3(-0.92f, 1.48f, 0f), 0.068f, 0.056f, 8, PbrMatId.BarkPine);
                    mb.AddSmoothCylinder(new Vector3(-0.92f, 0f,  0.45f), new Vector3(-0.92f, 1.48f, 0f), 0.068f, 0.056f, 8, PbrMatId.BarkPine);
                    mb.AddSmoothCylinder(new Vector3( 0.92f, 0f, -0.45f), new Vector3( 0.92f, 1.48f, 0f), 0.068f, 0.056f, 8, PbrMatId.BarkPine);
                    mb.AddSmoothCylinder(new Vector3( 0.92f, 0f,  0.45f), new Vector3( 0.92f, 1.48f, 0f), 0.068f, 0.056f, 8, PbrMatId.BarkPine);
                    mb.AddSmoothCylinder(new Vector3(0f, 0f, 0f), new Vector3(0f, 0.55f, 0f), 0.036f, 0.022f, 6, PbrMatId.WoodTimber);
                    mb.AddUvBox(new Vector3(0f, 0.04f, 0f), new Vector3(1.9f, 0.08f, 0.9f), Quaternion.identity, PbrMatId.WoodTimber);
                    break;

                case BuildPieceType.BrazierPalisade:
                    // 5 sharpened lashed palisade logs + crossbeam + elevated iron fire basket
                    for (int p = -2; p <= 2; p++)
                    {
                        float px = p * 0.56f;
                        mb.AddSmoothCylinder(new Vector3(px, 0f, 0f), new Vector3(px, 1.95f, 0f), 0.14f, 0.12f, 9, PbrMatId.BarkPine);
                        mb.AddSmoothCylinder(new Vector3(px, 1.95f, 0f), new Vector3(px, 2.38f, 0f), 0.12f, 0.01f, 9, PbrMatId.WoodTimber);
                    }
                    mb.AddUvBox(new Vector3(0f, 1.10f, 0f), new Vector3(2.85f, 0.16f, 0.24f), Quaternion.identity, PbrMatId.WoodTimber);
                    mb.AddSmoothCylinder(new Vector3(0f, 1.55f, 0.30f), new Vector3(0f, 1.88f, 0.30f), 0.18f, 0.32f, 10, PbrMatId.IronForged);
                    mb.AddSmoothSphere(new Vector3(0f, 1.86f, 0.30f), new Vector3(0.24f, 0.12f, 0.24f), Quaternion.identity, 5, 8, PbrMatId.EmberGlow);
                    break;
            }
            return mb.Build($"Mesh_Build_{type}", out mats);
        }

        public static Mesh BuildDeadfallHeavyLogMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(-1.05f, 0f, 0f), new Vector3(1.05f, 0f, 0f), 0.19f, 0.17f, 12, PbrMatId.BarkPine);
            mb.AddCraggyRock(new Vector3(0f, 0.14f, 0f), new Vector3(0.38f, 0.28f, 0.34f), Quaternion.identity, 31, PbrMatId.StoneFlint);
            mb.AddSmoothCylinder(new Vector3(-0.72f, 0f, 0f), new Vector3(-0.72f, -0.18f, 0f), 0.04f, 0.005f, 6, PbrMatId.IronForged);
            mb.AddSmoothCylinder(new Vector3( 0.72f, 0f, 0f), new Vector3( 0.72f, -0.18f, 0f), 0.04f, 0.005f, 6, PbrMatId.IronForged);
            return mb.Build("Mesh_Build_DeadfallHeavyLog", out mats);
        }

        public static Mesh BuildResourceNodeMesh(ResourceNodeKind kind, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            switch (kind)
            {
                case ResourceNodeKind.PineTree:
                    // Deep flared root buttresses + curved realistic coastal pine trunk (anchored -0.55m for slopes)
                    for (int r = 0; r < 5; r++)
                    {
                        float ang = r * Mathf.PI * 2f / 5f + 0.3f;
                        Vector3 rd = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                        mb.AddSmoothTube(
                            new[] { rd * 0.78f + Vector3.down * 0.55f, rd * 0.30f + Vector3.up * 0.30f, Vector3.up * 1.05f },
                            new[] { 0.15f, 0.22f, 0.27f }, 8, PbrMatId.BarkPine);
                    }
                    mb.AddSmoothTube(
                        new[] { Vector3.down * 0.45f, new Vector3(0.07f, 2.0f, 0.04f), new Vector3(0.03f, 4.4f, -0.04f), new Vector3(-0.02f, 7.2f, 0f) },
                        new[] { 0.40f, 0.26f, 0.16f, 0.045f }, 12, PbrMatId.BarkPine, true, 1.9f);

                    // Lower deadwood snags
                    for (int d = 0; d < 3; d++)
                    {
                        float dyaw = d * 125f + 25f;
                        Vector3 dDir = Quaternion.Euler(0f, dyaw, 0f) * Vector3.forward;
                        mb.AddSmoothTube(
                            new[] { new Vector3(0f, 1.45f + d * 0.25f, 0f), dDir * 0.55f + Vector3.up * (1.35f + d * 0.25f) },
                            new[] { 0.048f, 0.014f }, 6, PbrMatId.BarkPine);
                    }

                    // 6 layered tiers of branching limbs + volumetric alpha-clipped conifer boughs
                    int[] tierCounts = { 9, 8, 7, 6, 5, 4 };
                    float[] tierHeights = { 2.30f, 3.25f, 4.20f, 5.08f, 5.85f, 6.50f };
                    float[] tierRadii = { 2.38f, 2.05f, 1.70f, 1.32f, 0.92f, 0.56f };
                    for (int t = 0; t < tierHeights.Length; t++)
                    {
                        int branches = tierCounts[t];
                        float ty = tierHeights[t];
                        float tr = tierRadii[t];
                        for (int b = 0; b < branches; b++)
                        {
                            float yaw = (b / (float)branches) * 360f + t * 29f;
                            Quaternion qYaw = Quaternion.Euler(0f, yaw, 0f);
                            Vector3 dir = qYaw * Vector3.forward;
                            Vector3 bStart = new Vector3(0f, ty, 0f);
                            Vector3 bMid = bStart + dir * (tr * 0.52f) + Vector3.down * 0.08f;
                            Vector3 bEnd = bStart + dir * (tr * 0.94f) + Vector3.down * 0.30f;
                            if (t < 4)
                            {
                                mb.AddSmoothTube(new[] { bStart, bMid, bEnd }, new[] { 0.075f, 0.044f, 0.016f }, 6, PbrMatId.BarkPine);
                            }

                            mb.AddFoliageCard(bStart + dir * 0.20f, Quaternion.Euler(17f, yaw, 9f), tr * 0.98f, tr * 1.08f, tr * 0.24f, PbrMatId.FoliageCard);
                            mb.AddFoliageCard(bMid, Quaternion.Euler(24f, yaw + 16f, -15f), tr * 0.88f, tr * 0.88f, tr * 0.20f, PbrMatId.FoliageCard);
                        }
                    }
                    for (int c = 0; c < 4; c++)
                    {
                        mb.AddFoliageCard(new Vector3(0f, 6.75f, 0f), Quaternion.Euler(-52f, c * 90f, 0f), 0.72f, 0.96f, 0.10f, PbrMatId.FoliageCard);
                    }
                    break;

                case ResourceNodeKind.FlintBoulder:
                    mb.AddCraggyRock(new Vector3(0f, 0.20f, 0f), new Vector3(1.25f, 0.82f, 1.12f), Quaternion.Euler(4, 18, -3), 41, PbrMatId.StoneFlint);
                    mb.AddCraggyRock(new Vector3(0.62f, 0.06f, 0.45f), new Vector3(0.68f, 0.50f, 0.62f), Quaternion.Euler(-6, 54, 14), 42, PbrMatId.StoneFlint);
                    mb.AddCraggyRock(new Vector3(-0.55f, 0.04f, -0.35f), new Vector3(0.55f, 0.42f, 0.52f), Quaternion.Euler(8, -32, 6), 43, PbrMatId.StoneFlint);
                    break;

                case ResourceNodeKind.IronVein:
                    mb.AddCraggyRock(new Vector3(0f, 0.24f, 0f), new Vector3(1.30f, 0.92f, 1.18f), Quaternion.Euler(6, 12, 0), 73, PbrMatId.IronOre);
                    mb.AddCraggyRock(new Vector3(-0.46f, 0.28f, 0.38f), new Vector3(0.50f, 0.48f, 0.44f), Quaternion.Euler(14, 42, -10), 74, PbrMatId.IronForged);
                    mb.AddCraggyRock(new Vector3(0.52f, 0.08f, -0.32f), new Vector3(0.58f, 0.48f, 0.52f), Quaternion.Euler(-8, 70, 5), 75, PbrMatId.IronOre);
                    break;

                case ResourceNodeKind.BerryBush:
                    for (int s = 0; s < 6; s++)
                    {
                        float yaw = s * 60f;
                        Vector3 d = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                        mb.AddSmoothTube(new[] { Vector3.down * 0.25f, d * 0.34f + Vector3.up * 0.38f, d * 0.58f + Vector3.up * 0.64f }, new[] { 0.045f, 0.028f, 0.014f }, 6, PbrMatId.BarkPine);
                        mb.AddFoliageCard(Vector3.up * 0.24f, Quaternion.Euler(24f, yaw, 14f), 0.84f, 0.92f, 0.18f, PbrMatId.BushLeafCard);
                        mb.AddFoliageCard(Vector3.up * 0.32f, Quaternion.Euler(12f, yaw + 30f, -18f), 0.76f, 0.84f, 0.16f, PbrMatId.BushLeafCard);
                    }
                    mb.AddSmoothSphere(new Vector3(0.32f, 0.52f, 0.32f), Vector3.one * 0.075f, Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    mb.AddSmoothSphere(new Vector3(-0.34f, 0.56f, 0.24f), Vector3.one * 0.070f, Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    mb.AddSmoothSphere(new Vector3(0.10f, 0.62f, -0.35f), Vector3.one * 0.075f, Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    mb.AddSmoothSphere(new Vector3(-0.18f, 0.48f, -0.28f), Vector3.one * 0.068f, Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    mb.AddSmoothSphere(new Vector3(0.24f, 0.66f, -0.10f), Vector3.one * 0.064f, Quaternion.identity, 5, 8, PbrMatId.BerryOrganic);
                    break;

                case ResourceNodeKind.MushroomCluster:
                    mb.AddSmoothTube(new[] { Vector3.down * 0.18f, new Vector3(0.02f, 0.18f, 0f), new Vector3(0f, 0.34f, 0f) }, new[] { 0.085f, 0.065f, 0.055f }, 10, PbrMatId.PaperParchment);
                    mb.AddSmoothSphere(new Vector3(0f, 0.35f, 0f), new Vector3(0.28f, 0.12f, 0.28f), Quaternion.identity, 6, 12, PbrMatId.CrystalConduit);
                    mb.AddSmoothTube(new[] { new Vector3(0.26f, -0.18f, 0.18f), new Vector3(0.28f, 0.22f, 0.20f) }, new[] { 0.06f, 0.045f }, 10, PbrMatId.PaperParchment);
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
            mb.AddCraggyRock(new Vector3(0f, 0.30f, 0f), new Vector3(2.4f, 1.6f, 2.0f), Quaternion.Euler(6, 22, -4), 112, PbrMatId.StoneFlint);
            mb.AddCraggyRock(new Vector3(1.2f, 0.08f, 0.7f), new Vector3(1.4f, 1.0f, 1.2f), Quaternion.Euler(-8, 65, 10), 113, PbrMatId.StoneFlint);
            return mb.Build("Mesh_Coastal_Outcrop", out mats);
        }

        public static float SampleMeshHeight(float x, float z, float halfSize = IslandTopology.TerrainHalfSize, int res = 220)
        {
            float step = (halfSize * 2f) / res;
            float fx = Mathf.Clamp((x + halfSize) / step, 0f, res - 0.0001f);
            float fz = Mathf.Clamp((z + halfSize) / step, 0f, res - 0.0001f);
            int gx = Mathf.FloorToInt(fx);
            int gz = Mathf.FloorToInt(fz);
            float u = fx - gx;
            float v = fz - gz;

            float x0 = -halfSize + gx * step;
            float z0 = -halfSize + gz * step;
            float h00 = SampleIslandHeight(x0, z0);
            float h11 = SampleIslandHeight(x0 + step, z0 + step);
            if (v >= u)
            {
                float h01 = SampleIslandHeight(x0, z0 + step);
                return h00 + v * (h01 - h00) + u * (h11 - h01);
            }
            float h10 = SampleIslandHeight(x0 + step, z0);
            return h00 + u * (h10 - h00) + v * (h11 - h10);
        }

        public static Mesh BuildSingleGrassTuftMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddGrassClump(Vector3.zero, 1.05f, 0.72f, 0f, PbrMatId.GrassField);
            return mb.Build("Mesh_Instanced_GrassTuft", out mats);
        }

        public static Mesh BuildSingleFernTuftMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddFernClump(Vector3.zero, 0.92f, 0.62f, 0f, PbrMatId.FernCard);
            return mb.Build("Mesh_Instanced_FernTuft", out mats);
        }

        public static Mesh BuildSingleDryGrassTuftMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddGrassClump(Vector3.zero, 1.15f, 0.88f, 0f, PbrMatId.DryGrassCard);
            return mb.Build("Mesh_Instanced_DryGrassTuft", out mats);
        }

        public static Mesh BuildIslandGrassFieldMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            var rng = new System.Random(4099);
            int placed = 0;
            for (int i = 0; i < 12000 && placed < 4200; i++)
            {
                float x = Mathf.Lerp(-155f, 155f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-155f, 155f, (float)rng.NextDouble());
                if (Vector2.Distance(new Vector2(x, z), new Vector2(3.5f, -92f)) < 3.2f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-88f, 92f)) < 38f) continue; // skip volcanic caldera interior

                float y = SampleMeshHeight(x, z);
                if (y < 1.60f || y > 9.6f) continue;

                float patch = Mathf.PerlinNoise((x + 50f) * 0.06f, (z + 50f) * 0.06f);
                if (patch < 0.34f && rng.NextDouble() < 0.72) continue;

                float w = Mathf.Lerp(0.75f, 1.50f, (float)rng.NextDouble());
                float h = Mathf.Lerp(0.42f, 0.98f, (float)rng.NextDouble());
                float yaw = (float)rng.NextDouble() * 360f;
                mb.AddGrassClump(new Vector3(x, y - 0.08f, z), w, h, yaw, PbrMatId.GrassField);
                placed++;
            }
            return mb.Build("Mesh_EmberIsle_GrassField", out mats);
        }

        public static Mesh BuildIslandFernFieldMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            var rng = new System.Random(5177);
            int placed = 0;
            for (int i = 0; i < 5200 && placed < 1100; i++)
            {
                float x = Mathf.Lerp(-145f, 145f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-110f, 120f, (float)rng.NextDouble());
                if (Vector2.Distance(new Vector2(x, z), new Vector2(3.5f, -92f)) < 3.6f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-88f, 92f)) < 42f) continue;

                float y = SampleMeshHeight(x, z);
                if (y < 1.85f || y > 9.2f) continue;

                bool nearLagoon = Vector2.Distance(new Vector2(x, z), new Vector2(-102f, -8f)) < 46f;
                float forestNoise = Mathf.Sin(x * 0.075f + 0.7f) * Mathf.Cos(z * 0.068f - 0.4f);
                if (!nearLagoon && forestNoise < -0.15f && rng.NextDouble() < 0.75) continue;

                float rad = Mathf.Lerp(0.68f, 1.32f, (float)rng.NextDouble());
                float h = Mathf.Lerp(0.40f, 0.78f, (float)rng.NextDouble());
                float yaw = (float)rng.NextDouble() * 360f;
                mb.AddFernClump(new Vector3(x, y - 0.06f, z), rad, h, yaw, PbrMatId.FernCard);
                placed++;
            }
            return mb.Build("Mesh_EmberIsle_FernField", out mats);
        }

        public static Mesh BuildIslandScenicPropsMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            var rng = new System.Random(8842);

            // 1. Weathered Coastal Driftwood Logs along 370m shoreline
            int driftwoodCount = 0;
            for (int i = 0; i < 1600 && driftwoodCount < 65; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = Mathf.Lerp(65f, 162f, (float)rng.NextDouble());
                float x = Mathf.Cos(ang) * rad;
                float z = Mathf.Sin(ang) * rad;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, -95f)) < 9.0f) continue;
                float y = SampleMeshHeight(x, z);
                if (y < 0.35f || y > 1.85f) continue;

                float yaw = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                float halfLen = Mathf.Lerp(0.95f, 1.95f, (float)rng.NextDouble());
                Vector3 p0 = new Vector3(x, y, z) - dir * halfLen;
                Vector3 p1 = new Vector3(x, y, z) + dir * (halfLen * 0.35f) + new Vector3(dir.z, 0f, -dir.x) * 0.14f;
                Vector3 p2 = new Vector3(x, y, z) + dir * halfLen;
                p0.y = SampleMeshHeight(p0.x, p0.z) - 0.02f;
                p1.y = SampleMeshHeight(p1.x, p1.z) + 0.01f;
                p2.y = SampleMeshHeight(p2.x, p2.z) - 0.02f;

                float rBase = Mathf.Lerp(0.08f, 0.17f, (float)rng.NextDouble());
                mb.AddSmoothTube(new[] { p0, p1, p2 }, new[] { rBase, rBase * 0.85f, rBase * 0.55f }, 9, PbrMatId.WoodTimber, true, 1.4f);
                driftwoodCount++;
            }

            // 2. Mossy Fallen Forest Deadwood Logs
            int deadwoodCount = 0;
            for (int i = 0; i < 900 && deadwoodCount < 32; i++)
            {
                float x = Mathf.Lerp(-120f, 120f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-75f, 95f, (float)rng.NextDouble());
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-88f, 92f)) < 45f) continue;
                float y = SampleMeshHeight(x, z);
                if (y < 2.2f || y > 8.8f) continue;

                float yaw = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                Vector3 p0 = new Vector3(x, y, z) - dir * 1.45f;
                Vector3 p1 = new Vector3(x, y, z) + dir * 1.45f;
                p0.y = SampleMeshHeight(p0.x, p0.z) + 0.04f;
                p1.y = SampleMeshHeight(p1.x, p1.z) + 0.04f;
                mb.AddSmoothTube(new[] { p0, (p0 + p1) * 0.5f + Vector3.up * 0.02f, p1 }, new[] { 0.21f, 0.18f, 0.14f }, 10, PbrMatId.BarkPine, true, 1.5f);
                deadwoodCount++;
            }

            // 3. Clustered Shoreline Pebbles & Reef Cobbles
            for (int c = 0; c < 110; c++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = Mathf.Lerp(55f, 165f, (float)rng.NextDouble());
                float x = Mathf.Cos(ang) * rad;
                float z = Mathf.Sin(ang) * rad;
                float y = SampleMeshHeight(x, z);
                if (y < -0.5f || y > 2.4f) continue;

                Vector3 sc = new Vector3(
                    Mathf.Lerp(0.18f, 0.58f, (float)rng.NextDouble()),
                    Mathf.Lerp(0.10f, 0.32f, (float)rng.NextDouble()),
                    Mathf.Lerp(0.16f, 0.50f, (float)rng.NextDouble()));
                mb.AddCraggyRock(new Vector3(x, y - sc.y * 0.42f, z), sc, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), c + 200, PbrMatId.StoneFlint);
            }

            return mb.Build("Mesh_EmberIsle_ScenicProps", out mats);
        }

        public static Mesh BuildWoodenJettyMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // 9.5m weathered timber pier extending out over Castaway Cove water
            for (int p = 0; p < 5; p++)
            {
                float z = -p * 2.2f;
                mb.AddSmoothCylinder(new Vector3(-1.15f, -2.4f, z), new Vector3(-1.15f, 0.85f, z), 0.14f, 0.12f, 10, PbrMatId.BarkPine);
                mb.AddSmoothCylinder(new Vector3( 1.15f, -2.4f, z), new Vector3( 1.15f, 0.85f, z), 0.14f, 0.12f, 10, PbrMatId.BarkPine);
            }
            mb.AddUvBox(new Vector3(-1.0f, 0.28f, -4.4f), new Vector3(0.16f, 0.18f, 9.6f), Quaternion.identity, PbrMatId.BarkPine, 0.7f);
            mb.AddUvBox(new Vector3( 1.0f, 0.28f, -4.4f), new Vector3(0.16f, 0.18f, 9.6f), Quaternion.identity, PbrMatId.BarkPine, 0.7f);
            for (int d = 0; d < 18; d++)
            {
                float dz = 0.2f - d * 0.54f;
                mb.AddUvBox(new Vector3(0f, 0.42f, dz), new Vector3(2.48f, 0.08f, 0.44f), Quaternion.Euler(0f, (d % 3 - 1) * 0.6f, 0f), PbrMatId.WoodTimber, 0.8f);
            }
            // Iron mooring bollard at pier tip
            mb.AddSmoothCylinder(new Vector3(0.95f, 0.46f, -8.8f), new Vector3(0.95f, 0.92f, -8.8f), 0.10f, 0.12f, 10, PbrMatId.IronForged);
            return mb.Build("Mesh_Landmark_WoodenJetty", out mats);
        }

        public static Mesh BuildWatchtowerMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // 5.8m Whispering Pines lookout tower: 4 corner posts, cross-bracing, upper deck, slanted access ramp, pitched roof
            float hw = 1.65f;
            Vector3[] corners =
            {
                new Vector3(-hw, -1.2f, -hw), new Vector3(hw, -1.2f, -hw),
                new Vector3(hw, -1.2f, hw), new Vector3(-hw, -1.2f, hw)
            };
            for (int i = 0; i < 4; i++)
            {
                mb.AddSmoothCylinder(corners[i], new Vector3(corners[i].x, 5.8f, corners[i].z), 0.15f, 0.12f, 10, PbrMatId.BarkPine);
            }
            // Mid-height cross beams & upper floor deck at y = 3.4m
            mb.AddUvBox(new Vector3(0f, 3.42f, 0f), new Vector3(3.6f, 0.18f, 3.6f), Quaternion.identity, PbrMatId.WoodTimber, 0.7f);
            // Safety railings
            mb.AddUvBox(new Vector3(0f, 4.35f, hw), new Vector3(3.4f, 0.12f, 0.12f), Quaternion.identity, PbrMatId.BarkPine);
            mb.AddUvBox(new Vector3(-hw, 4.35f, 0f), new Vector3(0.12f, 0.12f, 3.4f), Quaternion.identity, PbrMatId.BarkPine);
            mb.AddUvBox(new Vector3( hw, 4.35f, 0f), new Vector3(0.12f, 0.12f, 3.4f), Quaternion.identity, PbrMatId.BarkPine);
            // Walkable slanted timber ramp anchored down -0.35m for sloped ground
            mb.AddUvBox(new Vector3(0f, 1.52f, -3.36f), new Vector3(1.35f, 0.16f, 5.2f), Quaternion.Euler(-46f, 0f, 0f), PbrMatId.WoodTimber, 0.75f);
            // Pitched timber roof
            mb.AddUvBox(new Vector3(-0.95f, 5.95f, 0f), new Vector3(2.35f, 0.14f, 4.0f), Quaternion.Euler(0f, 0f, 22f), PbrMatId.BarkPine, 0.7f);
            mb.AddUvBox(new Vector3( 0.95f, 5.95f, 0f), new Vector3(2.35f, 0.14f, 4.0f), Quaternion.Euler(0f, 0f, -22f), PbrMatId.BarkPine, 0.7f);
            return mb.Build("Mesh_Landmark_Watchtower", out mats);
        }

        public static Mesh BuildShipwreckHullMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // 13m broken wooden hull tilted in Shipwreck Reef surf
            mb.AddUvBox(new Vector3(0f, 0.4f, 0f), new Vector3(3.8f, 0.35f, 11.5f), Quaternion.identity, PbrMatId.BarkPine, 0.6f);
            // Curved timber hull ribs along port & starboard
            for (int r = -4; r <= 4; r++)
            {
                float z = r * 1.25f;
                float widthFactor = 1f - Mathf.Abs(r) * 0.10f;
                float w = 1.85f * widthFactor;
                mb.AddSmoothTube(new[] { new Vector3(-w * 0.6f, 0.3f, z), new Vector3(-w, 1.15f, z), new Vector3(-w * 0.92f, 2.15f, z) }, new[] { 0.14f, 0.13f, 0.10f }, 8, PbrMatId.BarkPine);
                mb.AddSmoothTube(new[] { new Vector3( w * 0.6f, 0.3f, z), new Vector3( w, 1.15f, z), new Vector3( w * 0.92f, 2.15f, z) }, new[] { 0.14f, 0.13f, 0.10f }, 8, PbrMatId.BarkPine);
            }
            // Side planking walls & half shattered deck
            mb.AddUvBox(new Vector3(-1.75f, 1.25f, 0f), new Vector3(0.22f, 1.7f, 10.2f), Quaternion.Euler(0f, 0f, -10f), PbrMatId.WoodTimber, 0.65f);
            mb.AddUvBox(new Vector3( 1.75f, 1.25f, 0f), new Vector3(0.22f, 1.7f, 10.2f), Quaternion.Euler(0f, 0f, 10f), PbrMatId.WoodTimber, 0.65f);
            mb.AddUvBox(new Vector3(0f, 1.65f, -2.2f), new Vector3(3.3f, 0.18f, 5.8f), Quaternion.identity, PbrMatId.WoodTimber, 0.7f);
            // Snapped main mast + crossyard + iron anchor
            mb.AddSmoothCylinder(new Vector3(0f, 0.5f, 0.6f), new Vector3(0.35f, 7.6f, 1.4f), 0.24f, 0.14f, 12, PbrMatId.BarkPine);
            mb.AddSmoothCylinder(new Vector3(-1.8f, 5.4f, 1.1f), new Vector3(2.2f, 5.1f, 1.2f), 0.10f, 0.08f, 8, PbrMatId.WoodTimber);
            mb.AddUvBox(new Vector3(1.5f, 1.4f, 4.6f), new Vector3(0.22f, 1.25f, 0.22f), Quaternion.Euler(18f, 0f, 25f), PbrMatId.IronForged);
            mb.AddUvBox(new Vector3(1.5f, 0.9f, 4.7f), new Vector3(0.95f, 0.18f, 0.20f), Quaternion.Euler(18f, 0f, 25f), PbrMatId.IronForged);
            return mb.Build("Mesh_Landmark_ShipwreckHull", out mats);
        }

        public static Mesh BuildStoneBridgeArchMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // Arched masonry bridge spanning 10m across Emerald Lagoon inlet
            int steps = 11;
            for (int i = 0; i < steps; i++)
            {
                float t = (i / (float)(steps - 1)) * 2f - 1f; // -1..1
                float z = t * 4.8f;
                float y = (1f - t * t) * 1.65f + 0.15f;
                float pitch = Mathf.Atan(2f * t * 1.65f / 4.8f) * Mathf.Rad2Deg;
                mb.AddUvBox(new Vector3(0f, y, z), new Vector3(2.4f, 0.36f, 1.05f), Quaternion.Euler(pitch, 0f, 0f), PbrMatId.StoneFlint, 0.7f);
                if (i % 2 == 0)
                {
                    mb.AddUvBox(new Vector3(-1.05f, y + 0.45f, z), new Vector3(0.24f, 0.75f, 0.36f), Quaternion.identity, PbrMatId.StoneFlint);
                    mb.AddUvBox(new Vector3( 1.05f, y + 0.45f, z), new Vector3(0.24f, 0.75f, 0.36f), Quaternion.identity, PbrMatId.StoneFlint);
                }
            }
            return mb.Build("Mesh_Landmark_StoneBridge", out mats);
        }

        public static Mesh BuildRadioTowerMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // Signal Cliffs bunker pad (deep -1.0m skirt) + 18m lattice iron radio relay mast
            mb.AddUvBox(new Vector3(0f, -0.15f, 0f), new Vector3(5.2f, 1.7f, 5.2f), Quaternion.identity, PbrMatId.StoneFlint, 0.6f);
            mb.AddUvBox(new Vector3(0f, 1.6f, -1.3f), new Vector3(3.2f, 2.2f, 2.4f), Quaternion.identity, PbrMatId.StoneFlint, 0.65f);
            mb.AddUvBox(new Vector3(0f, 1.6f, -0.05f), new Vector3(1.1f, 1.7f, 0.14f), Quaternion.identity, PbrMatId.IronForged);

            float h = 18.0f;
            float bOff = 1.05f;
            float tOff = 0.24f;
            Vector3[] bot =
            {
                new Vector3(-bOff, 0.7f, -bOff), new Vector3(bOff, 0.7f, -bOff),
                new Vector3(bOff, 0.7f, bOff), new Vector3(-bOff, 0.7f, bOff)
            };
            Vector3[] top =
            {
                new Vector3(-tOff, h, -tOff), new Vector3(tOff, h, -tOff),
                new Vector3(tOff, h, tOff), new Vector3(-tOff, h, tOff)
            };
            for (int i = 0; i < 4; i++)
            {
                mb.AddSmoothCylinder(bot[i], top[i], 0.09f, 0.05f, 8, PbrMatId.IronForged);
            }
            for (int lvl = 1; lvl <= 5; lvl++)
            {
                float frac = lvl / 6f;
                float y = Mathf.Lerp(0.7f, h, frac);
                float off = Mathf.Lerp(bOff, tOff, frac) * 2f;
                mb.AddUvBox(new Vector3(0f, y, off * 0.5f), new Vector3(off, 0.08f, 0.08f), Quaternion.identity, PbrMatId.IronForged);
                mb.AddUvBox(new Vector3(0f, y, -off * 0.5f), new Vector3(off, 0.08f, 0.08f), Quaternion.identity, PbrMatId.IronForged);
                mb.AddUvBox(new Vector3(off * 0.5f, y, 0f), new Vector3(0.08f, 0.08f, off), Quaternion.identity, PbrMatId.IronForged);
                mb.AddUvBox(new Vector3(-off * 0.5f, y, 0f), new Vector3(0.08f, 0.08f, off), Quaternion.identity, PbrMatId.IronForged);
            }
            mb.AddSmoothCylinder(new Vector3(0f, h, 0f), new Vector3(0f, h + 2.8f, 0f), 0.06f, 0.025f, 8, PbrMatId.IronForged);
            mb.AddSmoothSphere(new Vector3(0f, h + 2.85f, 0f), Vector3.one * 0.22f, Quaternion.identity, 6, 10, PbrMatId.StalkerEyeGlow);
            return mb.Build("Mesh_Landmark_RadioTower", out mats);
        }

        public static Mesh BuildCalderaRuinsArchMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // Carved ancient basalt gateway arch (deep -1.0m column bases) with glowing teal conduit runes
            mb.AddUvBox(new Vector3(-1.85f, 1.7f, 0f), new Vector3(0.95f, 5.4f, 0.95f), Quaternion.identity, PbrMatId.StoneFlint, 0.7f);
            mb.AddUvBox(new Vector3( 1.85f, 1.7f, 0f), new Vector3(0.95f, 5.4f, 0.95f), Quaternion.identity, PbrMatId.StoneFlint, 0.7f);
            mb.AddUvBox(new Vector3(0f, 4.75f, 0f), new Vector3(5.2f, 0.95f, 1.15f), Quaternion.identity, PbrMatId.StoneFlint, 0.65f);
            mb.AddUvBox(new Vector3(-1.85f, 2.4f, 0.48f), new Vector3(0.18f, 2.6f, 0.08f), Quaternion.identity, PbrMatId.CrystalConduit);
            mb.AddUvBox(new Vector3( 1.85f, 2.4f, 0.48f), new Vector3(0.18f, 2.6f, 0.08f), Quaternion.identity, PbrMatId.CrystalConduit);
            mb.AddUvBox(new Vector3(0f, 4.75f, 0.58f), new Vector3(2.2f, 0.22f, 0.08f), Quaternion.identity, PbrMatId.CrystalConduit);
            return mb.Build("Mesh_Landmark_CalderaArch", out mats);
        }

        public static Mesh BuildLootCrateMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddUvBox(new Vector3(0f, 0.34f, 0f), new Vector3(1.15f, 0.68f, 0.80f), Quaternion.identity, PbrMatId.WoodTimber, 0.9f);
            mb.AddUvBox(new Vector3(-0.56f, 0.34f, 0f), new Vector3(0.08f, 0.70f, 0.84f), Quaternion.identity, PbrMatId.IronForged);
            mb.AddUvBox(new Vector3( 0.56f, 0.34f, 0f), new Vector3(0.08f, 0.70f, 0.84f), Quaternion.identity, PbrMatId.IronForged);
            mb.AddUvBox(new Vector3(0f, 0.42f, 0.41f), new Vector3(0.22f, 0.16f, 0.06f), Quaternion.identity, PbrMatId.IronForged);
            return mb.Build("Mesh_Prop_LootCrate", out mats);
        }

        public static Mesh BuildAncientBrazierMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.45f, 0f), new Vector3(0f, 0.95f, 0f), 0.62f, 0.42f, 10, PbrMatId.StoneFlint);
            mb.AddSmoothCylinder(new Vector3(0f, 0.95f, 0f), new Vector3(0f, 1.38f, 0f), 0.44f, 0.68f, 10, PbrMatId.IronForged);
            mb.AddSmoothSphere(new Vector3(0f, 1.32f, 0f), new Vector3(0.46f, 0.14f, 0.46f), Quaternion.identity, 5, 10, PbrMatId.EmberGlow, 7, 0.15f);
            return mb.Build("Mesh_Prop_AncientBrazier", out mats);
        }

        public static Mesh BuildDeathPouchMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // Rounded survivor leather satchel with flap, strap & iron buckle
            mb.AddSmoothSphere(new Vector3(0f, 0.16f, 0f), new Vector3(0.28f, 0.18f, 0.22f), Quaternion.identity, 7, 12, PbrMatId.LeatherFabric, 19, 0.12f);
            mb.AddUvBox(new Vector3(0f, 0.24f, 0.04f), new Vector3(0.42f, 0.10f, 0.34f), Quaternion.Euler(8f, 0f, 0f), PbrMatId.LeatherFabric);
            mb.AddUvBox(new Vector3(0f, 0.20f, 0.21f), new Vector3(0.10f, 0.11f, 0.05f), Quaternion.identity, PbrMatId.IronForged);
            mb.AddSmoothCylinder(new Vector3(-0.14f, 0.28f, -0.06f), new Vector3(0.14f, 0.28f, -0.06f), 0.045f, 0.045f, 10, PbrMatId.WoodTimber);
            return mb.Build("Mesh_DeathPouch", out mats);
        }

        public static Mesh BuildFirstPersonArmsMesh(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            // Right forearm: ClothTunic sleeve (syncs outfit tint) + rolled cuff + LeatherFabric strap + crisp sculpted SkinHuman hand
            mb.AddSmoothTube(
                new[] { new Vector3(0.21f, -0.32f, -0.46f), new Vector3(0.095f, -0.165f, -0.235f) },
                new[] { 0.076f, 0.059f }, 16, PbrMatId.ClothTunic);
            mb.AddSmoothCylinder(new Vector3(0.102f, -0.175f, -0.245f), new Vector3(0.070f, -0.130f, -0.188f), 0.064f, 0.058f, 16, PbrMatId.ClothTunic);
            mb.AddSmoothTube(
                new[] { new Vector3(0.075f, -0.135f, -0.195f), new Vector3(0.036f, -0.082f, -0.105f), new Vector3(0.014f, -0.048f, -0.045f) },
                new[] { 0.048f, 0.044f, 0.041f }, 16, PbrMatId.SkinHuman);
            // Wrist leather brace (uses outfit leather palette)
            mb.AddSmoothCylinder(new Vector3(0.042f, -0.090f, -0.118f), new Vector3(0.022f, -0.060f, -0.068f), 0.047f, 0.044f, 16, PbrMatId.LeatherFabric);
            // Sculpted palm + knuckle ridge + 4 articulated fingers + opposable thumb wrapping grip socket (0,0,0)
            mb.AddSmoothSphere(new Vector3(0.008f, -0.028f, 0.004f), new Vector3(0.044f, 0.042f, 0.054f), Quaternion.identity, 8, 14, PbrMatId.SkinHuman);
            mb.AddSmoothCylinder(new Vector3(0.020f, 0.018f, 0.020f), new Vector3(0.020f, -0.036f, 0.020f), 0.015f, 0.015f, 10, PbrMatId.SkinHuman);
            for (int f = 0; f < 4; f++)
            {
                float fy = 0.014f - f * 0.016f;
                mb.AddSmoothTube(
                    new[] { new Vector3(0.024f, fy, 0.018f), new Vector3(0.023f, fy + 0.006f, 0.046f), new Vector3(-0.006f, fy + 0.002f, 0.036f) },
                    new[] { 0.0118f, 0.0098f, 0.0076f }, 9, PbrMatId.SkinHuman);
            }
            mb.AddSmoothTube(
                new[] { new Vector3(-0.022f, -0.010f, -0.010f), new Vector3(-0.033f, 0.020f, 0.023f), new Vector3(-0.010f, 0.030f, 0.039f) },
                new[] { 0.0132f, 0.0112f, 0.0086f }, 10, PbrMatId.SkinHuman);

            // Left support forearm with ClothTunic sleeve
            mb.AddSmoothTube(
                new[] { new Vector3(-0.68f, -0.34f, -0.42f), new Vector3(-0.56f, -0.20f, -0.18f) },
                new[] { 0.070f, 0.056f }, 14, PbrMatId.ClothTunic);
            mb.AddSmoothCylinder(new Vector3(-0.58f, -0.22f, -0.21f), new Vector3(-0.545f, -0.185f, -0.16f), 0.059f, 0.054f, 14, PbrMatId.ClothTunic);
            mb.AddSmoothTube(
                new[] { new Vector3(-0.55f, -0.19f, -0.17f), new Vector3(-0.46f, -0.11f, -0.02f) },
                new[] { 0.048f, 0.042f }, 14, PbrMatId.SkinHuman);

            return mb.Build("Mesh_FirstPerson_Arms", out mats);
        }

        public static float SampleIslandHeight(float x, float z) => IslandTopology.SampleHeight(x, z);

        public static Mesh BuildIslandTerrainMesh(float halfSize = IslandTopology.TerrainHalfSize, int res = 220)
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

        public static Mesh BuildOceanMesh(float innerRadius = 215f, float outerRadius = 760f, int gridRes = 136)
        {
            int stride = gridRes + 1;
            Vector3[] verts = new Vector3[stride * stride];
            Vector3[] norms = new Vector3[stride * stride];
            Vector2[] uvs = new Vector2[stride * stride];
            int[] tris = new int[gridRes * gridRes * 6];

            float MapCoord(float u)
            {
                float s = u * 2f - 1f; // -1..1
                float a = Mathf.Abs(s);
                float curved = a * innerRadius + (a * a * a) * (outerRadius - innerRadius);
                return Mathf.Sign(s) * curved;
            }

            for (int gz = 0; gz <= gridRes; gz++)
            {
                float vz = gz / (float)gridRes;
                float z = MapCoord(vz);
                for (int gx = 0; gx <= gridRes; gx++)
                {
                    float vx = gx / (float)gridRes;
                    float x = MapCoord(vx);
                    int idx = gz * stride + gx;
                    verts[idx] = new Vector3(x, 0f, z);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(vx, vz);
                }
            }

            int t = 0;
            for (int gz = 0; gz < gridRes; gz++)
            {
                for (int gx = 0; gx < gridRes; gx++)
                {
                    int i00 = gz * stride + gx;
                    int i10 = i00 + 1;
                    int i01 = i00 + stride;
                    int i11 = i01 + 1;

                    tris[t++] = i00; tris[t++] = i01; tris[t++] = i11;
                    tris[t++] = i00; tris[t++] = i11; tris[t++] = i10;
                }
            }

            var mesh = new Mesh { name = "Mesh_EmberIsle_Ocean" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
