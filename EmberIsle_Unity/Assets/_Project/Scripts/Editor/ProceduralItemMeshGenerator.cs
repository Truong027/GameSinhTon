using UnityEngine;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.Editor
{
    public static class ProceduralItemMeshGenerator
    {
        public static Mesh BuildItemMesh(ItemMeshShape shape)
        {
            var mb = new LowPolyMeshBuilder();
            Color bark = new Color(0.42f, 0.27f, 0.16f);
            Color woodLight = new Color(0.76f, 0.58f, 0.36f);
            Color stoneDark = new Color(0.35f, 0.38f, 0.43f);
            Color ironGrey = new Color(0.62f, 0.68f, 0.74f);
            Color ember = new Color(1.0f, 0.48f, 0.12f);

            switch (shape)
            {
                case ItemMeshShape.WoodLog:
                    mb.AddCylinder(new Vector3(0, 0, -0.26f), new Vector3(0, 0, 0.26f), 0.12f, 0.11f, 7, bark);
                    mb.AddCylinder(new Vector3(0, 0, 0.255f), new Vector3(0, 0, 0.268f), 0.10f, 0.10f, 7, woodLight);
                    mb.AddCylinder(new Vector3(0, 0, -0.268f), new Vector3(0, 0, -0.255f), 0.10f, 0.10f, 7, woodLight);
                    break;

                case ItemMeshShape.StickBundle:
                    mb.AddCylinder(new Vector3(-0.04f, -0.02f, -0.25f), new Vector3(-0.03f, 0.02f, 0.25f), 0.032f, 0.025f, 5, bark);
                    mb.AddCylinder(new Vector3(0.04f, -0.01f, -0.24f), new Vector3(0.03f, -0.02f, 0.26f), 0.03f, 0.024f, 5, bark * 1.15f);
                    mb.AddCylinder(new Vector3(0f, 0.04f, -0.22f), new Vector3(0.01f, 0.05f, 0.23f), 0.028f, 0.022f, 5, woodLight * 0.8f);
                    mb.AddCylinder(new Vector3(0f, 0.01f, -0.03f), new Vector3(0f, 0.01f, 0.03f), 0.07f, 0.07f, 6, new Color(0.75f, 0.65f, 0.42f));
                    break;

                case ItemMeshShape.FlintStone:
                    mb.AddRock(Vector3.zero, new Vector3(0.17f, 0.12f, 0.20f), 11, stoneDark);
                    mb.AddOctahedron(new Vector3(0.06f, 0.05f, 0.05f), new Vector3(0.08f, 0.05f, 0.07f), Quaternion.Euler(20, 35, 10), stoneDark * 1.3f);
                    break;

                case ItemMeshShape.IronOre:
                    mb.AddRock(Vector3.zero, new Vector3(0.20f, 0.16f, 0.19f), 27, new Color(0.32f, 0.30f, 0.32f));
                    mb.AddOctahedron(new Vector3(0.08f, 0.09f, 0.06f), new Vector3(0.07f, 0.06f, 0.07f), Quaternion.Euler(15, 45, 0), new Color(0.75f, 0.56f, 0.38f));
                    mb.AddOctahedron(new Vector3(-0.08f, 0.04f, -0.07f), new Vector3(0.06f, 0.06f, 0.05f), Quaternion.Euler(40, 10, 20), ironGrey);
                    break;

                case ItemMeshShape.IronIngot:
                    mb.AddCylinder(new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.05f, 0f), 0.16f, 0.12f, 4, ironGrey);
                    mb.AddBox(Vector3.zero, new Vector3(0.26f, 0.08f, 0.13f), Quaternion.identity, ironGrey * 1.08f);
                    break;

                case ItemMeshShape.PlantFiber:
                    for (int i = -2; i <= 2; i++)
                    {
                        mb.AddCone(new Vector3(i * 0.03f, -0.14f, 0f), new Vector3(i * 0.05f, 0.18f, (i % 2) * 0.04f), 0.03f, 4, new Color(0.45f, 0.68f, 0.28f));
                    }
                    mb.AddBox(new Vector3(0f, -0.04f, 0f), new Vector3(0.14f, 0.04f, 0.08f), Quaternion.identity, new Color(0.75f, 0.62f, 0.35f));
                    break;

                case ItemMeshShape.StoneAxe:
                    mb.AddCylinder(new Vector3(0f, -0.28f, 0f), new Vector3(0f, 0.26f, 0f), 0.025f, 0.03f, 6, bark);
                    mb.AddBox(new Vector3(0f, 0.19f, 0.04f), new Vector3(0.07f, 0.10f, 0.14f), Quaternion.identity, new Color(0.76f, 0.66f, 0.44f));
                    mb.AddBox(new Vector3(0f, 0.20f, 0.12f), new Vector3(0.035f, 0.11f, 0.16f), Quaternion.Euler(10f, 0f, 0f), stoneDark * 1.25f);
                    break;

                case ItemMeshShape.StonePickaxe:
                    mb.AddCylinder(new Vector3(0f, -0.28f, 0f), new Vector3(0f, 0.25f, 0f), 0.025f, 0.028f, 6, bark);
                    mb.AddCone(new Vector3(0f, 0.22f, 0f), new Vector3(0f, 0.19f, 0.22f), 0.04f, 4, stoneDark * 1.2f);
                    mb.AddCone(new Vector3(0f, 0.22f, 0f), new Vector3(0f, 0.19f, -0.20f), 0.035f, 4, stoneDark * 1.1f);
                    break;

                case ItemMeshShape.Torch:
                    mb.AddCylinder(new Vector3(0f, -0.24f, 0f), new Vector3(0f, 0.18f, 0f), 0.024f, 0.032f, 6, bark);
                    mb.AddCylinder(new Vector3(0f, 0.14f, 0f), new Vector3(0f, 0.24f, 0f), 0.045f, 0.052f, 6, new Color(0.32f, 0.24f, 0.18f));
                    mb.AddOctahedron(new Vector3(0f, 0.29f, 0f), new Vector3(0.055f, 0.09f, 0.055f), Quaternion.identity, ember);
                    break;

                case ItemMeshShape.HuntingBow:
                    mb.AddCylinder(new Vector3(0f, -0.08f, 0f), new Vector3(0f, 0.08f, 0f), 0.022f, 0.022f, 5, bark);
                    mb.AddCylinder(new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.34f, -0.10f), 0.022f, 0.015f, 5, woodLight);
                    mb.AddCylinder(new Vector3(0f, -0.08f, 0f), new Vector3(0f, -0.34f, -0.10f), 0.022f, 0.015f, 5, woodLight);
                    mb.AddCylinder(new Vector3(0f, -0.34f, -0.10f), new Vector3(0f, 0.34f, -0.10f), 0.006f, 0.006f, 4, new Color(0.9f, 0.88f, 0.8f));
                    break;

                case ItemMeshShape.WoodArrow:
                    mb.AddCylinder(new Vector3(0f, 0f, -0.28f), new Vector3(0f, 0f, 0.22f), 0.014f, 0.014f, 5, woodLight);
                    mb.AddCone(new Vector3(0f, 0f, 0.22f), new Vector3(0f, 0f, 0.31f), 0.028f, 4, ironGrey);
                    mb.AddBox(new Vector3(0f, 0f, -0.24f), new Vector3(0.06f, 0.008f, 0.09f), Quaternion.identity, new Color(0.85f, 0.28f, 0.22f));
                    break;

                case ItemMeshShape.CampfireKit:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI * 2f / 6f;
                        mb.AddRock(new Vector3(Mathf.Cos(a) * 0.16f, -0.04f, Mathf.Sin(a) * 0.16f), new Vector3(0.06f, 0.05f, 0.06f), i + 3, stoneDark);
                    }
                    mb.AddCylinder(new Vector3(-0.12f, 0f, -0.12f), new Vector3(0.12f, 0.08f, 0.12f), 0.03f, 0.025f, 5, bark);
                    mb.AddCylinder(new Vector3(0.12f, 0f, -0.12f), new Vector3(-0.12f, 0.08f, 0.12f), 0.03f, 0.025f, 5, bark);
                    break;

                case ItemMeshShape.RawMeat:
                    mb.AddBox(Vector3.zero, new Vector3(0.22f, 0.07f, 0.16f), Quaternion.Euler(0, 12, 0), new Color(0.82f, 0.24f, 0.26f));
                    mb.AddBox(new Vector3(0.08f, 0.01f, 0f), new Vector3(0.10f, 0.03f, 0.04f), Quaternion.identity, new Color(0.95f, 0.92f, 0.85f));
                    break;

                case ItemMeshShape.CookedMeat:
                    mb.AddBox(Vector3.zero, new Vector3(0.22f, 0.075f, 0.16f), Quaternion.Euler(0, 12, 0), new Color(0.68f, 0.36f, 0.16f));
                    mb.AddBox(new Vector3(0.08f, 0.01f, 0f), new Vector3(0.10f, 0.03f, 0.04f), Quaternion.identity, new Color(0.94f, 0.88f, 0.76f));
                    break;

                case ItemMeshShape.BurntMeat:
                    mb.AddBox(Vector3.zero, new Vector3(0.19f, 0.06f, 0.14f), Quaternion.Euler(0, 12, 0), new Color(0.14f, 0.13f, 0.13f));
                    break;

                case ItemMeshShape.WildBerry:
                    mb.AddOctahedron(new Vector3(-0.05f, 0f, 0f), Vector3.one * 0.065f, Quaternion.identity, new Color(0.75f, 0.12f, 0.35f));
                    mb.AddOctahedron(new Vector3(0.05f, 0.01f, 0.03f), Vector3.one * 0.06f, Quaternion.identity, new Color(0.85f, 0.18f, 0.42f));
                    mb.AddOctahedron(new Vector3(0f, 0.04f, -0.05f), Vector3.one * 0.055f, Quaternion.identity, new Color(0.65f, 0.10f, 0.30f));
                    mb.AddBox(new Vector3(0f, 0.09f, 0f), new Vector3(0.12f, 0.015f, 0.06f), Quaternion.Euler(10, 20, 0), new Color(0.28f, 0.68f, 0.25f));
                    break;

                case ItemMeshShape.GlowMushroom:
                    mb.AddCylinder(new Vector3(0f, -0.14f, 0f), new Vector3(0f, 0.04f, 0f), 0.045f, 0.035f, 6, new Color(0.84f, 0.90f, 0.92f));
                    mb.AddCone(new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.16f, 0f), 0.15f, 7, new Color(0.22f, 0.88f, 0.95f));
                    break;

                case ItemMeshShape.MushroomSoup:
                    mb.AddCylinder(new Vector3(0f, -0.08f, 0f), new Vector3(0f, 0.04f, 0f), 0.09f, 0.15f, 8, bark);
                    mb.AddCylinder(new Vector3(0f, 0.025f, 0f), new Vector3(0f, 0.035f, 0f), 0.13f, 0.13f, 8, new Color(0.34f, 0.84f, 0.72f));
                    mb.AddCylinder(new Vector3(0.04f, 0.03f, 0f), new Vector3(0.14f, 0.14f, 0f), 0.015f, 0.015f, 5, woodLight);
                    break;

                case ItemMeshShape.WaterFlask:
                    mb.AddCylinder(new Vector3(0f, -0.14f, 0f), new Vector3(0f, 0.08f, 0f), 0.10f, 0.09f, 7, new Color(0.24f, 0.56f, 0.82f));
                    mb.AddCylinder(new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.15f, 0f), 0.04f, 0.035f, 6, woodLight);
                    mb.AddBox(new Vector3(0f, 0.17f, 0f), new Vector3(0.055f, 0.04f, 0.055f), Quaternion.identity, bark);
                    break;

                case ItemMeshShape.HerbBandage:
                    mb.AddCylinder(new Vector3(0f, -0.07f, 0f), new Vector3(0f, 0.07f, 0f), 0.09f, 0.09f, 8, new Color(0.92f, 0.90f, 0.84f));
                    mb.AddBox(new Vector3(0f, 0.02f, 0.08f), new Vector3(0.08f, 0.08f, 0.02f), Quaternion.Euler(0, 0, 15), new Color(0.28f, 0.76f, 0.34f));
                    break;

                case ItemMeshShape.BerrySeed:
                    mb.AddOctahedron(Vector3.zero, new Vector3(0.055f, 0.09f, 0.055f), Quaternion.identity, new Color(0.55f, 0.42f, 0.20f));
                    mb.AddBox(new Vector3(0.05f, 0.07f, 0f), new Vector3(0.08f, 0.015f, 0.04f), Quaternion.Euler(0, 0, 28), new Color(0.38f, 0.75f, 0.30f));
                    break;

                case ItemMeshShape.AncientShard:
                    mb.AddOctahedron(Vector3.zero, new Vector3(0.09f, 0.22f, 0.09f), Quaternion.Euler(10, 25, 0), new Color(0.18f, 0.92f, 0.86f));
                    mb.AddOctahedron(new Vector3(0.05f, -0.06f, 0.04f), new Vector3(0.05f, 0.11f, 0.05f), Quaternion.Euler(-15, 0, 22), new Color(0.45f, 1.0f, 0.92f));
                    break;

                case ItemMeshShape.RadioBattery:
                    mb.AddBox(Vector3.zero, new Vector3(0.18f, 0.20f, 0.14f), Quaternion.identity, new Color(0.92f, 0.72f, 0.18f));
                    mb.AddBox(new Vector3(0f, 0.10f, 0f), new Vector3(0.19f, 0.04f, 0.15f), Quaternion.identity, stoneDark);
                    mb.AddCylinder(new Vector3(-0.05f, 0.12f, 0f), new Vector3(-0.05f, 0.16f, 0f), 0.02f, 0.02f, 5, ironGrey);
                    mb.AddCylinder(new Vector3(0.05f, 0.12f, 0f), new Vector3(0.05f, 0.16f, 0f), 0.02f, 0.02f, 5, new Color(0.85f, 0.2f, 0.2f));
                    break;

                case ItemMeshShape.CastawayJournal:
                    mb.AddBox(Vector3.zero, new Vector3(0.22f, 0.05f, 0.28f), Quaternion.identity, new Color(0.54f, 0.28f, 0.16f));
                    mb.AddBox(new Vector3(0.01f, 0.002f, 0f), new Vector3(0.19f, 0.036f, 0.25f), Quaternion.identity, new Color(0.93f, 0.88f, 0.74f));
                    break;
            }

            return mb.Build($"Mesh_Item_{shape}");
        }

        public static Mesh BuildBuildPieceMesh(BuildPieceType type)
        {
            var mb = new LowPolyMeshBuilder();
            Color timber = new Color(0.58f, 0.39f, 0.23f);
            Color timberDark = new Color(0.42f, 0.28f, 0.16f);
            Color stone = new Color(0.46f, 0.48f, 0.52f);

            switch (type)
            {
                case BuildPieceType.Floor:
                    mb.AddBox(new Vector3(0f, 0.08f, 0f), new Vector3(3.0f, 0.16f, 3.0f), Quaternion.identity, timber);
                    mb.AddBox(new Vector3(0f, 0.08f, -1.35f), new Vector3(3.0f, 0.19f, 0.18f), Quaternion.identity, timberDark);
                    mb.AddBox(new Vector3(0f, 0.08f, 1.35f), new Vector3(3.0f, 0.19f, 0.18f), Quaternion.identity, timberDark);
                    break;

                case BuildPieceType.Wall:
                    mb.AddBox(new Vector3(0f, 1.25f, 0f), new Vector3(3.0f, 2.5f, 0.22f), Quaternion.identity, timber);
                    mb.AddBox(new Vector3(-1.38f, 1.25f, 0f), new Vector3(0.24f, 2.55f, 0.28f), Quaternion.identity, timberDark);
                    mb.AddBox(new Vector3(1.38f, 1.25f, 0f), new Vector3(0.24f, 2.55f, 0.28f), Quaternion.identity, timberDark);
                    break;

                case BuildPieceType.Doorway:
                    mb.AddBox(new Vector3(-1.02f, 1.25f, 0f), new Vector3(0.96f, 2.5f, 0.22f), Quaternion.identity, timber);
                    mb.AddBox(new Vector3(1.02f, 1.25f, 0f), new Vector3(0.96f, 2.5f, 0.22f), Quaternion.identity, timber);
                    mb.AddBox(new Vector3(0f, 2.25f, 0f), new Vector3(1.10f, 0.50f, 0.24f), Quaternion.identity, timberDark);
                    break;

                case BuildPieceType.Roof:
                    mb.AddBox(new Vector3(0f, 0.12f, 0f), new Vector3(3.15f, 0.20f, 3.15f), Quaternion.identity, timberDark * 1.1f);
                    break;

                case BuildPieceType.Campfire:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI * 2f / 8f;
                        mb.AddRock(new Vector3(Mathf.Cos(a) * 0.55f, 0.12f, Mathf.Sin(a) * 0.55f), new Vector3(0.22f, 0.18f, 0.22f), i + 7, stone);
                    }
                    mb.AddCylinder(new Vector3(-0.35f, 0.12f, -0.35f), new Vector3(0.35f, 0.25f, 0.35f), 0.08f, 0.07f, 6, timberDark);
                    mb.AddCylinder(new Vector3(0.35f, 0.12f, -0.35f), new Vector3(-0.35f, 0.25f, 0.35f), 0.08f, 0.07f, 6, timberDark);
                    mb.AddBox(new Vector3(0f, 0.50f, 0f), new Vector3(0.9f, 0.04f, 0.55f), Quaternion.identity, new Color(0.28f, 0.28f, 0.32f));
                    break;

                case BuildPieceType.Workbench:
                    mb.AddBox(new Vector3(0f, 0.85f, 0f), new Vector3(1.8f, 0.14f, 0.9f), Quaternion.identity, timber);
                    mb.AddBox(new Vector3(-0.75f, 0.42f, -0.35f), new Vector3(0.14f, 0.84f, 0.14f), Quaternion.identity, timberDark);
                    mb.AddBox(new Vector3( 0.75f, 0.42f, -0.35f), new Vector3(0.14f, 0.84f, 0.14f), Quaternion.identity, timberDark);
                    mb.AddBox(new Vector3(-0.75f, 0.42f,  0.35f), new Vector3(0.14f, 0.84f, 0.14f), Quaternion.identity, timberDark);
                    mb.AddBox(new Vector3( 0.75f, 0.42f,  0.35f), new Vector3(0.14f, 0.84f, 0.14f), Quaternion.identity, timberDark);
                    mb.AddBox(new Vector3(0.35f, 0.98f, 0f), new Vector3(0.4f, 0.14f, 0.25f), Quaternion.identity, stone);
                    break;

                case BuildPieceType.RespawnBed:
                    mb.AddBox(new Vector3(0f, 0.22f, 0f), new Vector3(1.1f, 0.22f, 2.0f), Quaternion.identity, timberDark);
                    mb.AddBox(new Vector3(0f, 0.40f, 0.1f), new Vector3(0.96f, 0.16f, 1.82f), Quaternion.identity, new Color(0.76f, 0.32f, 0.24f));
                    mb.AddBox(new Vector3(0f, 0.52f, -0.68f), new Vector3(0.74f, 0.14f, 0.34f), Quaternion.identity, new Color(0.92f, 0.88f, 0.78f));
                    break;

                case BuildPieceType.StorageChest:
                    mb.AddBox(new Vector3(0f, 0.35f, 0f), new Vector3(1.05f, 0.65f, 0.65f), Quaternion.identity, timber);
                    mb.AddBox(new Vector3(0f, 0.68f, 0f), new Vector3(1.08f, 0.12f, 0.68f), Quaternion.identity, timberDark);
                    mb.AddBox(new Vector3(0f, 0.45f, 0.34f), new Vector3(0.16f, 0.16f, 0.05f), Quaternion.identity, new Color(0.78f, 0.68f, 0.35f));
                    break;

                case BuildPieceType.SpikeTrap:
                    mb.AddBox(new Vector3(0f, 0.06f, 0f), new Vector3(1.6f, 0.12f, 1.6f), Quaternion.identity, timberDark);
                    for (int x = -1; x <= 1; x++)
                    {
                        for (int z = -1; z <= 1; z++)
                        {
                            mb.AddCone(new Vector3(x * 0.45f, 0.10f, z * 0.45f), new Vector3(x * 0.45f, 0.85f, z * 0.45f), 0.10f, 4, timber);
                        }
                    }
                    break;

                case BuildPieceType.CropPlot:
                    mb.AddBox(new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.30f, 1.6f), Quaternion.identity, timberDark);
                    mb.AddBox(new Vector3(0f, 0.24f, 0f), new Vector3(1.38f, 0.18f, 1.38f), Quaternion.identity, new Color(0.28f, 0.19f, 0.12f));
                    break;

                case BuildPieceType.StoneSmelter:
                    mb.AddCylinder(new Vector3(0f, 0f, 0f), new Vector3(0f, 1.3f, 0f), 0.65f, 0.45f, 7, stone);
                    mb.AddCylinder(new Vector3(0f, 1.3f, 0f), new Vector3(0f, 1.9f, 0f), 0.28f, 0.24f, 6, stone * 0.85f);
                    mb.AddBox(new Vector3(0f, 0.32f, 0.48f), new Vector3(0.38f, 0.42f, 0.25f), Quaternion.identity, new Color(1.0f, 0.48f, 0.12f));
                    break;
            }

            return mb.Build($"Mesh_Build_{type}");
        }

        public static Mesh BuildResourceNodeMesh(ResourceNodeKind kind)
        {
            var mb = new LowPolyMeshBuilder();
            switch (kind)
            {
                case ResourceNodeKind.PineTree:
                    mb.AddCylinder(Vector3.zero, new Vector3(0f, 2.2f, 0f), 0.32f, 0.20f, 7, new Color(0.42f, 0.27f, 0.16f));
                    mb.AddCone(new Vector3(0f, 1.6f, 0f), new Vector3(0f, 4.1f, 0f), 1.45f, 7, new Color(0.16f, 0.42f, 0.22f));
                    mb.AddCone(new Vector3(0f, 3.0f, 0f), new Vector3(0f, 5.4f, 0f), 1.10f, 7, new Color(0.20f, 0.49f, 0.26f));
                    mb.AddCone(new Vector3(0f, 4.3f, 0f), new Vector3(0f, 6.4f, 0f), 0.72f, 7, new Color(0.24f, 0.56f, 0.30f));
                    break;

                case ResourceNodeKind.FlintBoulder:
                    mb.AddRock(new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.8f, 1.0f), 41, new Color(0.42f, 0.45f, 0.50f));
                    mb.AddRock(new Vector3(0.5f, 0.35f, 0.4f), new Vector3(0.6f, 0.5f, 0.6f), 42, new Color(0.34f, 0.36f, 0.42f));
                    break;

                case ResourceNodeKind.IronVein:
                    mb.AddRock(new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 0.9f, 1.1f), 73, new Color(0.30f, 0.30f, 0.34f));
                    mb.AddOctahedron(new Vector3(0.4f, 0.7f, 0.4f), new Vector3(0.32f, 0.28f, 0.30f), Quaternion.Euler(20, 30, 0), new Color(0.76f, 0.56f, 0.38f));
                    mb.AddOctahedron(new Vector3(-0.45f, 0.55f, -0.35f), new Vector3(0.28f, 0.24f, 0.25f), Quaternion.Euler(10, 60, 15), new Color(0.65f, 0.70f, 0.75f));
                    break;

                case ResourceNodeKind.BerryBush:
                    mb.AddRock(new Vector3(0f, 0.42f, 0f), new Vector3(0.85f, 0.65f, 0.85f), 19, new Color(0.22f, 0.52f, 0.24f));
                    mb.AddOctahedron(new Vector3(0.35f, 0.55f, 0.35f), Vector3.one * 0.12f, Quaternion.identity, new Color(0.85f, 0.16f, 0.38f));
                    mb.AddOctahedron(new Vector3(-0.35f, 0.62f, 0.25f), Vector3.one * 0.11f, Quaternion.identity, new Color(0.85f, 0.16f, 0.38f));
                    mb.AddOctahedron(new Vector3(0.1f, 0.68f, -0.38f), Vector3.one * 0.12f, Quaternion.identity, new Color(0.85f, 0.16f, 0.38f));
                    break;

                case ResourceNodeKind.MushroomCluster:
                    mb.AddCylinder(Vector3.zero, new Vector3(0f, 0.32f, 0f), 0.10f, 0.08f, 6, new Color(0.85f, 0.92f, 0.94f));
                    mb.AddCone(new Vector3(0f, 0.28f, 0f), new Vector3(0f, 0.58f, 0f), 0.34f, 7, new Color(0.22f, 0.88f, 0.96f));
                    mb.AddCylinder(new Vector3(0.28f, 0f, 0.2f), new Vector3(0.28f, 0.22f, 0.2f), 0.07f, 0.06f, 6, new Color(0.85f, 0.92f, 0.94f));
                    mb.AddCone(new Vector3(0.28f, 0.20f, 0.2f), new Vector3(0.28f, 0.42f, 0.2f), 0.22f, 6, new Color(0.22f, 0.88f, 0.96f));
                    break;
            }
            return mb.Build($"Mesh_Node_{kind}");
        }

        public static Mesh BuildCreatureMesh(CreatureArchetype archetype)
        {
            var mb = new LowPolyMeshBuilder();
            if (archetype == CreatureArchetype.WildBoar)
            {
                Color coat = new Color(0.44f, 0.28f, 0.20f);
                Color tusk = new Color(0.95f, 0.92f, 0.82f);
                mb.AddBox(new Vector3(0f, 0.55f, 0f), new Vector3(0.65f, 0.55f, 1.15f), Quaternion.identity, coat);
                mb.AddBox(new Vector3(0f, 0.58f, 0.68f), new Vector3(0.48f, 0.42f, 0.45f), Quaternion.identity, coat * 0.9f);
                mb.AddCone(new Vector3(-0.16f, 0.45f, 0.86f), new Vector3(-0.22f, 0.58f, 1.08f), 0.05f, 4, tusk);
                mb.AddCone(new Vector3( 0.16f, 0.45f, 0.86f), new Vector3( 0.22f, 0.58f, 1.08f), 0.05f, 4, tusk);
                mb.AddBox(new Vector3(-0.22f, 0.20f,  0.38f), new Vector3(0.14f, 0.40f, 0.14f), Quaternion.identity, coat * 0.75f);
                mb.AddBox(new Vector3( 0.22f, 0.20f,  0.38f), new Vector3(0.14f, 0.40f, 0.14f), Quaternion.identity, coat * 0.75f);
                mb.AddBox(new Vector3(-0.22f, 0.20f, -0.38f), new Vector3(0.14f, 0.40f, 0.14f), Quaternion.identity, coat * 0.75f);
                mb.AddBox(new Vector3( 0.22f, 0.20f, -0.38f), new Vector3(0.14f, 0.40f, 0.14f), Quaternion.identity, coat * 0.75f);
            }
            else
            {
                Color shadow = new Color(0.10f, 0.10f, 0.14f);
                Color eye = new Color(1.0f, 0.22f, 0.26f);
                mb.AddCylinder(new Vector3(0f, 0.15f, 0f), new Vector3(0f, 1.55f, 0f), 0.34f, 0.24f, 6, shadow);
                mb.AddOctahedron(new Vector3(0f, 1.85f, 0f), new Vector3(0.28f, 0.32f, 0.28f), Quaternion.identity, shadow * 1.2f);
                mb.AddOctahedron(new Vector3(-0.10f, 1.88f, 0.23f), Vector3.one * 0.06f, Quaternion.identity, eye);
                mb.AddOctahedron(new Vector3( 0.10f, 1.88f, 0.23f), Vector3.one * 0.06f, Quaternion.identity, eye);
                mb.AddCone(new Vector3(-0.24f, 1.35f, 0f), new Vector3(-0.62f, 0.95f, 0.35f), 0.08f, 4, shadow);
                mb.AddCone(new Vector3( 0.24f, 1.35f, 0f), new Vector3( 0.62f, 0.95f, 0.35f), 0.08f, 4, shadow);
            }
            return mb.Build($"Mesh_Creature_{archetype}");
        }

        public static float SampleIslandHeight(float x, float z)
        {
            float dist = Mathf.Sqrt(x * x + z * z);
            float islandMask = Mathf.Clamp01(1f - Mathf.Pow(dist / 78f, 2.2f));
            float ridge = Mathf.PerlinNoise((x + 120f) * 0.032f, (z + 120f) * 0.032f) * 8.5f;
            float detail = Mathf.PerlinNoise((x - 40f) * 0.09f, (z + 85f) * 0.09f) * 1.6f;

            // Keep south beach clearing near (0, -28) gentle and flat for starter camp
            float starterFlat = Mathf.Clamp01(Vector2.Distance(new Vector2(x, z), new Vector2(0f, -26f)) / 14f);
            float rawHeight = (islandMask * (2.6f + ridge + detail)) - 2.4f;
            float starterHeight = 1.4f;
            return Mathf.Lerp(starterHeight, rawHeight, starterFlat * 0.85f + 0.15f);
        }

        public static Mesh BuildIslandTerrainMesh(float halfSize = 95f, int res = 72)
        {
            var mb = new LowPolyMeshBuilder();
            float step = (halfSize * 2f) / res;

            Color sand = new Color(0.86f, 0.78f, 0.56f);
            Color grass = new Color(0.32f, 0.58f, 0.28f);
            Color highland = new Color(0.44f, 0.46f, 0.48f);
            Color seabed = new Color(0.24f, 0.38f, 0.42f);

            for (int gx = 0; gx < res; gx++)
            {
                for (int gz = 0; gz < res; gz++)
                {
                    float x0 = -halfSize + gx * step;
                    float z0 = -halfSize + gz * step;
                    float x1 = x0 + step;
                    float z1 = z0 + step;

                    Vector3 p00 = new Vector3(x0, SampleIslandHeight(x0, z0), z0);
                    Vector3 p10 = new Vector3(x1, SampleIslandHeight(x1, z0), z0);
                    Vector3 p01 = new Vector3(x0, SampleIslandHeight(x0, z1), z1);
                    Vector3 p11 = new Vector3(x1, SampleIslandHeight(x1, z1), z1);

                    float avgY = (p00.y + p10.y + p01.y + p11.y) * 0.25f;
                    Color col = avgY < -0.2f ? seabed : (avgY < 1.35f ? sand : (avgY < 5.2f ? grass : highland));

                    mb.AddTriangle(p00, p01, p11, col);
                    mb.AddTriangle(p00, p11, p10, col * 0.97f);
                }
            }

            return mb.Build("Mesh_EmberIsle_Terrain");
        }
    }
}
