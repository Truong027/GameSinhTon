using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Editor
{
    public static class ProceduralArchetypeMeshBuilder
    {
        public static Mesh BuildBatch1Mesh(ItemMeshShape shape, out PbrMatId[] mats)
        {
            switch (shape)
            {
                // 1. Woods & Forest Byproducts
                case ItemMeshShape.OakLog:
                    return BuildLog(shape.ToString(), PbrMatId.BarkPine, PbrMatId.WoodTimber, 0.125f, 0.50f, out mats);
                case ItemMeshShape.BirchLog:
                case ItemMeshShape.CedarLog:
                    return BuildLog(shape.ToString(), PbrMatId.WoodNeutral, PbrMatId.WoodNeutral, 0.11f, 0.48f, out mats);
                case ItemMeshShape.Driftwood:
                    return BuildDriftwood(out mats);
                case ItemMeshShape.Charcoal:
                    return BuildCharcoal(out mats);
                case ItemMeshShape.TreeResin:
                    return BuildResin(out mats);
                case ItemMeshShape.WoodPlank:
                    return BuildPlank(shape.ToString(), PbrMatId.WoodTimber, 0.52f, out mats);
                case ItemMeshShape.HardwoodPlank:
                    return BuildPlank(shape.ToString(), PbrMatId.WoodNeutral, 0.56f, out mats);

                // 2. Stones, Minerals & Gems
                case ItemMeshShape.Cobblestone:
                    return BuildStoneBlock(shape.ToString(), PbrMatId.StoneFlint, 101, 0.18f, out mats);
                case ItemMeshShape.Limestone:
                case ItemMeshShape.Clay:
                case ItemMeshShape.SandPile:
                    return BuildStoneBlock(shape.ToString(), PbrMatId.StoneNeutral, (int)shape * 17, 0.17f, out mats);
                case ItemMeshShape.Granite:
                    return BuildStoneBlock(shape.ToString(), PbrMatId.StoneNeutral, 203, 0.21f, out mats);
                case ItemMeshShape.Basalt:
                    return BuildColumnStone(shape.ToString(), PbrMatId.StoneFlint, out mats);
                case ItemMeshShape.Obsidian:
                    return BuildObsidianChunk(out mats);
                case ItemMeshShape.Coal:
                    return BuildStoneBlock(shape.ToString(), PbrMatId.MeatBurnt, 307, 0.16f, out mats);
                case ItemMeshShape.CopperOre:
                    return BuildOreCluster(shape.ToString(), PbrMatId.StoneFlint, PbrMatId.MetalCopper, 401, out mats);
                case ItemMeshShape.SilverOre:
                    return BuildOreCluster(shape.ToString(), PbrMatId.StoneFlint, PbrMatId.MetalSilver, 403, out mats);
                case ItemMeshShape.GoldOre:
                    return BuildOreCluster(shape.ToString(), PbrMatId.StoneFlint, PbrMatId.MetalGold, 407, out mats);
                case ItemMeshShape.Sulfur:
                case ItemMeshShape.SaltCrystal:
                case ItemMeshShape.Quartz:
                case ItemMeshShape.EmeraldGem:
                case ItemMeshShape.RubyGem:
                    return BuildGemCluster(shape.ToString(), PbrMatId.CrystalGem, (int)shape, out mats);

                // 3. Ingots & Fasteners
                case ItemMeshShape.CopperIngot:
                    return BuildIngot(shape.ToString(), PbrMatId.MetalCopper, out mats);
                case ItemMeshShape.BronzeIngot:
                    return BuildIngot(shape.ToString(), PbrMatId.MetalBronze, out mats);
                case ItemMeshShape.SteelIngot:
                    return BuildIngot(shape.ToString(), PbrMatId.MetalSteel, out mats);
                case ItemMeshShape.SilverIngot:
                    return BuildIngot(shape.ToString(), PbrMatId.MetalSilver, out mats);
                case ItemMeshShape.GoldIngot:
                    return BuildIngot(shape.ToString(), PbrMatId.MetalGold, out mats);
                case ItemMeshShape.IronNails:
                    return BuildNails(out mats);

                // 4. Tiered Axes & Pickaxes
                case ItemMeshShape.CopperAxe:
                    return BuildTieredAxe(shape.ToString(), PbrMatId.MetalCopper, out mats);
                case ItemMeshShape.IronAxe:
                    return BuildTieredAxe(shape.ToString(), PbrMatId.IronForged, out mats);
                case ItemMeshShape.SteelAxe:
                    return BuildTieredAxe(shape.ToString(), PbrMatId.MetalSteel, out mats);
                case ItemMeshShape.CopperPickaxe:
                    return BuildTieredPickaxe(shape.ToString(), PbrMatId.MetalCopper, out mats);
                case ItemMeshShape.IronPickaxe:
                    return BuildTieredPickaxe(shape.ToString(), PbrMatId.IronForged, out mats);
                case ItemMeshShape.SteelPickaxe:
                    return BuildTieredPickaxe(shape.ToString(), PbrMatId.MetalSteel, out mats);

                // 5. Knives, Swords & Spears
                case ItemMeshShape.FlintKnife:
                    return BuildBlade(shape.ToString(), PbrMatId.StoneFlint, 0.24f, 0.042f, false, out mats);
                case ItemMeshShape.CopperSword:
                    return BuildBlade(shape.ToString(), PbrMatId.MetalCopper, 0.46f, 0.055f, true, out mats);
                case ItemMeshShape.IronSword:
                    return BuildBlade(shape.ToString(), PbrMatId.IronForged, 0.50f, 0.058f, true, out mats);
                case ItemMeshShape.SteelMachete:
                    return BuildBlade(shape.ToString(), PbrMatId.MetalSteel, 0.44f, 0.070f, false, out mats);
                case ItemMeshShape.WoodSpear:
                    return BuildSpear(shape.ToString(), PbrMatId.WoodTimber, out mats);
                case ItemMeshShape.IronSpear:
                    return BuildSpear(shape.ToString(), PbrMatId.IronForged, out mats);
                case ItemMeshShape.ObsidianSpear:
                    return BuildSpear(shape.ToString(), PbrMatId.ObsidianGlass, out mats);

                // 6. Utility Tools, Composite Bow & Arrows
                case ItemMeshShape.CopperHoe:
                    return BuildHoe(out mats);
                case ItemMeshShape.IronShovel:
                    return BuildShovel(out mats);
                case ItemMeshShape.RepairHammer:
                    return BuildHammer(out mats);
                case ItemMeshShape.CompositeBow:
                    return BuildCompositeBow(out mats);
                case ItemMeshShape.IronArrow:
                    return BuildArrow(shape.ToString(), PbrMatId.IronForged, PbrMatId.LeatherFabric, out mats);
                case ItemMeshShape.SteelArrow:
                    return BuildArrow(shape.ToString(), PbrMatId.MetalSteel, PbrMatId.PaperParchment, out mats);
                case ItemMeshShape.FireArrow:
                    return BuildArrow(shape.ToString(), PbrMatId.EmberGlow, PbrMatId.MetalCopper, out mats);

                default:
                    return BuildStoneBlock(shape.ToString(), PbrMatId.StoneFlint, 99, 0.16f, out mats);
            }
        }

        private static Mesh BuildLog(string name, PbrMatId barkMat, PbrMatId coreMat, float r, float len, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(-len * 0.5f, 0f, 0f), new Vector3(len * 0.5f, 0f, 0f), r, r * 0.94f, 14, barkMat);
            mb.AddSmoothCylinder(new Vector3(-len * 0.51f, 0f, 0f), new Vector3(len * 0.51f, 0f, 0f), r * 0.78f, r * 0.74f, 12, coreMat);
            mb.AddSmoothCylinder(new Vector3(0.04f, r * 0.6f, 0f), new Vector3(0.16f, r * 1.35f, 0.03f), r * 0.34f, r * 0.18f, 8, barkMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildDriftwood(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothTube(
                new[] { new Vector3(-0.24f, -0.02f, 0f), new Vector3(0f, 0.04f, 0.02f), new Vector3(0.24f, 0.01f, -0.03f) },
                new[] { 0.055f, 0.048f, 0.028f }, 10, PbrMatId.WoodNeutral);
            mb.AddSmoothTube(
                new[] { new Vector3(-0.02f, 0.03f, 0.02f), new Vector3(0.12f, 0.11f, 0.08f) },
                new[] { 0.032f, 0.016f }, 8, PbrMatId.WoodNeutral);
            return mb.Build("Mesh_Item_Driftwood", out mats);
        }

        private static Mesh BuildCharcoal(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddBeveledBox(new Vector3(-0.05f, 0f, 0f), new Vector3(0.14f, 0.08f, 0.09f), Quaternion.Euler(8f, 16f, 0f), PbrMatId.MeatBurnt);
            mb.AddBeveledBox(new Vector3(0.06f, 0.03f, 0.03f), new Vector3(0.12f, 0.07f, 0.08f), Quaternion.Euler(-12f, -20f, 14f), PbrMatId.MeatBurnt);
            mb.AddBeveledBox(new Vector3(0.0f, 0.06f, -0.02f), new Vector3(0.10f, 0.06f, 0.07f), Quaternion.Euler(18f, 40f, -10f), PbrMatId.EmberGlow);
            return mb.Build("Mesh_Item_Charcoal", out mats);
        }

        private static Mesh BuildResin(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddFacetedCrystal(Vector3.zero, 0.075f, 0.18f, Quaternion.Euler(12f, 0f, 8f), 7, PbrMatId.CrystalGem);
            mb.AddSmoothSphere(new Vector3(0.035f, -0.04f, 0.03f), new Vector3(0.045f, 0.045f, 0.045f), Quaternion.identity, 6, 10, PbrMatId.CrystalGem);
            return mb.Build("Mesh_Item_TreeResin", out mats);
        }

        private static Mesh BuildPlank(string name, PbrMatId woodMat, float len, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddBeveledBox(new Vector3(0f, -0.025f, 0f), new Vector3(len, 0.042f, 0.16f), Quaternion.identity, woodMat);
            mb.AddBeveledBox(new Vector3(0.02f, 0.022f, 0.01f), new Vector3(len * 0.92f, 0.038f, 0.15f), Quaternion.Euler(0f, 5f, 0f), woodMat);
            mb.AddBeveledBox(new Vector3(-len * 0.3f, 0f, 0f), new Vector3(0.035f, 0.095f, 0.175f), Quaternion.identity, PbrMatId.LeatherFabric);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildStoneBlock(string name, PbrMatId mat, int seed, float size, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddCraggyRock(Vector3.zero, new Vector3(size, size * 0.72f, size * 0.88f), Quaternion.Euler(0f, seed * 17f, 0f), seed, mat);
            mb.AddCraggyRock(new Vector3(size * 0.45f, -size * 0.18f, size * 0.32f), new Vector3(size * 0.52f, size * 0.42f, size * 0.48f), Quaternion.Euler(14f, seed * 29f, 0f), seed + 5, mat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildColumnStone(string name, PbrMatId mat, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddFacetedCrystal(Vector3.zero, 0.11f, 0.28f, Quaternion.Euler(6f, 15f, 0f), 6, mat);
            mb.AddFacetedCrystal(new Vector3(0.07f, -0.04f, 0.04f), 0.07f, 0.18f, Quaternion.Euler(-12f, 40f, -15f), 6, mat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildObsidianChunk(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddFacetedCrystal(Vector3.zero, 0.105f, 0.26f, Quaternion.Euler(10f, 0f, -8f), 6, PbrMatId.ObsidianGlass);
            mb.AddFacetedCrystal(new Vector3(-0.06f, -0.02f, 0.05f), 0.065f, 0.19f, Quaternion.Euler(-18f, 35f, 22f), 5, PbrMatId.ObsidianGlass);
            mb.AddFacetedCrystal(new Vector3(0.06f, -0.03f, -0.04f), 0.060f, 0.16f, Quaternion.Euler(16f, -40f, -18f), 5, PbrMatId.CrystalConduit);
            return mb.Build("Mesh_Item_Obsidian", out mats);
        }

        private static Mesh BuildOreCluster(string name, PbrMatId rockMat, PbrMatId veinMat, int seed, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddCraggyRock(Vector3.zero, new Vector3(0.145f, 0.115f, 0.140f), Quaternion.identity, seed, rockMat);
            mb.AddFacetedCrystal(new Vector3(0.085f, 0.065f, 0.075f), 0.058f, 0.155f, Quaternion.Euler(32f, 18f, -24f), 6, veinMat);
            mb.AddFacetedCrystal(new Vector3(-0.080f, 0.075f, 0.045f), 0.052f, 0.140f, Quaternion.Euler(-22f, 45f, 24f), 6, veinMat);
            mb.AddFacetedCrystal(new Vector3(0.015f, 0.080f, -0.075f), 0.048f, 0.135f, Quaternion.Euler(-35f, -15f, -12f), 5, veinMat);
            mb.AddBeveledBox(new Vector3(0.02f, -0.01f, 0.105f), new Vector3(0.085f, 0.065f, 0.065f), Quaternion.Euler(15f, 30f, 0f), veinMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildGemCluster(string name, PbrMatId crystalMat, int seed, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddFacetedCrystal(Vector3.zero, 0.075f, 0.24f, Quaternion.Euler(6f, seed * 11f, -5f), 6, crystalMat);
            mb.AddFacetedCrystal(new Vector3(0.065f, -0.03f, 0.03f), 0.050f, 0.16f, Quaternion.Euler(-18f, 25f, -24f), 6, crystalMat);
            mb.AddFacetedCrystal(new Vector3(-0.055f, -0.04f, -0.03f), 0.045f, 0.14f, Quaternion.Euler(15f, -30f, 26f), 5, crystalMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildIngot(string name, PbrMatId metalMat, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddBeveledBox(Vector3.zero, new Vector3(0.26f, 0.085f, 0.12f), Quaternion.identity, metalMat);
            mb.AddBeveledBox(new Vector3(0f, 0.038f, 0f), new Vector3(0.18f, 0.025f, 0.075f), Quaternion.identity, metalMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildNails(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.034f;
                float z = ((i % 2) - 0.5f) * 0.04f;
                Quaternion rot = Quaternion.Euler(8f * (i - 2), 18f * i, 6f);
                Vector3 basePos = new Vector3(x, -0.06f, z);
                mb.AddSmoothCylinder(basePos, basePos + rot * new Vector3(0f, 0.15f, 0f), 0.008f, 0.011f, 8, PbrMatId.IronForged);
                mb.AddSmoothCylinder(basePos + rot * new Vector3(0f, 0.148f, 0f), basePos + rot * new Vector3(0f, 0.162f, 0f), 0.022f, 0.022f, 10, PbrMatId.IronForged);
            }
            return mb.Build("Mesh_Item_IronNails", out mats);
        }

        private static Mesh BuildTieredAxe(string name, PbrMatId headMat, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothTube(
                new[] { new Vector3(0f, -0.24f, 0f), new Vector3(0f, 0.05f, 0.015f), new Vector3(0f, 0.36f, -0.01f) },
                new[] { 0.024f, 0.021f, 0.023f }, 12, PbrMatId.WoodTimber);
            mb.AddSmoothCylinder(new Vector3(0f, -0.22f, 0f), new Vector3(0f, -0.08f, 0.006f), 0.027f, 0.026f, 12, PbrMatId.LeatherFabric);
            mb.AddBeveledBox(new Vector3(0f, 0.31f, -0.01f), new Vector3(0.065f, 0.092f, 0.075f), Quaternion.identity, headMat);
            mb.AddBeveledBlade(new Vector3(0f, 0.31f, 0.095f), Quaternion.identity, 0.15f, 0.09f, 0.145f, 0.036f, 0.004f, headMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildTieredPickaxe(string name, PbrMatId headMat, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothTube(
                new[] { new Vector3(0f, -0.24f, 0f), new Vector3(0f, 0.10f, 0f), new Vector3(0f, 0.38f, 0f) },
                new[] { 0.024f, 0.022f, 0.025f }, 12, PbrMatId.WoodTimber);
            mb.AddSmoothCylinder(new Vector3(0f, -0.22f, 0f), new Vector3(0f, -0.08f, 0f), 0.027f, 0.026f, 12, PbrMatId.LeatherFabric);
            mb.AddBeveledBox(new Vector3(0f, 0.34f, 0f), new Vector3(0.068f, 0.068f, 0.085f), Quaternion.identity, headMat);
            mb.AddSmoothTube(
                new[] { new Vector3(0f, 0.31f, -0.22f), new Vector3(0f, 0.35f, 0f), new Vector3(0f, 0.31f, 0.22f) },
                new[] { 0.007f, 0.030f, 0.007f }, 10, headMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildBlade(string name, PbrMatId bladeMat, float len, float width, bool crossguard, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.14f, 0f), new Vector3(0f, 0.0f, 0f), 0.022f, 0.020f, 10, PbrMatId.LeatherFabric);
            mb.AddSmoothSphere(new Vector3(0f, -0.155f, 0f), new Vector3(0.030f, 0.024f, 0.030f), Quaternion.identity, 6, 10, bladeMat);
            if (crossguard)
            {
                mb.AddBeveledBox(new Vector3(0f, 0.015f, 0f), new Vector3(0.16f, 0.026f, 0.036f), Quaternion.identity, PbrMatId.MetalBronze);
            }
            mb.AddBeveledBlade(new Vector3(0f, 0.03f + len * 0.5f, 0f), Quaternion.Euler(0f, 90f, 90f), len, width, width * 0.32f, 0.018f, 0.003f, bladeMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildSpear(string name, PbrMatId tipMat, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothTube(
                new[] { new Vector3(0f, -0.45f, 0f), new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0.55f, 0f) },
                new[] { 0.020f, 0.022f, 0.019f }, 12, PbrMatId.WoodTimber);
            mb.AddSmoothCylinder(new Vector3(0f, 0.48f, 0f), new Vector3(0f, 0.56f, 0f), 0.026f, 0.025f, 12, PbrMatId.LeatherFabric);
            mb.AddFacetedCrystal(new Vector3(0f, 0.67f, 0f), 0.036f, 0.24f, Quaternion.identity, 6, tipMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildHoe(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.26f, 0f), new Vector3(0f, 0.38f, 0f), 0.022f, 0.022f, 12, PbrMatId.WoodTimber);
            mb.AddBeveledBox(new Vector3(0f, 0.36f, 0.06f), new Vector3(0.095f, 0.032f, 0.16f), Quaternion.Euler(22f, 0f, 0f), PbrMatId.MetalCopper);
            return mb.Build("Mesh_Item_CopperHoe", out mats);
        }

        private static Mesh BuildShovel(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.18f, 0f), new Vector3(0f, 0.36f, 0f), 0.022f, 0.022f, 12, PbrMatId.WoodTimber);
            mb.AddBeveledBox(new Vector3(0f, 0.38f, 0f), new Vector3(0.11f, 0.025f, 0.028f), Quaternion.identity, PbrMatId.LeatherFabric);
            mb.AddBeveledBox(new Vector3(0f, -0.28f, 0f), new Vector3(0.16f, 0.21f, 0.022f), Quaternion.Euler(8f, 0f, 0f), PbrMatId.IronForged);
            return mb.Build("Mesh_Item_IronShovel", out mats);
        }

        private static Mesh BuildHammer(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.20f, 0f), new Vector3(0f, 0.26f, 0f), 0.023f, 0.024f, 12, PbrMatId.WoodTimber);
            mb.AddSmoothCylinder(new Vector3(0f, -0.18f, 0f), new Vector3(0f, -0.05f, 0f), 0.027f, 0.026f, 12, PbrMatId.LeatherFabric);
            mb.AddBeveledBox(new Vector3(0f, 0.24f, 0f), new Vector3(0.088f, 0.088f, 0.195f), Quaternion.identity, PbrMatId.MetalSteel);
            return mb.Build("Mesh_Item_RepairHammer", out mats);
        }

        private static Mesh BuildCompositeBow(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothTube(
                new[]
                {
                    new Vector3(0f, -0.44f, -0.08f),
                    new Vector3(0f, -0.24f, 0.06f),
                    new Vector3(0f, 0f, 0.10f),
                    new Vector3(0f, 0.24f, 0.06f),
                    new Vector3(0f, 0.44f, -0.08f)
                },
                new[] { 0.015f, 0.022f, 0.026f, 0.022f, 0.015f }, 12, PbrMatId.MetalSteel);
            mb.AddSmoothCylinder(new Vector3(0f, -0.08f, 0.10f), new Vector3(0f, 0.08f, 0.10f), 0.028f, 0.028f, 12, PbrMatId.LeatherFabric);
            mb.AddSmoothCylinder(new Vector3(0f, -0.43f, -0.08f), new Vector3(0f, 0.43f, -0.08f), 0.004f, 0.004f, 6, PbrMatId.PaperParchment);
            return mb.Build("Mesh_Item_CompositeBow", out mats);
        }

        private static Mesh BuildArrow(string name, PbrMatId tipMat, PbrMatId fletchMat, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.26f, 0f), new Vector3(0f, 0.22f, 0f), 0.008f, 0.008f, 8, PbrMatId.WoodTimber);
            mb.AddFacetedCrystal(new Vector3(0f, 0.26f, 0f), 0.022f, 0.095f, Quaternion.identity, 4, tipMat);
            mb.AddBeveledBox(new Vector3(0f, -0.21f, 0.018f), new Vector3(0.004f, 0.09f, 0.032f), Quaternion.identity, fletchMat);
            mb.AddBeveledBox(new Vector3(0f, -0.21f, -0.018f), new Vector3(0.004f, 0.09f, 0.032f), Quaternion.identity, fletchMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }
    }
}
