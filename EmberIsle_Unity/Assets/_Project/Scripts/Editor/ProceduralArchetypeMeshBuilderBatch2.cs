using System;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Editor
{
    public static class ProceduralArchetypeMeshBuilderBatch2
    {
        public static Mesh BuildBatch2Mesh(ItemMeshShape shape, out PbrMatId[] mats)
        {
            switch (shape)
            {
                // A. Seed Packets (12)
                case ItemMeshShape.TurnipSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProducePurple, PbrMatId.LeafFresh, out mats);
                case ItemMeshShape.CarrotSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProduceOrange, PbrMatId.LeafFresh, out mats);
                case ItemMeshShape.PotatoSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProduceBrown, PbrMatId.LeafFresh, out mats);
                case ItemMeshShape.TomatoSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProduceRed, PbrMatId.LeafFresh, out mats);
                case ItemMeshShape.CornSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProduceYellow, PbrMatId.LeafFresh, out mats);
                case ItemMeshShape.WheatSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.LeafWheat, PbrMatId.LeafWheat, out mats);
                case ItemMeshShape.CabbageSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProduceGreen, PbrMatId.LeafDeep, out mats);
                case ItemMeshShape.PumpkinSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProduceOrange, PbrMatId.BarkPine, out mats);
                case ItemMeshShape.StrawberrySeed: return BuildSeedPacket(shape.ToString(), PbrMatId.PetalRed, PbrMatId.LeafFresh, out mats);
                case ItemMeshShape.OnionSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProduceCopper, PbrMatId.LeafFresh, out mats);
                case ItemMeshShape.GarlicSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProduceCream, PbrMatId.LeafSage, out mats);
                case ItemMeshShape.ChiliPepperSeed: return BuildSeedPacket(shape.ToString(), PbrMatId.ProduceRed, PbrMatId.LeafDeep, out mats);

                // B. Farmable Crops (12)
                case ItemMeshShape.Turnip: return BuildTurnip(out mats);
                case ItemMeshShape.Carrot: return BuildCarrot(out mats);
                case ItemMeshShape.Potato: return BuildPotato(out mats);
                case ItemMeshShape.Tomato: return BuildTomatoCluster(out mats);
                case ItemMeshShape.Corn: return BuildCornCob(false, out mats);
                case ItemMeshShape.Wheat: return BuildWheatSheaf(out mats);
                case ItemMeshShape.Cabbage: return BuildCabbage(out mats);
                case ItemMeshShape.Pumpkin: return BuildPumpkin(out mats);
                case ItemMeshShape.Strawberry: return BuildStrawberryCluster(out mats);
                case ItemMeshShape.Onion: return BuildOnion(out mats);
                case ItemMeshShape.Garlic: return BuildGarlic(out mats);
                case ItemMeshShape.ChiliPepper: return BuildChiliPair(out mats);

                // C. Orchard Fruits & Nuts (8)
                case ItemMeshShape.RedApple: return BuildRedApple(out mats);
                case ItemMeshShape.GreenPear: return BuildGreenPear(out mats);
                case ItemMeshShape.IslandPeach: return BuildIslandPeach(out mats);
                case ItemMeshShape.GoldenLemon: return BuildGoldenLemon(out mats);
                case ItemMeshShape.WildOrange: return BuildWildOrange(out mats);
                case ItemMeshShape.Coconut: return BuildCoconut(out mats);
                case ItemMeshShape.IslandBanana: return BuildIslandBanana(out mats);
                case ItemMeshShape.WildAcorn: return BuildWildAcorn(out mats);

                // D. Flowers (6)
                case ItemMeshShape.Sunflower: return BuildSunflower(out mats);
                case ItemMeshShape.WildLavender: return BuildWildLavender(out mats);
                case ItemMeshShape.CrimsonRose: return BuildCrimsonRose(out mats);
                case ItemMeshShape.CoastalDaisy: return BuildCoastalDaisy(out mats);
                case ItemMeshShape.GoldenMarigold: return BuildGoldenMarigold(out mats);
                case ItemMeshShape.NightLotus: return BuildNightLotus(out mats);

                // E. Herbs & Honeycomb (6)
                case ItemMeshShape.WildMint: return BuildWildMint(out mats);
                case ItemMeshShape.Chamomile: return BuildChamomile(out mats);
                case ItemMeshShape.AloeVera: return BuildAloeVera(out mats);
                case ItemMeshShape.SilverSage: return BuildSilverSage(out mats);
                case ItemMeshShape.GingerRoot: return BuildGingerRoot(out mats);
                case ItemMeshShape.WildHoneycomb: return BuildHoneycomb(out mats);

                // F. Processed Foods, Tea & Salve (6)
                case ItemMeshShape.WheatFlour: return BuildWheatFlour(out mats);
                case ItemMeshShape.BakedPotato: return BuildBakedPotato(out mats);
                case ItemMeshShape.RoastedCorn: return BuildCornCob(true, out mats);
                case ItemMeshShape.PumpkinSoup: return BuildPumpkinSoup(out mats);
                case ItemMeshShape.ChamomileTea: return BuildChamomileTea(out mats);
                case ItemMeshShape.AloeSalve: return BuildAloeSalve(out mats);

                default:
                    throw new ArgumentOutOfRangeException(nameof(shape), shape, "Unsupported Batch 2 ItemMeshShape.");
            }
        }

        private static Mesh BuildSeedPacket(string name, PbrMatId sealMat, PbrMatId accentMat, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddBeveledBox(Vector3.zero, new Vector3(0.15f, 0.21f, 0.036f), Quaternion.Euler(4f, 0f, 0f), PbrMatId.PaperParchment, 1.2f);
            mb.AddBeveledBox(new Vector3(0f, 0.105f, 0.004f), new Vector3(0.16f, 0.022f, 0.044f), Quaternion.identity, PbrMatId.LeatherFabric);
            mb.AddSmoothCylinder(new Vector3(0f, -0.015f, 0.014f), new Vector3(0f, -0.015f, 0.028f), 0.032f, 0.028f, 12, sealMat);
            mb.AddSmoothCylinder(new Vector3(0f, 0.055f, 0.015f), new Vector3(0f, 0.055f, 0.026f), 0.016f, 0.014f, 10, accentMat);
            mb.AddBeveledBlade(new Vector3(-0.022f, 0.04f, 0.022f), Quaternion.Euler(0f, 0f, 35f), 0.055f, 0.016f, 0.004f, 0.006f, 0.002f, accentMat);
            mb.AddBeveledBlade(new Vector3(0.022f, 0.04f, 0.022f), Quaternion.Euler(0f, 180f, 35f), 0.055f, 0.016f, 0.004f, 0.006f, 0.002f, accentMat);
            return mb.Build($"Mesh_Item_{name}", out mats);
        }

        private static Mesh BuildTurnip(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(0f, -0.025f, 0f), new Vector3(0.135f, 0.110f, 0.135f), Quaternion.identity, 8, 14, PbrMatId.ProduceCream, 31, 0.06f);
            mb.AddSmoothSphere(new Vector3(0f, 0.028f, 0f), new Vector3(0.125f, 0.065f, 0.125f), Quaternion.identity, 7, 14, PbrMatId.ProducePurple);
            mb.AddSmoothCylinder(new Vector3(0f, -0.075f, 0f), new Vector3(0f, -0.145f, 0f), 0.028f, 0.004f, 8, PbrMatId.ProduceCream);
            for (int i = 0; i < 5; i++)
            {
                float ang = i * 72f;
                Quaternion rot = Quaternion.Euler(0f, ang, 0f) * Quaternion.Euler(0f, 0f, 64f);
                mb.AddBeveledBlade(Quaternion.Euler(0f, ang, 0f) * new Vector3(0.028f, 0.105f, 0f), rot, 0.13f, 0.036f, 0.010f, 0.010f, 0.003f, PbrMatId.LeafFresh);
            }
            return mb.Build("Mesh_Item_Turnip", out mats);
        }

        private static Mesh BuildCarrot(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothTube(
                new[] { new Vector3(0f, 0.09f, 0f), new Vector3(0.006f, 0.01f, 0f), new Vector3(-0.004f, -0.07f, 0.004f), new Vector3(0f, -0.16f, 0f) },
                new[] { 0.048f, 0.038f, 0.022f, 0.005f }, 12, PbrMatId.ProduceOrange);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * new Vector3(0.04f, 0f, 0.01f);
                mb.AddSmoothTube(
                    new[] { new Vector3(0f, 0.088f, 0f), new Vector3(dir.x * 0.5f, 0.155f, dir.z * 0.5f), new Vector3(dir.x * 1.4f, 0.215f, dir.z * 1.4f) },
                    new[] { 0.010f, 0.014f, 0.003f }, 6, PbrMatId.LeafFresh);
            }
            return mb.Build("Mesh_Item_Carrot", out mats);
        }

        private static Mesh BuildPotato(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(-0.035f, -0.01f, 0.01f), new Vector3(0.115f, 0.078f, 0.085f), Quaternion.Euler(8f, 22f, -12f), 7, 12, PbrMatId.ProduceBrown, 41, 0.12f);
            mb.AddSmoothSphere(new Vector3(0.055f, 0.01f, -0.02f), new Vector3(0.095f, 0.068f, 0.076f), Quaternion.Euler(-12f, -34f, 15f), 7, 12, PbrMatId.ProduceBrown, 47, 0.11f);
            mb.AddSmoothSphere(new Vector3(0.005f, 0.055f, 0.03f), new Vector3(0.076f, 0.056f, 0.066f), Quaternion.Euler(18f, 10f, 8f), 6, 10, PbrMatId.ProduceCopper, 53, 0.10f);
            return mb.Build("Mesh_Item_Potato", out mats);
        }

        private static Mesh BuildTomatoCluster(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            Vector3[] centers = { new Vector3(-0.052f, -0.01f, 0.02f), new Vector3(0.052f, -0.018f, -0.015f) };
            for (int t = 0; t < centers.Length; t++)
            {
                Vector3 c = centers[t];
                mb.AddSmoothSphere(c, new Vector3(0.095f, 0.080f, 0.095f), Quaternion.Euler(t * 10f, t * 45f, 0f), 8, 12, PbrMatId.ProduceRed, 61 + t, 0.06f);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 72f;
                    mb.AddBeveledBlade(c + Quaternion.Euler(0f, a, 0f) * new Vector3(0.018f, 0.040f, 0f), Quaternion.Euler(0f, a, -15f), 0.038f, 0.012f, 0.003f, 0.005f, 0.002f, PbrMatId.LeafFresh);
                }
            }
            mb.AddSmoothTube(
                new[] { centers[0] + Vector3.up * 0.038f, new Vector3(0f, 0.095f, 0f), centers[1] + Vector3.up * 0.038f },
                new[] { 0.007f, 0.010f, 0.007f }, 8, PbrMatId.LeafDeep);
            return mb.Build("Mesh_Item_Tomato", out mats);
        }

        private static Mesh BuildCornCob(bool roasted, out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            PbrMatId cobMat = roasted ? PbrMatId.ProduceCopper : PbrMatId.ProduceYellow;
            mb.AddSmoothCylinder(new Vector3(0f, -0.10f, 0f), new Vector3(0f, 0.135f, 0f), 0.048f, 0.030f, 12, cobMat);
            if (roasted)
            {
                mb.AddTaperedRing(new Vector3(0f, 0.02f, 0f), 0.044f, 0.032f, 0.026f, Quaternion.identity, 10, PbrMatId.MeatBurnt);
                mb.AddTaperedRing(new Vector3(0f, -0.04f, 0f), 0.048f, 0.036f, 0.026f, Quaternion.identity, 10, PbrMatId.MeatBurnt);
                mb.AddSmoothCylinder(new Vector3(0f, -0.22f, 0f), new Vector3(0f, -0.09f, 0f), 0.009f, 0.011f, 8, PbrMatId.WoodTimber);
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 90f + 22f;
                    Quaternion r = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(0f, 0f, 72f);
                    mb.AddBeveledBlade(Quaternion.Euler(0f, a, 0f) * new Vector3(0.052f, -0.03f, 0f), r, 0.18f, 0.052f, 0.014f, 0.010f, 0.003f, PbrMatId.LeafFresh);
                }
                mb.AddSmoothCylinder(new Vector3(0f, 0.13f, 0f), new Vector3(0.012f, 0.185f, 0f), 0.012f, 0.003f, 6, PbrMatId.LeafWheat);
            }
            return mb.Build(roasted ? "Mesh_Item_RoastedCorn" : "Mesh_Item_Corn", out mats);
        }

        private static Mesh BuildWheatSheaf(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            for (int i = 0; i < 9; i++)
            {
                float ang = i * 40f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * new Vector3(0.065f, 0f, 0f);
                mb.AddSmoothTube(
                    new[] { dir * 0.45f + new Vector3(0f, -0.15f, 0f), new Vector3(0f, -0.01f, 0f), dir * 0.85f + new Vector3(0f, 0.13f, 0f) },
                    new[] { 0.008f, 0.007f, 0.005f }, 6, PbrMatId.LeafWheat);
                mb.AddSmoothSphere(dir * 0.90f + new Vector3(0f, 0.155f, 0f), new Vector3(0.024f, 0.058f, 0.024f), Quaternion.Euler(0f, ang, -16f), 5, 8, PbrMatId.ProduceYellow);
            }
            mb.AddTaperedRing(new Vector3(0f, -0.01f, 0f), 0.056f, 0.036f, 0.030f, Quaternion.identity, 12, PbrMatId.LeatherFabric);
            return mb.Build("Mesh_Item_Wheat", out mats);
        }

        private static Mesh BuildCabbage(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(0f, 0.01f, 0f), new Vector3(0.145f, 0.130f, 0.145f), Quaternion.identity, 8, 12, PbrMatId.ProduceGreen, 71, 0.08f);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f;
                Vector3 p = Quaternion.Euler(0f, ang, 0f) * new Vector3(0.072f, -0.01f, 0f);
                mb.AddSmoothSphere(p, new Vector3(0.032f, 0.115f, 0.115f), Quaternion.Euler(0f, ang, 18f), 6, 8, (i % 2 == 0) ? PbrMatId.LeafFresh : PbrMatId.LeafDeep, 79 + i, 0.06f);
            }
            mb.AddSmoothCylinder(new Vector3(0f, -0.095f, 0f), new Vector3(0f, -0.062f, 0f), 0.032f, 0.042f, 10, PbrMatId.ProduceCream);
            return mb.Build("Mesh_Item_Cabbage", out mats);
        }

        private static Mesh BuildPumpkin(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                Vector3 p = Quaternion.Euler(0f, a, 0f) * new Vector3(0.048f, -0.01f, 0f);
                mb.AddSmoothSphere(p, new Vector3(0.115f, 0.145f, 0.092f), Quaternion.Euler(0f, a, 0f), 8, 10, PbrMatId.ProduceOrange);
            }
            mb.AddSmoothTube(
                new[] { new Vector3(0f, 0.06f, 0f), new Vector3(0.012f, 0.115f, 0f), new Vector3(0.036f, 0.155f, 0.014f) },
                new[] { 0.026f, 0.018f, 0.014f }, 8, PbrMatId.BarkPine);
            mb.AddBeveledBlade(new Vector3(0.042f, 0.105f, 0.02f), Quaternion.Euler(15f, 25f, -20f), 0.085f, 0.036f, 0.008f, 0.007f, 0.002f, PbrMatId.LeafFresh);
            return mb.Build("Mesh_Item_Pumpkin", out mats);
        }

        private static Mesh BuildStrawberryCluster(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            Vector3[] offs = { new Vector3(-0.042f, -0.01f, 0.02f), new Vector3(0.045f, -0.02f, -0.015f), new Vector3(0.0f, 0.025f, -0.035f) };
            for (int i = 0; i < offs.Length; i++)
            {
                Vector3 c = offs[i];
                mb.AddSmoothTube(new[] { c + new Vector3(0f, 0.045f, 0f), c, c + new Vector3(0f, -0.055f, 0f) }, new[] { 0.032f, 0.044f, 0.008f }, 10, PbrMatId.ProduceRed);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 90f;
                    mb.AddBeveledBlade(c + Quaternion.Euler(0f, a, 0f) * new Vector3(0.015f, 0.048f, 0f), Quaternion.Euler(0f, a, -12f), 0.036f, 0.014f, 0.003f, 0.005f, 0.002f, PbrMatId.LeafFresh);
                }
            }
            mb.AddSmoothCylinder(new Vector3(-0.03f, 0.045f, 0.01f), new Vector3(0.02f, 0.115f, -0.01f), 0.007f, 0.008f, 6, PbrMatId.LeafDeep);
            return mb.Build("Mesh_Item_Strawberry", out mats);
        }

        private static Mesh BuildOnion(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(0f, -0.015f, 0f), new Vector3(0.135f, 0.125f, 0.135f), Quaternion.identity, 8, 12, PbrMatId.ProduceCopper, 83, 0.04f);
            mb.AddSmoothCylinder(new Vector3(0f, 0.04f, 0f), new Vector3(0f, 0.11f, 0f), 0.044f, 0.016f, 10, PbrMatId.ProduceCopper);
            for (int i = -1; i <= 1; i++)
            {
                mb.AddSmoothTube(new[] { new Vector3(0f, 0.105f, 0f), new Vector3(i * 0.02f, 0.16f, 0.01f), new Vector3(i * 0.045f, 0.21f, 0.02f) }, new[] { 0.010f, 0.008f, 0.003f }, 6, PbrMatId.LeafFresh);
            }
            return mb.Build("Mesh_Item_Onion", out mats);
        }

        private static Mesh BuildGarlic(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                Vector3 p = Quaternion.Euler(0f, a, 0f) * new Vector3(0.036f, -0.01f, 0f);
                mb.AddSmoothSphere(p, new Vector3(0.056f, 0.095f, 0.056f), Quaternion.Euler(0f, a, 12f), 7, 10, PbrMatId.ProduceCream);
            }
            mb.AddSmoothCylinder(new Vector3(0f, 0.025f, 0f), new Vector3(0f, 0.125f, 0f), 0.022f, 0.009f, 8, PbrMatId.ProduceCream);
            mb.AddTaperedRing(new Vector3(0f, 0.085f, 0f), 0.018f, 0.010f, 0.015f, Quaternion.identity, 8, PbrMatId.LeafSage);
            return mb.Build("Mesh_Item_Garlic", out mats);
        }

        private static Mesh BuildChiliPair(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                float xOff = side * 0.034f;
                mb.AddSmoothTube(
                    new[] { new Vector3(xOff, 0.075f, 0f), new Vector3(xOff * 1.15f, 0.01f, 0.018f * side), new Vector3(xOff * 0.9f, -0.065f, 0.048f * side), new Vector3(xOff * 0.4f, -0.115f, 0.075f * side) },
                    new[] { 0.026f, 0.024f, 0.016f, 0.004f }, 10, PbrMatId.ProduceRed);
                mb.AddSmoothCylinder(new Vector3(xOff, 0.072f, 0f), new Vector3(0f, 0.128f, 0f), 0.016f, 0.007f, 8, PbrMatId.LeafFresh);
            }
            return mb.Build("Mesh_Item_ChiliPepper", out mats);
        }

        private static Mesh BuildRedApple(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(0f, -0.01f, 0f), new Vector3(0.140f, 0.125f, 0.140f), Quaternion.identity, 8, 14, PbrMatId.ProduceRed, 91, 0.04f);
            mb.AddSmoothCylinder(new Vector3(0f, 0.045f, 0f), new Vector3(0.015f, 0.105f, 0f), 0.008f, 0.006f, 8, PbrMatId.BarkPine);
            mb.AddBeveledBlade(new Vector3(0.028f, 0.088f, 0f), Quaternion.Euler(10f, 20f, -25f), 0.072f, 0.032f, 0.006f, 0.007f, 0.002f, PbrMatId.LeafFresh);
            return mb.Build("Mesh_Item_RedApple", out mats);
        }

        private static Mesh BuildGreenPear(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(0f, -0.032f, 0f), new Vector3(0.128f, 0.108f, 0.128f), Quaternion.identity, 8, 12, PbrMatId.ProduceGreen);
            mb.AddSmoothSphere(new Vector3(0f, 0.034f, 0f), new Vector3(0.082f, 0.095f, 0.082f), Quaternion.identity, 7, 12, PbrMatId.ProduceGreen);
            mb.AddSmoothCylinder(new Vector3(0f, 0.075f, 0f), new Vector3(0.012f, 0.125f, 0f), 0.007f, 0.005f, 8, PbrMatId.BarkPine);
            mb.AddBeveledBlade(new Vector3(0.022f, 0.108f, 0f), Quaternion.Euler(10f, 35f, -22f), 0.062f, 0.028f, 0.005f, 0.006f, 0.002f, PbrMatId.LeafFresh);
            return mb.Build("Mesh_Item_GreenPear", out mats);
        }

        private static Mesh BuildIslandPeach(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(-0.014f, -0.008f, 0f), new Vector3(0.118f, 0.122f, 0.122f), Quaternion.identity, 8, 12, PbrMatId.ProducePeach);
            mb.AddSmoothSphere(new Vector3(0.014f, -0.008f, 0f), new Vector3(0.118f, 0.122f, 0.122f), Quaternion.identity, 8, 12, PbrMatId.ProducePeach);
            mb.AddSmoothCylinder(new Vector3(0f, 0.045f, 0f), new Vector3(0f, 0.095f, 0f), 0.008f, 0.006f, 8, PbrMatId.BarkPine);
            mb.AddBeveledBlade(new Vector3(0.028f, 0.080f, 0f), Quaternion.Euler(8f, 15f, -24f), 0.075f, 0.030f, 0.006f, 0.007f, 0.002f, PbrMatId.LeafFresh);
            return mb.Build("Mesh_Item_IslandPeach", out mats);
        }

        private static Mesh BuildGoldenLemon(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(Vector3.zero, new Vector3(0.155f, 0.105f, 0.105f), Quaternion.Euler(0f, 15f, 12f), 8, 12, PbrMatId.ProduceYellow);
            mb.AddSmoothSphere(new Vector3(0.082f, 0.018f, 0f), new Vector3(0.034f, 0.030f, 0.030f), Quaternion.identity, 5, 8, PbrMatId.ProduceYellow);
            mb.AddSmoothSphere(new Vector3(-0.082f, -0.018f, 0f), new Vector3(0.034f, 0.030f, 0.030f), Quaternion.identity, 5, 8, PbrMatId.ProduceYellow);
            mb.AddBeveledBlade(new Vector3(-0.068f, 0.032f, 0f), Quaternion.Euler(12f, 0f, 35f), 0.065f, 0.028f, 0.006f, 0.006f, 0.002f, PbrMatId.LeafFresh);
            return mb.Build("Mesh_Item_GoldenLemon", out mats);
        }

        private static Mesh BuildWildOrange(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(Vector3.zero, new Vector3(0.140f, 0.122f, 0.140f), Quaternion.identity, 8, 14, PbrMatId.ProduceOrange, 97, 0.04f);
            mb.AddSmoothCylinder(new Vector3(0f, 0.056f, 0f), new Vector3(0f, 0.072f, 0f), 0.016f, 0.010f, 8, PbrMatId.LeafFresh);
            mb.AddBeveledBlade(new Vector3(0.026f, 0.070f, 0f), Quaternion.Euler(0f, 20f, -18f), 0.062f, 0.028f, 0.005f, 0.006f, 0.002f, PbrMatId.LeafFresh);
            return mb.Build("Mesh_Item_WildOrange", out mats);
        }

        private static Mesh BuildCoconut(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(-0.05f, 0f, 0f), new Vector3(0.155f, 0.165f, 0.155f), Quaternion.Euler(12f, 20f, 0f), 8, 12, PbrMatId.ProduceBrown, 103, 0.08f);
            mb.AddSmoothCylinder(new Vector3(0.075f, -0.045f, 0.02f), new Vector3(0.095f, 0.035f, 0.04f), 0.070f, 0.085f, 12, PbrMatId.ProduceBrown);
            mb.AddTaperedRing(new Vector3(0.095f, 0.035f, 0.04f), 0.082f, 0.054f, 0.018f, Quaternion.Euler(-22f, 15f, -15f), 12, PbrMatId.ProduceCream);
            return mb.Build("Mesh_Item_Coconut", out mats);
        }

        private static Mesh BuildIslandBanana(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            for (int i = -1; i <= 1; i++)
            {
                float z = i * 0.040f;
                mb.AddSmoothTube(
                    new[] { new Vector3(-0.09f, 0.08f, z), new Vector3(-0.01f, 0.00f, z), new Vector3(0.065f, -0.045f, z * 0.85f), new Vector3(0.12f, 0.02f, z * 0.7f) },
                    new[] { 0.016f, 0.028f, 0.026f, 0.010f }, 8, PbrMatId.ProduceYellow);
            }
            mb.AddSmoothCylinder(new Vector3(-0.095f, 0.07f, 0f), new Vector3(-0.115f, 0.115f, 0f), 0.020f, 0.014f, 8, PbrMatId.BarkPine);
            return mb.Build("Mesh_Item_IslandBanana", out mats);
        }

        private static Mesh BuildWildAcorn(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            Vector3[] offs = { new Vector3(-0.042f, -0.01f, 0.01f), new Vector3(0.045f, 0.015f, -0.02f) };
            for (int i = 0; i < offs.Length; i++)
            {
                Vector3 c = offs[i];
                mb.AddSmoothSphere(c, new Vector3(0.065f, 0.095f, 0.065f), Quaternion.Euler(10f * (i == 0 ? 1 : -1), 0f, 12f * (i == 0 ? 1 : -1)), 7, 10, PbrMatId.ProduceBrown);
                mb.AddSmoothCylinder(c + new Vector3(0f, 0.018f, 0f), c + new Vector3(0f, 0.055f, 0f), 0.042f, 0.030f, 10, PbrMatId.BarkPine);
                mb.AddSmoothCylinder(c + new Vector3(0f, 0.055f, 0f), c + new Vector3(0f, 0.088f, 0f), 0.007f, 0.005f, 6, PbrMatId.BarkPine);
            }
            return mb.Build("Mesh_Item_WildAcorn", out mats);
        }

        private static Mesh BuildSunflower(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothTube(new[] { new Vector3(0f, -0.18f, 0f), new Vector3(0.01f, -0.04f, 0f), new Vector3(0f, 0.085f, 0.015f) }, new[] { 0.014f, 0.012f, 0.011f }, 8, PbrMatId.LeafFresh);
            mb.AddBeveledBlade(new Vector3(-0.045f, -0.06f, 0f), Quaternion.Euler(0f, 0f, 25f), 0.095f, 0.042f, 0.008f, 0.008f, 0.002f, PbrMatId.LeafFresh);
            mb.AddBeveledBlade(new Vector3(0.045f, -0.01f, 0f), Quaternion.Euler(0f, 180f, 25f), 0.095f, 0.042f, 0.008f, 0.008f, 0.002f, PbrMatId.LeafFresh);
            Vector3 head = new Vector3(0f, 0.115f, 0.025f);
            mb.AddSmoothCylinder(head - new Vector3(0f, 0f, 0.018f), head + new Vector3(0f, 0f, 0.018f), 0.068f, 0.062f, 14, PbrMatId.BarkPine);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                Vector3 dir = Quaternion.Euler(0f, 0f, a) * Vector3.right;
                mb.AddBeveledBlade(head + dir * 0.082f, Quaternion.Euler(0f, 0f, a), 0.072f, 0.032f, 0.008f, 0.008f, 0.002f, PbrMatId.PetalGold);
            }
            return mb.Build("Mesh_Item_Sunflower", out mats);
        }

        private static Mesh BuildWildLavender(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            for (int i = 0; i < 5; i++)
            {
                float ox = (i - 2) * 0.022f;
                float oz = (i % 2 == 0 ? 0.015f : -0.015f);
                mb.AddSmoothCylinder(new Vector3(ox * 0.4f, -0.15f, oz * 0.4f), new Vector3(ox, 0.16f, oz), 0.006f, 0.005f, 6, PbrMatId.LeafFresh);
                for (int k = 0; k < 4; k++)
                {
                    float y = 0.04f + k * 0.032f;
                    mb.AddSmoothSphere(new Vector3(ox, y, oz), new Vector3(0.030f, 0.034f, 0.030f), Quaternion.identity, 5, 8, PbrMatId.PetalViolet);
                }
            }
            mb.AddTaperedRing(new Vector3(0f, -0.055f, 0f), 0.036f, 0.022f, 0.024f, Quaternion.identity, 10, PbrMatId.LeatherFabric);
            return mb.Build("Mesh_Item_WildLavender", out mats);
        }

        private static Mesh BuildCrimsonRose(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.17f, 0f), new Vector3(0f, 0.06f, 0f), 0.010f, 0.009f, 8, PbrMatId.LeafDeep);
            mb.AddBeveledBlade(new Vector3(0.038f, -0.04f, 0f), Quaternion.Euler(0f, 180f, 22f), 0.075f, 0.032f, 0.006f, 0.006f, 0.002f, PbrMatId.LeafDeep);
            Vector3 bloom = new Vector3(0f, 0.095f, 0f);
            mb.AddSmoothSphere(bloom, new Vector3(0.055f, 0.065f, 0.055f), Quaternion.identity, 6, 10, PbrMatId.PetalRed);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                Vector3 p = bloom + Quaternion.Euler(0f, a, 0f) * new Vector3(0.040f, 0.005f, 0f);
                mb.AddSmoothSphere(p, new Vector3(0.024f, 0.068f, 0.062f), Quaternion.Euler(0f, a, -22f), 5, 8, PbrMatId.PetalRed);
            }
            return mb.Build("Mesh_Item_CrimsonRose", out mats);
        }

        private static Mesh BuildCoastalDaisy(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            Vector3[] heads = { new Vector3(0f, 0.12f, 0f), new Vector3(-0.065f, 0.065f, 0.025f), new Vector3(0.068f, 0.055f, -0.02f) };
            for (int h = 0; h < heads.Length; h++)
            {
                Vector3 hd = heads[h];
                mb.AddSmoothCylinder(new Vector3(0f, -0.14f, 0f), hd, 0.007f, 0.006f, 6, PbrMatId.LeafFresh);
                mb.AddSmoothSphere(hd, new Vector3(0.042f, 0.024f, 0.042f), Quaternion.identity, 5, 8, PbrMatId.PetalGold);
                for (int p = 0; p < 8; p++)
                {
                    float a = p * 45f;
                    Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.right;
                    mb.AddBeveledBlade(hd + dir * 0.040f, Quaternion.Euler(0f, a, 0f), 0.046f, 0.020f, 0.006f, 0.005f, 0.002f, PbrMatId.PetalWhite);
                }
            }
            return mb.Build("Mesh_Item_CoastalDaisy", out mats);
        }

        private static Mesh BuildGoldenMarigold(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.15f, 0f), new Vector3(0f, 0.065f, 0f), 0.011f, 0.009f, 8, PbrMatId.LeafFresh);
            mb.AddBeveledBlade(new Vector3(-0.040f, -0.04f, 0f), Quaternion.Euler(0f, 0f, 20f), 0.072f, 0.030f, 0.007f, 0.006f, 0.002f, PbrMatId.LeafFresh);
            Vector3 top = new Vector3(0f, 0.095f, 0f);
            mb.AddSmoothSphere(top, new Vector3(0.090f, 0.068f, 0.090f), Quaternion.identity, 7, 12, PbrMatId.ProduceOrange, 111, 0.14f);
            mb.AddSmoothSphere(top + new Vector3(0f, 0.024f, 0f), new Vector3(0.072f, 0.056f, 0.072f), Quaternion.identity, 6, 10, PbrMatId.PetalGold, 113, 0.16f);
            return mb.Build("Mesh_Item_GoldenMarigold", out mats);
        }

        private static Mesh BuildNightLotus(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.045f, 0f), new Vector3(0f, -0.022f, 0f), 0.145f, 0.150f, 16, PbrMatId.LeafDeep);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                Vector3 p = Quaternion.Euler(0f, a, 0f) * new Vector3(0.062f, 0.018f, 0f);
                mb.AddSmoothSphere(p, new Vector3(0.068f, 0.052f, 0.036f), Quaternion.Euler(0f, a, 28f), 5, 8, (i % 2 == 0) ? PbrMatId.PetalPink : PbrMatId.PetalWhite);
            }
            mb.AddFacetedCrystal(new Vector3(0f, 0.035f, 0f), 0.028f, 0.075f, Quaternion.identity, 6, PbrMatId.CrystalConduit);
            return mb.Build("Mesh_Item_NightLotus", out mats);
        }

        private static Mesh BuildWildMint(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            for (int s = -1; s <= 1; s++)
            {
                float x = s * 0.028f;
                mb.AddSmoothCylinder(new Vector3(x * 0.3f, -0.13f, 0f), new Vector3(x, 0.11f, 0f), 0.007f, 0.005f, 6, PbrMatId.LeafDeep);
                for (int pair = 0; pair < 3; pair++)
                {
                    float y = -0.04f + pair * 0.062f;
                    mb.AddBeveledBlade(new Vector3(x - 0.026f, y, 0f), Quaternion.Euler(0f, 0f, 20f), 0.064f, 0.032f, 0.008f, 0.006f, 0.002f, PbrMatId.LeafFresh);
                    mb.AddBeveledBlade(new Vector3(x + 0.026f, y + 0.012f, 0f), Quaternion.Euler(0f, 180f, 20f), 0.064f, 0.032f, 0.008f, 0.006f, 0.002f, PbrMatId.LeafFresh);
                }
            }
            return mb.Build("Mesh_Item_WildMint", out mats);
        }

        private static Mesh BuildChamomile(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            Vector3[] heads = { new Vector3(-0.04f, 0.11f, 0.02f), new Vector3(0.045f, 0.085f, -0.02f), new Vector3(0.0f, 0.14f, -0.01f), new Vector3(-0.015f, 0.055f, -0.05f) };
            for (int h = 0; h < heads.Length; h++)
            {
                Vector3 hd = heads[h];
                mb.AddSmoothCylinder(new Vector3(0f, -0.13f, 0f), hd, 0.006f, 0.005f, 6, PbrMatId.LeafFresh);
                mb.AddSmoothSphere(hd, new Vector3(0.034f, 0.026f, 0.034f), Quaternion.identity, 5, 8, PbrMatId.PetalGold);
                for (int p = 0; p < 6; p++)
                {
                    float a = p * 60f;
                    Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.right;
                    mb.AddBeveledBlade(hd + dir * 0.032f, Quaternion.Euler(0f, a, 0f), 0.036f, 0.016f, 0.005f, 0.004f, 0.002f, PbrMatId.PetalWhite);
                }
            }
            return mb.Build("Mesh_Item_Chamomile", out mats);
        }

        private static Mesh BuildAloeVera(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.085f, 0f), new Vector3(0f, -0.045f, 0f), 0.040f, 0.045f, 10, PbrMatId.ProduceBrown);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f;
                float tilt = (i % 2 == 0) ? 58f : 72f;
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * new Vector3(0.036f, -0.02f, 0f);
                mb.AddBeveledBlade(dir + Vector3.up * 0.055f, Quaternion.Euler(0f, a, tilt), 0.19f, 0.042f, 0.008f, 0.016f, 0.004f, (i % 2 == 0) ? PbrMatId.LeafSage : PbrMatId.LeafFresh);
            }
            return mb.Build("Mesh_Item_AloeVera", out mats);
        }

        private static Mesh BuildSilverSage(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f;
                Vector3 p = Quaternion.Euler(0f, a, 0f) * new Vector3(0.018f, 0f, 0f);
                mb.AddSmoothTube(new[] { p + new Vector3(0f, -0.12f, 0f), p * 0.8f, p * 1.3f + new Vector3(0f, 0.14f, 0f) }, new[] { 0.016f, 0.020f, 0.010f }, 8, PbrMatId.LeafSage);
            }
            mb.AddTaperedRing(new Vector3(0f, -0.06f, 0f), 0.042f, 0.026f, 0.022f, Quaternion.identity, 10, PbrMatId.LeatherFabric);
            mb.AddTaperedRing(new Vector3(0f, 0.01f, 0f), 0.040f, 0.024f, 0.018f, Quaternion.Euler(14f, 0f, 12f), 10, PbrMatId.LeatherFabric);
            return mb.Build("Mesh_Item_SilverSage", out mats);
        }

        private static Mesh BuildGingerRoot(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothTube(new[] { new Vector3(-0.09f, -0.02f, 0f), new Vector3(-0.01f, 0f, 0.01f), new Vector3(0.08f, 0.02f, -0.01f) }, new[] { 0.028f, 0.038f, 0.024f }, 10, PbrMatId.ProduceCopper);
            mb.AddSmoothTube(new[] { new Vector3(-0.02f, 0f, 0.01f), new Vector3(-0.03f, 0.055f, 0.04f), new Vector3(-0.01f, 0.095f, 0.06f) }, new[] { 0.026f, 0.022f, 0.015f }, 8, PbrMatId.ProduceCream);
            mb.AddSmoothTube(new[] { new Vector3(0.04f, 0.01f, -0.01f), new Vector3(0.06f, -0.04f, -0.05f) }, new[] { 0.024f, 0.016f }, 8, PbrMatId.ProduceCream);
            mb.AddBeveledBlade(new Vector3(0.085f, 0.05f, -0.01f), Quaternion.Euler(0f, 0f, 65f), 0.058f, 0.020f, 0.005f, 0.006f, 0.002f, PbrMatId.LeafFresh);
            return mb.Build("Mesh_Item_GingerRoot", out mats);
        }

        private static Mesh BuildHoneycomb(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddBeveledBox(new Vector3(0f, -0.015f, 0f), new Vector3(0.18f, 0.024f, 0.16f), Quaternion.Euler(14f, 0f, 0f), PbrMatId.ProduceCopper);
            Vector2[] hex =
            {
                Vector2.zero,
                new Vector2(0.044f, 0f), new Vector2(-0.044f, 0f),
                new Vector2(0.022f, 0.038f), new Vector2(-0.022f, 0.038f),
                new Vector2(0.022f, -0.038f), new Vector2(-0.022f, -0.038f)
            };
            Quaternion tilt = Quaternion.Euler(14f, 0f, 0f);
            for (int i = 0; i < hex.Length; i++)
            {
                float h = 0.032f + (i % 3) * 0.012f;
                Vector3 p = tilt * new Vector3(hex[i].x, 0f, hex[i].y);
                mb.AddSmoothCylinder(p, p + tilt * (Vector3.up * h), 0.023f, 0.022f, 6, (i % 2 == 0) ? PbrMatId.PetalGold : PbrMatId.ProduceYellow);
            }
            return mb.Build("Mesh_Item_WildHoneycomb", out mats);
        }

        private static Mesh BuildWheatFlour(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(0f, -0.02f, 0f), new Vector3(0.17f, 0.175f, 0.145f), Quaternion.identity, 8, 12, PbrMatId.ProduceCream);
            mb.AddTaperedRing(new Vector3(0f, 0.068f, 0f), 0.052f, 0.030f, 0.024f, Quaternion.identity, 10, PbrMatId.LeatherFabric);
            mb.AddSmoothCylinder(new Vector3(0f, 0.075f, 0f), new Vector3(0f, 0.125f, 0f), 0.042f, 0.068f, 10, PbrMatId.LeafWheat);
            return mb.Build("Mesh_Item_WheatFlour", out mats);
        }

        private static Mesh BuildBakedPotato(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothSphere(new Vector3(-0.035f, -0.015f, 0f), new Vector3(0.125f, 0.072f, 0.092f), Quaternion.Euler(0f, 0f, 22f), 7, 12, PbrMatId.ProduceBrown);
            mb.AddSmoothSphere(new Vector3(0.035f, -0.015f, 0f), new Vector3(0.125f, 0.072f, 0.092f), Quaternion.Euler(0f, 0f, -22f), 7, 12, PbrMatId.ProduceBrown);
            mb.AddSmoothSphere(new Vector3(0f, 0.012f, 0f), new Vector3(0.105f, 0.062f, 0.082f), Quaternion.identity, 6, 10, PbrMatId.ProduceCream);
            mb.AddBeveledBox(new Vector3(0.01f, 0.045f, 0.01f), new Vector3(0.028f, 0.016f, 0.022f), Quaternion.Euler(0f, 35f, 0f), PbrMatId.LeafFresh);
            return mb.Build("Mesh_Item_BakedPotato", out mats);
        }

        private static Mesh BuildPumpkinSoup(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.065f, 0f), new Vector3(0f, 0.035f, 0f), 0.082f, 0.132f, 14, PbrMatId.WoodTimber);
            mb.AddTaperedRing(new Vector3(0f, 0.035f, 0f), 0.134f, 0.108f, 0.024f, Quaternion.identity, 14, PbrMatId.WoodTimber);
            mb.AddSmoothCylinder(new Vector3(0f, -0.01f, 0f), new Vector3(0f, 0.026f, 0f), 0.108f, 0.112f, 14, PbrMatId.ProduceOrange);
            mb.AddTaperedRing(new Vector3(0f, 0.028f, 0f), 0.056f, 0.028f, 0.008f, Quaternion.identity, 12, PbrMatId.ProduceCream);
            mb.AddSmoothCylinder(new Vector3(0.03f, 0.01f, 0f), new Vector3(0.145f, 0.115f, 0.02f), 0.012f, 0.010f, 8, PbrMatId.WoodTimber);
            return mb.Build("Mesh_Item_PumpkinSoup", out mats);
        }

        private static Mesh BuildChamomileTea(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.07f, 0f), new Vector3(0f, 0.065f, 0f), 0.068f, 0.078f, 14, PbrMatId.ProduceBrown);
            mb.AddTaperedRing(new Vector3(0f, 0.065f, 0f), 0.078f, 0.064f, 0.018f, Quaternion.identity, 14, PbrMatId.ProduceCream);
            mb.AddSmoothTube(new[] { new Vector3(0.072f, 0.04f, 0f), new Vector3(0.112f, 0.02f, 0f), new Vector3(0.110f, -0.025f, 0f), new Vector3(0.068f, -0.04f, 0f) }, new[] { 0.012f, 0.012f, 0.012f, 0.012f }, 8, PbrMatId.ProduceBrown);
            mb.AddSmoothCylinder(new Vector3(0f, 0.035f, 0f), new Vector3(0f, 0.056f, 0f), 0.062f, 0.064f, 12, PbrMatId.PetalGold);
            mb.AddSmoothSphere(new Vector3(-0.015f, 0.058f, 0.01f), new Vector3(0.024f, 0.012f, 0.024f), Quaternion.identity, 4, 8, PbrMatId.PetalWhite);
            return mb.Build("Mesh_Item_ChamomileTea", out mats);
        }

        private static Mesh BuildAloeSalve(out PbrMatId[] mats)
        {
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0f, -0.065f, 0f), new Vector3(0f, 0.045f, 0f), 0.072f, 0.070f, 14, PbrMatId.ProduceCream);
            mb.AddTaperedRing(new Vector3(0f, -0.01f, 0f), 0.074f, 0.068f, 0.048f, Quaternion.identity, 14, PbrMatId.LeatherFabric);
            mb.AddSmoothCylinder(new Vector3(0f, 0.038f, 0f), new Vector3(0f, 0.052f, 0f), 0.058f, 0.058f, 12, PbrMatId.LeafSage);
            mb.AddSmoothCylinder(new Vector3(0.036f, 0.054f, 0.02f), new Vector3(0.040f, 0.082f, 0.025f), 0.052f, 0.056f, 12, PbrMatId.BarkPine);
            return mb.Build("Mesh_Item_AloeSalve", out mats);
        }
    }
}
