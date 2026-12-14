using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;
using EmberIsle.Core;
using EmberIsle.Gameplay;
using EmberIsle.Narrative;

namespace EmberIsle.Editor
{
    public static class EmberIsleProjectBuilder
    {
        private const string Root = "Assets/_Project";
        private const string TexRoot = Root + "/Art/Textures/PBR";
        private const string ScenePath = Root + "/Scenes/EmberIsle_Main.unity";

        public static void BuildAllFromCli()
        {
            BuildAll();
        }

        [MenuItem("EmberIsle/Rebuild All Assets & Main Scene")]
        public static void BuildAll()
        {
            EnsureFolders();
            AssetDatabase.Refresh();

            // 1. Import PBR textures cleanly and build Material Library
            Dictionary<PbrMatId, Material> pbrMats = BuildPbrMaterialLibrary();
            Material terrainMat = BuildTerrainPbrMaterial();
            Material waterMat = CreateOrUpdateShaderMaterial(Root + "/Art/Materials/Mat_EmberIsle_Water.mat", "EmberIsle/StylizedWater");
            Material skyboxMat = CreateOrUpdateShaderMaterial(Root + "/Art/Materials/Mat_EmberIsle_Sky.mat", "Skybox/Procedural");
            if (skyboxMat != null)
            {
                skyboxMat.SetFloat("_SunSize", 0.04f);
                skyboxMat.SetFloat("_SunSizeConvergence", 6f);
                skyboxMat.SetFloat("_AtmosphereThickness", 0.95f);
                skyboxMat.SetFloat("_Exposure", 1.15f);
                EditorUtility.SetDirty(skyboxMat);
            }

            Material ghostValidMat = CreateGhostMaterial(Root + "/Art/Materials/Mat_GhostValid.mat", new Color(0.20f, 0.92f, 0.55f, 0.42f));
            Material ghostInvalidMat = CreateGhostMaterial(Root + "/Art/Materials/Mat_GhostInvalid.mat", new Color(0.95f, 0.24f, 0.24f, 0.42f));

            // 2. Event Channels & Configs
            var vitalsEv = CreateOrLoadAsset<VitalsEventChannelSO>(Root + "/Config/Events/Ev_Vitals.asset");
            var timeEv = CreateOrLoadAsset<TimeEventChannelSO>(Root + "/Config/Events/Ev_Time.asset");
            var promptEv = CreateOrLoadAsset<InteractionPromptEventChannelSO>(Root + "/Config/Events/Ev_InteractPrompt.asset");
            var toastEv = CreateOrLoadAsset<StringEventChannelSO>(Root + "/Config/Events/Ev_Toast.asset");
            var narrativeEv = CreateOrLoadAsset<NarrativeEventChannelSO>(Root + "/Config/Events/Ev_Narrative.asset");
            var feelConfig = CreateOrLoadAsset<GameFeelConfigSO>(Root + "/Config/GameFeelConfig.asset");
            EditorUtility.SetDirty(feelConfig);

            SurvivalModeConfigSO[] modes = BuildModes();

            // 3. All 24 Bespoke Realistic 3D Items
            Dictionary<string, ItemDataSO> items = BuildAll24Items(pbrMats);

            // 4. All 18 Crafting Recipes
            CraftingRecipeSO[] recipes = BuildAll18Recipes(items);

            // 5. All 11 Build Pieces + Multi-Material Prefabs
            BuildPieceDataSO[] buildPieces = BuildAll11BuildPieces(items, pbrMats);

            // 6. Resource Nodes, Articulated Creatures, Arrow Projectile, First-Person Arms
            GameObject[] nodePrefabs = BuildResourceNodePrefabs(items, pbrMats);
            GameObject boarPrefab = BuildArticulatedBoarPrefab(items["RawMeat"], pbrMats);
            GameObject stalkerPrefab = BuildArticulatedStalkerPrefab(items["AncientShard"], pbrMats);
            ProjectileArrow arrowPrefab = BuildArrowProjectilePrefab(items["WoodArrow"], pbrMats);
            Mesh fpArmsMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildFirstPersonArmsMesh(out PbrMatId[] fpArmSlots), Root + "/Art/Meshes/Mesh_FirstPerson_Arms.asset");
            Material[] fpArmMats = ResolveMaterialArray(fpArmSlots, pbrMats);

            // 7. URP ACES Post-Processing Volume Profile & Preview RenderTexture
            VolumeProfile volumeProfile = BuildPostProcessProfile();
            RenderTexture previewRt = CreateOrLoadRenderTexture(Root + "/Art/RT_ItemPreview.renderTexture");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 8. Build Main Scene via EditorSceneManager
            BuildMainScene(
                terrainMat, waterMat, skyboxMat, ghostValidMat, ghostInvalidMat, pbrMats,
                vitalsEv, timeEv, promptEv, toastEv, narrativeEv,
                feelConfig, modes, items, recipes, buildPieces,
                nodePrefabs, boarPrefab, stalkerPrefab, arrowPrefab,
                fpArmsMesh, fpArmMats, volumeProfile, previewRt);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EmberIsleProjectBuilder] Completed Realistic PBR 3D rebuild: 54 PBR textures, 24 multi-material 3D items, articulated creatures, FP arms, ACES Volume, and EmberIsle_Main.unity.");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                Root,
                Root + "/Art",
                Root + "/Art/Materials",
                Root + "/Art/Meshes",
                Root + "/Art/Textures",
                TexRoot,
                Root + "/Config",
                Root + "/Config/Events",
                Root + "/Config/Modes",
                Root + "/Config/Items",
                Root + "/Config/Recipes",
                Root + "/Config/BuildPieces",
                Root + "/Prefabs",
                Root + "/Prefabs/Items_World",
                Root + "/Prefabs/Items_Viewmodel",
                Root + "/Prefabs/BuildPieces",
                Root + "/Prefabs/Nodes",
                Root + "/Prefabs/Creatures",
                Root + "/Scenes"
            };
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
                    string leaf = System.IO.Path.GetFileName(folder);
                    AssetDatabase.CreateFolder(parent, leaf);
                }
            }
        }

        private static Dictionary<PbrMatId, Material> BuildPbrMaterialLibrary()
        {
            var dict = new Dictionary<PbrMatId, Material>(20);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            Material MakePbr(PbrMatId id, string texPrefix, Color tint, float bumpScale = 1.0f, float smoothScale = 1.0f, Color emission = default)
            {
                string matPath = $"{Root}/Art/Materials/Mat_PBR_{id}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else if (mat.shader != urpLit)
                {
                    mat.shader = urpLit;
                }

                Texture2D alb = LoadTexture($"{TexRoot}/{texPrefix}_Albedo.png", isNormal: false, isMask: false);
                Texture2D nrm = LoadTexture($"{TexRoot}/{texPrefix}_Normal.png", isNormal: true, isMask: false);
                Texture2D msk = LoadTexture($"{TexRoot}/{texPrefix}_Mask.png", isNormal: false, isMask: true);

                mat.SetColor("_BaseColor", tint);
                mat.SetTexture("_BaseMap", alb);

                if (nrm != null)
                {
                    mat.SetTexture("_BumpMap", nrm);
                    mat.SetFloat("_BumpScale", bumpScale);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (msk != null)
                {
                    mat.SetTexture("_MetallicGlossMap", msk);
                    mat.SetFloat("_Smoothness", smoothScale);
                    mat.SetFloat("_Metallic", 1.0f);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }

                if (emission != default && emission.maxColorComponent > 0.01f)
                {
                    mat.SetColor("_EmissionColor", emission);
                    mat.EnableKeyword("_EMISSION");
                }
                else
                {
                    mat.SetColor("_EmissionColor", Color.black);
                }

                EditorUtility.SetDirty(mat);
                dict[id] = mat;
                return mat;
            }

            MakePbr(PbrMatId.BarkPine, "Bark_Pine", Color.white, 1.35f, 0.85f);
            MakePbr(PbrMatId.WoodTimber, "Wood_Timber", Color.white, 1.0f, 0.95f);
            MakePbr(PbrMatId.StoneFlint, "Stone_Flint", Color.white, 1.3f, 0.95f);
            MakePbr(PbrMatId.IronForged, "Iron_Forged", Color.white, 0.9f, 1.0f);
            MakePbr(PbrMatId.IronOre, "Iron_Ore", Color.white, 1.35f, 1.0f);
            MakePbr(PbrMatId.FoliagePine, "Foliage_Pine", Color.white, 1.15f, 0.85f);
            MakePbr(PbrMatId.LeatherFabric, "Leather_Fabric", Color.white, 1.05f, 0.9f);
            MakePbr(PbrMatId.MeatRaw, "Meat_Raw", Color.white, 1.0f, 1.0f);
            MakePbr(PbrMatId.MeatCooked, "Meat_Cooked", Color.white, 1.05f, 1.0f);
            MakePbr(PbrMatId.MeatBurnt, "Meat_Burnt", Color.white, 1.25f, 0.7f);
            MakePbr(PbrMatId.SkinBoar, "Skin_Boar", Color.white, 1.25f, 0.85f);
            MakePbr(PbrMatId.SkinStalker, "Skin_Stalker", Color.white, 1.3f, 1.0f);
            MakePbr(PbrMatId.SkinHuman, "Skin_Human", Color.white, 0.7f, 0.9f);
            MakePbr(PbrMatId.CrystalConduit, "Crystal_Conduit", Color.white, 1.1f, 1.0f, new Color(0.15f, 0.95f, 0.88f) * 1.45f);
            MakePbr(PbrMatId.BerryOrganic, "Berry_Organic", Color.white, 0.9f, 1.0f);
            MakePbr(PbrMatId.TerrainGrass, "Terrain_Grass", Color.white, 1.1f, 0.8f);
            MakePbr(PbrMatId.EmberGlow, "Stone_Flint", new Color(1.0f, 0.45f, 0.10f), 1.0f, 0.4f, new Color(1.0f, 0.42f, 0.08f) * 2.8f);
            MakePbr(PbrMatId.PaperParchment, "Leather_Fabric", new Color(1.9f, 1.75f, 1.48f), 0.45f, 0.5f);
            MakePbr(PbrMatId.StalkerEyeGlow, "Crystal_Conduit", new Color(1.0f, 0.16f, 0.18f), 0.3f, 0.9f, new Color(1.0f, 0.14f, 0.16f) * 3.2f);

            // Alpha-cutout Wind-Sway Foliage & Meadow Grass Materials
            Shader foliageShader = Shader.Find("EmberIsle/FoliageWind") ?? urpLit;
            Material MakeFoliageMat(PbrMatId id, string texPrefix, float windStrength, float windSpeed, Color subColor)
            {
                string matPath = $"{Root}/Art/Materials/Mat_PBR_{id}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(foliageShader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else if (mat.shader != foliageShader)
                {
                    mat.shader = foliageShader;
                }
                mat.SetTexture("_BaseMap", LoadTexture($"{TexRoot}/{texPrefix}_Albedo.png", false, false, isAlphaCutout: true));
                mat.SetTexture("_BumpMap", LoadTexture($"{TexRoot}/{texPrefix}_Normal.png", true, false, isAlphaCutout: true));
                mat.SetColor("_BaseColor", Color.white);
                mat.SetColor("_SubsurfaceColor", subColor);
                mat.SetFloat("_Cutoff", 0.40f);
                mat.SetFloat("_WindSpeed", windSpeed);
                mat.SetFloat("_WindStrength", windStrength);
                EditorUtility.SetDirty(mat);
                dict[id] = mat;
                return mat;
            }

            MakeFoliageMat(PbrMatId.FoliageCard, "Foliage_PineBranch", 0.045f, 1.8f, new Color(0.28f, 0.48f, 0.14f));
            MakeFoliageMat(PbrMatId.GrassField, "Grass_Tuft", 0.14f, 2.3f, new Color(0.45f, 0.58f, 0.16f));

            return dict;
        }

        private static Material BuildTerrainPbrMaterial()
        {
            Material mat = CreateOrUpdateShaderMaterial(Root + "/Art/Materials/Mat_EmberIsle_Terrain.mat", "EmberIsle/PBRTerrain");
            mat.SetTexture("_SandMap", LoadTexture($"{TexRoot}/Terrain_Sand_Albedo.png", false, false));
            mat.SetTexture("_SandNormal", LoadTexture($"{TexRoot}/Terrain_Sand_Normal.png", true, false));
            mat.SetTexture("_GrassMap", LoadTexture($"{TexRoot}/Terrain_Grass_Albedo.png", false, false));
            mat.SetTexture("_GrassNormal", LoadTexture($"{TexRoot}/Terrain_Grass_Normal.png", true, false));
            mat.SetTexture("_RockMap", LoadTexture($"{TexRoot}/Terrain_Rock_Albedo.png", false, false));
            mat.SetTexture("_RockNormal", LoadTexture($"{TexRoot}/Terrain_Rock_Normal.png", true, false));
            mat.SetFloat("_Tiling", 0.24f);
            mat.SetFloat("_NormalStrength", 1.15f);
            mat.SetFloat("_WetShoreHeight", 1.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D LoadTexture(string path, bool isNormal, bool isMask, bool isAlphaCutout = false)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (isNormal && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    changed = true;
                }
                if (isMask && importer.sRGBTexture)
                {
                    importer.sRGBTexture = false;
                    changed = true;
                }
                if (isAlphaCutout && !isNormal && !importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }
                TextureWrapMode desiredWrap = isAlphaCutout ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (importer.wrapMode != desiredWrap)
                {
                    importer.wrapMode = desiredWrap;
                    changed = true;
                }
                if (importer.anisoLevel != 4)
                {
                    importer.anisoLevel = 4;
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material[] ResolveMaterialArray(PbrMatId[] slots, Dictionary<PbrMatId, Material> lib)
        {
            Material[] arr = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                arr[i] = lib[slots[i]];
            }
            return arr;
        }

        private static SurvivalModeConfigSO[] BuildModes()
        {
            var survival = CreateOrLoadAsset<SurvivalModeConfigSO>(Root + "/Config/Modes/Mode_Survival.asset");
            survival.modeType = GameModeType.Survival;
            survival.displayName = "SURVIVAL";
            survival.summary = "Balanced needs, Blood Moon every 3rd night, Drop-and-Return death pouch.";
            survival.thirstDrainMultiplier = 1f;
            survival.warmthDrainMultiplier = 1f;
            survival.startingHp = 100f;
            survival.startingStamina = 100f;
            survival.dayLengthSeconds = 240f;
            survival.startingNormalizedTime = 0.34f;
            survival.bloodMoonIntervalDays = 3;
            survival.spawnNightStalkers = true;
            survival.enemyDamageMultiplier = 1f;
            survival.dropInventoryOnDeath = true;
            survival.permadeath = false;
            survival.freeBuildCost = false;
            EditorUtility.SetDirty(survival);

            var hardcore = CreateOrLoadAsset<SurvivalModeConfigSO>(Root + "/Config/Modes/Mode_BloodMoonHardcore.asset");
            hardcore.modeType = GameModeType.BloodMoonHardcore;
            hardcore.displayName = "BLOOD MOON HARDCORE";
            hardcore.summary = "1.35x drain, Blood Moon every 2 nights, lethal threats, Permadeath.";
            hardcore.thirstDrainMultiplier = 1.35f;
            hardcore.warmthDrainMultiplier = 1.35f;
            hardcore.startingHp = 100f;
            hardcore.startingStamina = 100f;
            hardcore.dayLengthSeconds = 200f;
            hardcore.startingNormalizedTime = 0.30f;
            hardcore.bloodMoonIntervalDays = 2;
            hardcore.spawnNightStalkers = true;
            hardcore.enemyDamageMultiplier = 1.4f;
            hardcore.dropInventoryOnDeath = false;
            hardcore.permadeath = true;
            hardcore.freeBuildCost = false;
            EditorUtility.SetDirty(hardcore);

            var cozy = CreateOrLoadAsset<SurvivalModeConfigSO>(Root + "/Config/Modes/Mode_CozySandbox.asset");
            cozy.modeType = GameModeType.CozySandbox;
            cozy.displayName = "COZY SANDBOX";
            cozy.summary = "No thirst/cold drain, no night stalkers, free creative building.";
            cozy.thirstDrainMultiplier = 0f;
            cozy.warmthDrainMultiplier = 0f;
            cozy.startingHp = 120f;
            cozy.startingStamina = 140f;
            cozy.dayLengthSeconds = 300f;
            cozy.startingNormalizedTime = 0.32f;
            cozy.bloodMoonIntervalDays = 0;
            cozy.spawnNightStalkers = false;
            cozy.enemyDamageMultiplier = 0f;
            cozy.dropInventoryOnDeath = false;
            cozy.permadeath = false;
            cozy.freeBuildCost = true;
            EditorUtility.SetDirty(cozy);

            return new[] { survival, hardcore, cozy };
        }

        private static Dictionary<string, ItemDataSO> BuildAll24Items(Dictionary<PbrMatId, Material> pbrMats)
        {
            var dict = new Dictionary<string, ItemDataSO>(24);

            ItemDataSO Def(string id, string name, string desc, ItemCategory cat, ItemMeshShape shape, Color accent, int stack = 20)
            {
                var so = CreateOrLoadAsset<ItemDataSO>($"{Root}/Config/Items/Item_{id}.asset");
                so.itemId = id;
                so.displayName = name;
                so.description = desc;
                so.category = cat;
                so.meshShape = shape;
                so.accentColor = accent;
                so.maxStack = stack;
                so.hasDurability = false;
                so.isFood = false;
                so.isCampfireFuel = false;
                so.isCookable = false;
                so.repelsShadowStalkers = false;
                so.isRangedWeapon = false;
                so.instantHpRestore = 0f;
                so.instantThirstRestore = 0f;
                so.instantWarmthRestore = 0f;

                Mesh rawMesh = ProceduralItemMeshGenerator.BuildItemMesh(shape, out PbrMatId[] slots);
                Mesh mesh = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/Mesh_Item_{id}.asset");
                Material[] mats = ResolveMaterialArray(slots, pbrMats);

                so.itemMesh = mesh;
                so.worldPrefab = SaveWorldItemPrefab(id, so, mesh, mats);
                so.viewmodelPrefab = SaveViewmodelPrefab(id, mesh, mats);
                EditorUtility.SetDirty(so);
                dict[id] = so;
                return so;
            }

            var woodLog = Def("WoodLog", "Wood Log", "Dense pine timber for shelters and long campfire fuel.", ItemCategory.Resource, ItemMeshShape.WoodLog, new Color(0.55f, 0.35f, 0.2f), 20);
            woodLog.isCampfireFuel = true;
            woodLog.fuelBurnSeconds = 35f;

            var sticks = Def("StickBundle", "Stick Bundle", "Lashed dry branches for tools, arrows, and kindling.", ItemCategory.Resource, ItemMeshShape.StickBundle, new Color(0.65f, 0.45f, 0.25f), 25);
            sticks.isCampfireFuel = true;
            sticks.fuelBurnSeconds = 15f;

            Def("FlintStone", "Flint Stone", "Sharp-edged slate chipped for axes, pickaxes, and sparks.", ItemCategory.Resource, ItemMeshShape.FlintStone, new Color(0.45f, 0.48f, 0.54f), 25);
            Def("IronOre", "Iron Ore", "Heavy metallic rock from highland veins. Smelt into ingots.", ItemCategory.Resource, ItemMeshShape.IronOre, new Color(0.68f, 0.50f, 0.35f), 20);
            Def("IronIngot", "Iron Ingot", "Refined iron bar for traps and reinforced tools.", ItemCategory.Resource, ItemMeshShape.IronIngot, new Color(0.75f, 0.80f, 0.86f), 20);
            Def("PlantFiber", "Plant Fiber", "Tough woven grass used for bowstrings, bindings, and bandages.", ItemCategory.Resource, ItemMeshShape.PlantFiber, new Color(0.48f, 0.72f, 0.30f), 30);

            var axe = Def("StoneAxe", "Stone Axe", "2.6x tree chopping efficiency and sturdy melee weapon.", ItemCategory.Tool, ItemMeshShape.StoneAxe, new Color(0.60f, 0.62f, 0.66f), 1);
            axe.hasDurability = true;
            axe.maxDurability = 100f;
            axe.attackDamage = 18f;
            axe.treeDamageMultiplier = 2.6f;
            axe.useCooldown = 0.46f;

            var pick = Def("StonePickaxe", "Stone Pickaxe", "2.6x rock and iron vein mining efficiency.", ItemCategory.Tool, ItemMeshShape.StonePickaxe, new Color(0.55f, 0.58f, 0.64f), 1);
            pick.hasDurability = true;
            pick.maxDurability = 100f;
            pick.attackDamage = 15f;
            pick.rockDamageMultiplier = 2.6f;
            pick.useCooldown = 0.48f;

            var torch = Def("Torch", "Ember Torch", "Radiates warmth and repels Shadow Stalkers in the dark.", ItemCategory.Tool, ItemMeshShape.Torch, new Color(1.0f, 0.55f, 0.16f), 1);
            torch.hasDurability = true;
            torch.maxDurability = 120f;
            torch.attackDamage = 12f;
            torch.warmthAura = 12f;
            torch.repelsShadowStalkers = true;

            var arrow = Def("WoodArrow", "Wood Arrow", "Fletched iron-tipped arrow for the Hunting Bow.", ItemCategory.Ammo, ItemMeshShape.WoodArrow, new Color(0.84f, 0.34f, 0.25f), 30);

            var bow = Def("HuntingBow", "Hunting Bow", "Silent recurve bow. Fires Wood Arrows.", ItemCategory.Weapon, ItemMeshShape.HuntingBow, new Color(0.70f, 0.50f, 0.28f), 1);
            bow.hasDurability = true;
            bow.maxDurability = 90f;
            bow.attackDamage = 32f;
            bow.isRangedWeapon = true;
            bow.ammoItem = arrow;
            bow.useCooldown = 0.65f;

            var kit = Def("CampfireKit", "Campfire Kit", "Emergency hearth bundle. Use Build Mode [B] or craft a Campfire.", ItemCategory.Deployable, ItemMeshShape.CampfireKit, new Color(0.85f, 0.48f, 0.18f), 5);
            kit.deployBuildType = BuildPieceType.Campfire;

            var burnt = Def("BurntMeat", "Burnt Meat", "Overcooked charred meat. Barely edible.", ItemCategory.Food, ItemMeshShape.BurntMeat, new Color(0.20f, 0.18f, 0.18f), 10);
            burnt.isFood = true;
            burnt.nutritionBonusHp = 5f;
            burnt.nutritionBonusStamina = 5f;
            burnt.nutritionDurationSeconds = 60f;
            burnt.instantThirstRestore = -5f;

            var cooked = Def("CookedMeat", "Cooked Steak", "Juicy seared boar meat. High Max HP boost!", ItemCategory.Food, ItemMeshShape.CookedMeat, new Color(0.75f, 0.42f, 0.20f), 10);
            cooked.isFood = true;
            cooked.nutritionBonusHp = 35f;
            cooked.nutritionBonusStamina = 20f;
            cooked.nutritionDurationSeconds = 180f;
            cooked.instantHpRestore = 10f;
            cooked.burnAfterCookSeconds = 18f;
            cooked.burntOutput = burnt;

            var raw = Def("RawMeat", "Raw Boar Meat", "Grill on an active Campfire [E] before eating.", ItemCategory.Food, ItemMeshShape.RawMeat, new Color(0.85f, 0.28f, 0.28f), 10);
            raw.isCookable = true;
            raw.cookSeconds = 10f;
            raw.cookedOutput = cooked;

            var berry = Def("WildBerry", "Wild Berries", "Sweet forest berries restoring Stamina & Thirst.", ItemCategory.Food, ItemMeshShape.WildBerry, new Color(0.82f, 0.18f, 0.42f), 20);
            berry.isFood = true;
            berry.nutritionBonusHp = 10f;
            berry.nutritionBonusStamina = 25f;
            berry.nutritionDurationSeconds = 120f;
            berry.instantThirstRestore = 8f;

            var shroom = Def("GlowMushroom", "Glow Mushroom", "Bioluminescent cave fungus rich in stamina.", ItemCategory.Food, ItemMeshShape.GlowMushroom, new Color(0.24f, 0.88f, 0.95f), 20);
            shroom.isFood = true;
            shroom.nutritionBonusHp = 15f;
            shroom.nutritionBonusStamina = 30f;
            shroom.nutritionDurationSeconds = 150f;

            var soup = Def("MushroomSoup", "Mushroom Stew", "Hot hearth stew granting top-tier nutrition and warmth.", ItemCategory.Food, ItemMeshShape.MushroomSoup, new Color(0.36f, 0.85f, 0.72f), 5);
            soup.isFood = true;
            soup.nutritionBonusHp = 45f;
            soup.nutritionBonusStamina = 40f;
            soup.nutritionDurationSeconds = 240f;
            soup.instantThirstRestore = 25f;
            soup.instantWarmthRestore = 22f;

            var flask = Def("WaterFlask", "Water Flask", "Stitched leather water canteen (+45 Thirst).", ItemCategory.Consumable, ItemMeshShape.WaterFlask, new Color(0.26f, 0.62f, 0.88f), 3);
            flask.instantThirstRestore = 45f;

            var bandage = Def("HerbBandage", "Herb Bandage", "Antiseptic linen wrap (+35 HP).", ItemCategory.Consumable, ItemMeshShape.HerbBandage, new Color(0.45f, 0.86f, 0.48f), 10);
            bandage.instantHpRestore = 35f;

            Def("BerrySeed", "Berry Seed", "Plant in a Crop Plot [E] to cultivate fresh Wild Berries.", ItemCategory.Farming, ItemMeshShape.BerrySeed, new Color(0.55f, 0.65f, 0.28f), 20);
            Def("AncientShard", "Ancient Shard", "Resonant monolith crystal sought by the Ancient Conduit.", ItemCategory.Relic, ItemMeshShape.AncientShard, new Color(0.20f, 0.96f, 0.90f), 5);
            Def("RadioBattery", "Radio Battery", "High-voltage marine rescue cell for the Conduit SOS beacon.", ItemCategory.Relic, ItemMeshShape.RadioBattery, new Color(0.95f, 0.75f, 0.20f), 3);

            var journal = Def("CastawayJournal", "Castaway Journal", "Click LMB while holding to read survivor notes.", ItemCategory.Narrative, ItemMeshShape.CastawayJournal, new Color(0.68f, 0.42f, 0.24f), 1);
            journal.inkKnotOnRead = "castaway_journal_1";

            foreach (ItemDataSO item in dict.Values) EditorUtility.SetDirty(item);
            return dict;
        }

        private static CraftingRecipeSO[] BuildAll18Recipes(Dictionary<string, ItemDataSO> items)
        {
            var list = new List<CraftingRecipeSO>(18);

            void Rec(string id, string outId, int outCount, CraftingStationType station, params (string item, int count)[] ings)
            {
                var r = CreateOrLoadAsset<CraftingRecipeSO>($"{Root}/Config/Recipes/Recipe_{id}.asset");
                r.recipeId = id;
                r.outputItem = items[outId];
                r.outputCount = outCount;
                r.requiredStation = station;
                r.ingredients = new IngredientAmount[ings.Length];
                for (int i = 0; i < ings.Length; i++)
                {
                    r.ingredients[i] = new IngredientAmount { item = items[ings[i].item], count = ings[i].count };
                }
                EditorUtility.SetDirty(r);
                list.Add(r);
            }

            Rec("01_StoneAxe", "StoneAxe", 1, CraftingStationType.Hand, ("StickBundle", 2), ("FlintStone", 2));
            Rec("02_StonePickaxe", "StonePickaxe", 1, CraftingStationType.Hand, ("StickBundle", 2), ("FlintStone", 3));
            Rec("03_Torch", "Torch", 1, CraftingStationType.Hand, ("StickBundle", 1), ("PlantFiber", 2));
            Rec("04_CampfireKit", "CampfireKit", 1, CraftingStationType.Hand, ("StickBundle", 3), ("FlintStone", 2));
            Rec("05_HerbBandage", "HerbBandage", 1, CraftingStationType.Hand, ("PlantFiber", 3), ("WildBerry", 1));
            Rec("06_BerrySeed", "BerrySeed", 2, CraftingStationType.Hand, ("WildBerry", 1));
            Rec("07_StickFromLog", "StickBundle", 3, CraftingStationType.Hand, ("WoodLog", 1));
            Rec("08_HuntingBow", "HuntingBow", 1, CraftingStationType.Workbench, ("WoodLog", 2), ("PlantFiber", 4));
            Rec("09_WoodArrows", "WoodArrow", 6, CraftingStationType.Workbench, ("StickBundle", 2), ("FlintStone", 1));
            Rec("10_WaterFlask", "WaterFlask", 1, CraftingStationType.Workbench, ("PlantFiber", 3), ("WoodLog", 1));
            Rec("11_CookedMeat", "CookedMeat", 1, CraftingStationType.Campfire, ("RawMeat", 1));
            Rec("12_MushroomSoup", "MushroomSoup", 1, CraftingStationType.Campfire, ("GlowMushroom", 2), ("WildBerry", 2));
            Rec("13_IronIngot", "IronIngot", 1, CraftingStationType.Smelter, ("IronOre", 1), ("WoodLog", 1));
            Rec("14_TorchRefill", "Torch", 1, CraftingStationType.Campfire, ("StickBundle", 1), ("WoodLog", 1));
            Rec("15_ReinforcedArrows", "WoodArrow", 10, CraftingStationType.Workbench, ("StickBundle", 2), ("IronIngot", 1));
            Rec("16_FieldBandages", "HerbBandage", 2, CraftingStationType.Workbench, ("PlantFiber", 4), ("GlowMushroom", 1));
            Rec("17_WoodLogBundle", "WoodLog", 1, CraftingStationType.Workbench, ("StickBundle", 4));
            Rec("18_ShardBeaconCell", "RadioBattery", 1, CraftingStationType.Workbench, ("IronIngot", 2), ("AncientShard", 1));

            return list.ToArray();
        }

        private static BuildPieceDataSO[] BuildAll11BuildPieces(Dictionary<string, ItemDataSO> items, Dictionary<PbrMatId, Material> pbrMats)
        {
            var list = new List<BuildPieceDataSO>(11);

            void Piece(string id, string name, BuildPieceType type, bool snap, Vector3 grid, float yOff, bool shelter, params (string item, int count)[] cost)
            {
                var bp = CreateOrLoadAsset<BuildPieceDataSO>($"{Root}/Config/BuildPieces/Build_{id}.asset");
                bp.pieceId = id;
                bp.displayName = name;
                bp.pieceType = type;
                bp.snapToGrid = snap;
                bp.gridSize = grid;
                bp.placementYOffset = yOff;
                bp.providesShelter = shelter;
                bp.cost = new IngredientAmount[cost.Length];
                for (int i = 0; i < cost.Length; i++)
                {
                    bp.cost[i] = new IngredientAmount { item = items[cost[i].item], count = cost[i].count };
                }

                Mesh rawMesh = ProceduralItemMeshGenerator.BuildBuildPieceMesh(type, out PbrMatId[] slots);
                Mesh mesh = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/Mesh_Build_{id}.asset");
                Material[] mats = ResolveMaterialArray(slots, pbrMats);
                bp.previewMesh = mesh;
                bp.placedPrefab = SaveBuildPrefab(id, type, mesh, mats, items);
                EditorUtility.SetDirty(bp);
                list.Add(bp);
            }

            Vector3 g3 = new Vector3(3f, 2.5f, 3f);
            Piece("Floor", "Wood Floor", BuildPieceType.Floor, true, g3, 0f, false, ("WoodLog", 2));
            Piece("Wall", "Wood Wall", BuildPieceType.Wall, true, g3, 0f, false, ("WoodLog", 2));
            Piece("Doorway", "Doorway", BuildPieceType.Doorway, true, g3, 0f, false, ("WoodLog", 2));
            Piece("Roof", "Wood Roof", BuildPieceType.Roof, true, g3, 2.45f, true, ("WoodLog", 2));
            Piece("Campfire", "Campfire", BuildPieceType.Campfire, false, g3, 0f, false, ("StickBundle", 3), ("FlintStone", 2));
            Piece("Workbench", "Workbench", BuildPieceType.Workbench, false, g3, 0f, false, ("WoodLog", 3), ("FlintStone", 2));
            Piece("RespawnBed", "Respawn Bed", BuildPieceType.RespawnBed, false, g3, 0f, false, ("WoodLog", 2), ("PlantFiber", 4));
            Piece("StorageChest", "Chest", BuildPieceType.StorageChest, false, g3, 0f, false, ("WoodLog", 3));
            Piece("SpikeTrap", "Spike Trap", BuildPieceType.SpikeTrap, false, g3, 0f, false, ("WoodLog", 2), ("IronIngot", 1));
            Piece("CropPlot", "Crop Plot", BuildPieceType.CropPlot, false, g3, 0f, false, ("WoodLog", 2), ("PlantFiber", 2));
            Piece("StoneSmelter", "Smelter", BuildPieceType.StoneSmelter, false, g3, 0f, false, ("FlintStone", 4), ("WoodLog", 2));

            return list.ToArray();
        }

        private static GameObject[] BuildResourceNodePrefabs(Dictionary<string, ItemDataSO> items, Dictionary<PbrMatId, Material> pbrMats)
        {
            GameObject MakeNode(string name, ResourceNodeKind kind, float hp, ItemDataSO primary, int pCount, ItemDataSO sec, int sCount, bool direct, Vector3 colliderCenter, Vector3 colliderSize, bool windSway)
            {
                string path = $"{Root}/Prefabs/Nodes/Node_{name}.prefab";
                var go = new GameObject($"Node_{name}");
                Mesh rawMesh = ProceduralItemMeshGenerator.BuildResourceNodeMesh(kind, out PbrMatId[] slots);
                Mesh mesh = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/Mesh_Node_{name}.asset");
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);
                BoxCollider col = go.AddComponent<BoxCollider>();
                col.center = colliderCenter;
                col.size = colliderSize;
                go.AddComponent<ResourceNode>().Configure(kind, hp, primary, pCount, sec, sCount, direct);
                if (windSway)
                {
                    go.AddComponent<WindSwayAnimation>().Configure(kind == ResourceNodeKind.PineTree ? 1.8f : 2.6f, 1.15f);
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                return saved;
            }

            return new[]
            {
                MakeNode("PineTree", ResourceNodeKind.PineTree, 55f, items["WoodLog"], 3, items["StickBundle"], 2, false, new Vector3(0, 2.6f, 0), new Vector3(1.1f, 5.2f, 1.1f), true),
                MakeNode("FlintBoulder", ResourceNodeKind.FlintBoulder, 45f, items["FlintStone"], 3, null, 0, false, new Vector3(0, 0.5f, 0), new Vector3(2.0f, 1.4f, 1.8f), false),
                MakeNode("IronVein", ResourceNodeKind.IronVein, 65f, items["IronOre"], 2, items["FlintStone"], 1, false, new Vector3(0, 0.65f, 0), new Vector3(2.2f, 1.5f, 2.0f), false),
                MakeNode("BerryBush", ResourceNodeKind.BerryBush, 20f, items["WildBerry"], 2, items["PlantFiber"], 2, true, new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1.1f, 1.4f), true),
                MakeNode("MushroomCluster", ResourceNodeKind.MushroomCluster, 15f, items["GlowMushroom"], 2, null, 0, true, new Vector3(0, 0.35f, 0), new Vector3(0.9f, 0.7f, 0.9f), false)
            };
        }

        private static GameObject BuildArticulatedBoarPrefab(ItemDataSO drop, Dictionary<PbrMatId, Material> pbrMats)
        {
            string path = $"{Root}/Prefabs/Creatures/Creature_WildBoar.prefab";
            var root = new GameObject("Creature_WildBoar");
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.65f, 0);
            col.radius = 0.52f;
            col.height = 1.3f;

            Transform CreatePart(string partName, Transform parent, Vector3 localPos, Mesh rawMesh, PbrMatId[] slots)
            {
                var part = new GameObject(partName);
                part.transform.SetParent(parent, false);
                part.transform.localPosition = localPos;
                Mesh mesh = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/Mesh_{partName}.asset");
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);
                return part.transform;
            }

            Transform torso = CreatePart("Boar_Torso", root.transform, new Vector3(0f, 0.65f, 0f), ProceduralItemMeshGenerator.BuildBoarTorso(out PbrMatId[] torsoSlots), torsoSlots);
            Transform head = CreatePart("Boar_Head", torso, new Vector3(0f, 0.06f, 0.55f), ProceduralItemMeshGenerator.BuildBoarHead(out PbrMatId[] headSlots), headSlots);

            Mesh legMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildBoarLeg(out PbrMatId[] legSlots), $"{Root}/Art/Meshes/Mesh_Boar_Leg.asset");
            Material[] legMats = ResolveMaterialArray(legSlots, pbrMats);
            Transform MakeLeg(string name, Vector3 pos)
            {
                var leg = new GameObject(name);
                leg.transform.SetParent(torso, false);
                leg.transform.localPosition = pos;
                leg.AddComponent<MeshFilter>().sharedMesh = legMesh;
                leg.AddComponent<MeshRenderer>().sharedMaterials = legMats;
                return leg.transform;
            }

            Transform legFL = MakeLeg("LegFL", new Vector3(-0.22f, -0.15f,  0.34f));
            Transform legFR = MakeLeg("LegFR", new Vector3( 0.22f, -0.15f,  0.34f));
            Transform legBL = MakeLeg("LegBL", new Vector3(-0.22f, -0.15f, -0.34f));
            Transform legBR = MakeLeg("LegBR", new Vector3( 0.22f, -0.15f, -0.34f));

            root.AddComponent<ProceduralCreatureAnimator>().Configure(torso, head, legFL, legFR, legBL, legBR, isBipedStalker: false);
            root.AddComponent<NightCreatureAI>().Configure(CreatureArchetype.WildBoar, 45f, 3.8f, 12f, drop, 2);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildArticulatedStalkerPrefab(ItemDataSO drop, Dictionary<PbrMatId, Material> pbrMats)
        {
            string path = $"{Root}/Prefabs/Creatures/Creature_ShadowStalker.prefab";
            var root = new GameObject("Creature_ShadowStalker");
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1.0f, 0);
            col.radius = 0.45f;
            col.height = 2.0f;

            Transform CreatePart(string partName, Transform parent, Vector3 localPos, Mesh rawMesh, PbrMatId[] slots)
            {
                var part = new GameObject(partName);
                part.transform.SetParent(parent, false);
                part.transform.localPosition = localPos;
                Mesh mesh = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/Mesh_{partName}.asset");
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);
                return part.transform;
            }

            Transform torso = CreatePart("Stalker_Torso", root.transform, new Vector3(0f, 1.28f, 0f), ProceduralItemMeshGenerator.BuildStalkerTorso(out PbrMatId[] torsoSlots), torsoSlots);
            Transform head = CreatePart("Stalker_Head", torso, new Vector3(0f, 0.46f, 0.08f), ProceduralItemMeshGenerator.BuildStalkerHead(out PbrMatId[] headSlots), headSlots);

            Mesh armMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildStalkerLimb(true, out PbrMatId[] armSlots), $"{Root}/Art/Meshes/Mesh_Stalker_Arm.asset");
            Material[] armMats = ResolveMaterialArray(armSlots, pbrMats);
            Mesh legMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildStalkerLimb(false, out PbrMatId[] legSlots), $"{Root}/Art/Meshes/Mesh_Stalker_Leg.asset");
            Material[] legMats = ResolveMaterialArray(legSlots, pbrMats);

            Transform MakeLimb(string name, Transform parent, Vector3 pos, Mesh m, Material[] ms)
            {
                var limb = new GameObject(name);
                limb.transform.SetParent(parent, false);
                limb.transform.localPosition = pos;
                limb.AddComponent<MeshFilter>().sharedMesh = m;
                limb.AddComponent<MeshRenderer>().sharedMaterials = ms;
                return limb.transform;
            }

            Transform armL = MakeLimb("ArmL", torso, new Vector3(-0.30f, 0.36f, 0.04f), armMesh, armMats);
            Transform armR = MakeLimb("ArmR", torso, new Vector3( 0.30f, 0.36f, 0.04f), armMesh, armMats);
            Transform legL = MakeLimb("LegL", root.transform, new Vector3(-0.14f, 0.90f, 0f), legMesh, legMats);
            Transform legR = MakeLimb("LegR", root.transform, new Vector3( 0.14f, 0.90f, 0f), legMesh, legMats);

            root.AddComponent<ProceduralCreatureAnimator>().Configure(torso, head, armL, armR, legL, legR, isBipedStalker: true);
            root.AddComponent<NightCreatureAI>().Configure(CreatureArchetype.ShadowStalker, 60f, 4.6f, 18f, drop, 1);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static ProjectileArrow BuildArrowProjectilePrefab(ItemDataSO arrowItem, Dictionary<PbrMatId, Material> pbrMats)
        {
            string path = $"{Root}/Prefabs/Items_World/Projectile_WoodArrow.prefab";
            var go = new GameObject("Projectile_WoodArrow");
            go.AddComponent<MeshFilter>().sharedMesh = arrowItem.itemMesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = arrowItem.worldPrefab.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            go.AddComponent<ProjectileArrow>();
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved.GetComponent<ProjectileArrow>();
        }

        private static GameObject SaveWorldItemPrefab(string id, ItemDataSO item, Mesh mesh, Material[] mats)
        {
            string path = $"{Root}/Prefabs/Items_World/World_{id}.prefab";
            var root = new GameObject($"World_{id}");
            var vis = new GameObject("Visual");
            vis.transform.SetParent(root.transform, false);
            vis.AddComponent<MeshFilter>().sharedMesh = mesh;
            vis.AddComponent<MeshRenderer>().sharedMaterials = mats;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.45f, 0.45f, 0.45f);
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.5f;
            WorldItemPickup pick = root.AddComponent<WorldItemPickup>();
            pick.Initialize(item, 1);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject SaveViewmodelPrefab(string id, Mesh mesh, Material[] mats)
        {
            string path = $"{Root}/Prefabs/Items_Viewmodel/Viewmodel_{id}.prefab";
            var root = new GameObject($"Viewmodel_{id}");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = mats;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject SaveBuildPrefab(string id, BuildPieceType type, Mesh mesh, Material[] mats, Dictionary<string, ItemDataSO> items)
        {
            string path = $"{Root}/Prefabs/BuildPieces/Build_{id}.prefab";
            var root = new GameObject($"Build_{id}");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = mats;

            if (type == BuildPieceType.Doorway)
            {
                BoxCollider left = root.AddComponent<BoxCollider>();
                left.center = new Vector3(-1.02f, 1.25f, 0f);
                left.size = new Vector3(0.96f, 2.5f, 0.24f);
                BoxCollider right = root.AddComponent<BoxCollider>();
                right.center = new Vector3(1.02f, 1.25f, 0f);
                right.size = new Vector3(0.96f, 2.5f, 0.24f);
            }
            else if (type == BuildPieceType.SpikeTrap)
            {
                BoxCollider trig = root.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.center = new Vector3(0f, 0.45f, 0f);
                trig.size = new Vector3(1.6f, 0.9f, 1.6f);
                root.AddComponent<SpikeTrapHazard>();
            }
            else
            {
                root.AddComponent<MeshCollider>();
            }

            if (type == BuildPieceType.Campfire)
            {
                var lightGo = new GameObject("FireLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                Light fireLight = lightGo.AddComponent<Light>();
                fireLight.type = LightType.Point;
                fireLight.color = new Color(1.0f, 0.56f, 0.18f);
                fireLight.range = 14f;
                fireLight.intensity = 3.8f;

                var psGo = new GameObject("FlameParticles");
                psGo.transform.SetParent(root.transform, false);
                psGo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = 0.65f;
                main.startSpeed = 1.4f;
                main.startSize = 0.20f;
                main.startColor = new Color(1f, 0.52f, 0.12f, 0.85f);

                Transform[] anchors = new Transform[3];
                for (int i = 0; i < 3; i++)
                {
                    var a = new GameObject($"GrillSlot_{i}");
                    a.transform.SetParent(root.transform, false);
                    a.transform.localPosition = new Vector3(-0.24f + i * 0.24f, 0.58f, 0f);
                    anchors[i] = a.transform;
                }
                root.AddComponent<CampfireStation>().Configure(fireLight, ps, anchors, 90f);
            }
            else if (type == BuildPieceType.Workbench)
            {
                root.AddComponent<WorkbenchStation>();
            }
            else if (type == BuildPieceType.RespawnBed)
            {
                root.AddComponent<RespawnBedStation>();
            }
            else if (type == BuildPieceType.StorageChest)
            {
                root.AddComponent<StorageChestStation>();
            }
            else if (type == BuildPieceType.CropPlot)
            {
                var plantGo = new GameObject("GrowingPlant");
                plantGo.transform.SetParent(root.transform, false);
                plantGo.transform.localPosition = new Vector3(0f, 0.34f, 0f);
                plantGo.AddComponent<MeshFilter>().sharedMesh = items["WildBerry"].itemMesh;
                plantGo.AddComponent<MeshRenderer>().sharedMaterials = items["WildBerry"].worldPrefab.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                root.AddComponent<CropPlotStation>().Configure(items["BerrySeed"], items["WildBerry"], plantGo.transform);
            }
            else if (type == BuildPieceType.StoneSmelter)
            {
                root.AddComponent<SmelterStation>().Configure(items["IronOre"], items["IronIngot"]);
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static VolumeProfile BuildPostProcessProfile()
        {
            string path = Root + "/Config/EmberIsle_PostProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.42f);
            bloom.scatter.Override(0.65f);

            if (!profile.TryGet(out ColorAdjustments colorAdj)) colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.12f);
            colorAdj.contrast.Override(12f);
            colorAdj.saturation.Override(6f);

            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.38f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void BuildMainScene(
            Material terrainMat, Material waterMat, Material skyboxMat, Material ghostValidMat, Material ghostInvalidMat,
            Dictionary<PbrMatId, Material> pbrMats,
            VitalsEventChannelSO vitalsEv, TimeEventChannelSO timeEv, InteractionPromptEventChannelSO promptEv,
            StringEventChannelSO toastEv, NarrativeEventChannelSO narrativeEv,
            GameFeelConfigSO feelConfig, SurvivalModeConfigSO[] modes,
            Dictionary<string, ItemDataSO> items, CraftingRecipeSO[] recipes, BuildPieceDataSO[] buildPieces,
            GameObject[] nodePrefabs, GameObject boarPrefab, GameObject stalkerPrefab,
            ProjectileArrow arrowPrefab, Mesh fpArmsMesh, Material[] fpArmMats,
            VolumeProfile volumeProfile, RenderTexture previewRt)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = skyboxMat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0072f;

            // Sun Light
            var sunGo = new GameObject("SunLight");
            Light sunLight = sunGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.shadows = LightShadows.Soft;
            sunLight.intensity = 1.35f;
            RenderSettings.sun = sunLight;

            // Global URP Post-Processing Volume & Reflection Probe
            var volumeGo = new GameObject("GlobalPostProcessVolume");
            Volume vol = volumeGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            var probeGo = new GameObject("IslandReflectionProbe");
            probeGo.transform.position = new Vector3(0f, 12f, 0f);
            ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(220f, 80f, 220f);

            // Island Terrain (High-res smooth Triplanar PBR)
            var islandGo = new GameObject("EmberIsle_Terrain");
            Mesh islandMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildIslandTerrainMesh(), Root + "/Art/Meshes/Mesh_EmberIsle_Terrain.asset");
            islandGo.AddComponent<MeshFilter>().sharedMesh = islandMesh;
            islandGo.AddComponent<MeshRenderer>().sharedMaterial = terrainMat;
            islandGo.AddComponent<MeshCollider>().sharedMesh = islandMesh;

            // Batched Wind-Swaying Meadow Grass & Fern Field
            var grassGo = new GameObject("EmberIsle_GrassField");
            Mesh grassMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildIslandGrassFieldMesh(out PbrMatId[] grassSlots), Root + "/Art/Meshes/Mesh_EmberIsle_GrassField.asset");
            grassGo.AddComponent<MeshFilter>().sharedMesh = grassMesh;
            grassGo.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(grassSlots, pbrMats);

            // Realistic Multi-Wave Ocean
            var oceanGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            oceanGo.name = "EmberIsle_Ocean";
            oceanGo.transform.position = new Vector3(0f, 0.0f, 0f);
            oceanGo.transform.localScale = new Vector3(45f, 1f, 45f);
            oceanGo.GetComponent<Renderer>().sharedMaterial = waterMat;
            Object.DestroyImmediate(oceanGo.GetComponent<Collider>());

            // Player FPS Rig + First-Person Sculpted Arms
            float spawnY = ProceduralItemMeshGenerator.SampleIslandHeight(0f, -26f) + 1.2f;
            var playerGo = new GameObject("Player_FPS");
            playerGo.transform.position = new Vector3(0f, spawnY, -26f);
            CharacterController cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 0.92f, 0f);

            var camPivot = new GameObject("CameraPivot");
            camPivot.transform.SetParent(playerGo.transform, false);
            camPivot.transform.localPosition = new Vector3(0f, 1.62f, 0f);

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camPivot.transform, false);
            Camera mainCam = camGo.AddComponent<Camera>();
            mainCam.nearClipPlane = 0.08f;
            mainCam.farClipPlane = 380f;
            mainCam.fieldOfView = 72f;
            UniversalAdditionalCameraData camData = camGo.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            CinemachineImpulseSource impulse = camGo.AddComponent<CinemachineImpulseSource>();

            var armsPivot = new GameObject("FirstPersonArmsRoot");
            armsPivot.transform.SetParent(camGo.transform, false);
            armsPivot.transform.localPosition = new Vector3(0.30f, -0.25f, 0.50f);

            var armsMeshGo = new GameObject("ArmsMesh");
            armsMeshGo.transform.SetParent(armsPivot.transform, false);
            armsMeshGo.AddComponent<MeshFilter>().sharedMesh = fpArmsMesh;
            armsMeshGo.AddComponent<MeshRenderer>().sharedMaterials = fpArmMats;

            var handSocket = new GameObject("ViewmodelHandSocket");
            handSocket.transform.SetParent(armsPivot.transform, false);

            var torchLightGo = new GameObject("HeldTorchLight");
            torchLightGo.transform.SetParent(handSocket.transform, false);
            torchLightGo.transform.localPosition = new Vector3(0f, 0.25f, 0.1f);
            Light torchLight = torchLightGo.AddComponent<Light>();
            torchLight.type = LightType.Point;
            torchLight.color = new Color(1.0f, 0.56f, 0.18f);
            torchLight.range = 13f;
            torchLight.enabled = false;

            playerGo.AddComponent<PlayerInputReader>();
            playerGo.AddComponent<FirstPersonController>().Configure(camPivot.transform, feelConfig, impulse);
            ViewmodelRigController vmRig = playerGo.AddComponent<ViewmodelRigController>();
            vmRig.Configure(handSocket.transform, armsPivot.transform, torchLight, feelConfig);
            playerGo.AddComponent<BaseBuildingController>().Configure(camGo.transform, buildPieces, ghostValidMat, ghostInvalidMat);
            playerGo.AddComponent<PlayerSurvivalController>().Configure(camGo.transform, vmRig, feelConfig, vitalsEv, toastEv, items["WoodArrow"], arrowPrefab);
            playerGo.AddComponent<PlayerInteractionController>().Configure(camGo.transform, promptEv);

            // Managers
            var managersGo = new GameObject("_Managers");
            managersGo.AddComponent<AudioManager>().Configure(feelConfig);
            managersGo.AddComponent<ImpactVfxManager>();
            managersGo.AddComponent<DayNightController>().Configure(sunLight, skyboxMat, timeEv, toastEv);
            managersGo.AddComponent<WorldSpawnerDirector>().Configure(stalkerPrefab, boarPrefab);

            ItemDataSO[] allItemsArr = new List<ItemDataSO>(items.Values).ToArray();
            TextAsset inkAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Narrative/emberisle_story.ink");
            managersGo.AddComponent<NarrativeManager>().ConfigureRuntime(inkAsset, narrativeEv, allItemsArr);

            ItemDataSO[] starterKit =
            {
                items["StoneAxe"],
                items["Torch"],
                items["WaterFlask"],
                items["WildBerry"],
                items["CastawayJournal"],
                items["StickBundle"]
            };
            managersGo.AddComponent<GameSessionManager>().Configure(modes, starterKit);

            // Starter Beach Campfire & Relics
            PlacePrefabOnTerrain(buildPieces[4].placedPrefab, new Vector3(3.2f, 0f, -23.5f), 0f);
            PlaceNarrativeMarker("CastawayJournal_Relic", items["CastawayJournal"].worldPrefab, new Vector3(-2.4f, 0f, -24.5f), "castaway_journal_1", "Read Washed-Ashore Journal", "Act I Lore");
            PlaceNarrativeMarker("CoastalRadio_Transceiver", items["RadioBattery"].worldPrefab, new Vector3(16f, 0f, 18f), "coastal_radio_log", "Inspect Coastal Radio Relay", "Act II Lore");
            PlaceAncientConduit(new Vector3(-18f, 0f, 22f), pbrMats, items["AncientShard"].worldPrefab);

            // Scatter Starter Pickups on Beach
            SpawnWorldPickup(items["StickBundle"], new Vector3(2.2f, 0f, -28f));
            SpawnWorldPickup(items["StickBundle"], new Vector3(-3.0f, 0f, -28.5f));
            SpawnWorldPickup(items["FlintStone"], new Vector3(4.5f, 0f, -26.5f));
            SpawnWorldPickup(items["FlintStone"], new Vector3(-4.2f, 0f, -25.0f));
            SpawnWorldPickup(items["PlantFiber"], new Vector3(1.2f, 0f, -21.0f));
            SpawnWorldPickup(items["RadioBattery"], new Vector3(18f, 0f, 19.5f));

            // Biome Resource Clusters (48 natural nodes)
            var rng = new System.Random(2026);
            for (int i = 0; i < 48; i++)
            {
                float x = Mathf.Lerp(-48f, 48f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-16f, 46f, (float)rng.NextDouble());
                float h = ProceduralItemMeshGenerator.SampleIslandHeight(x, z);
                if (h < 1.2f) continue;

                int idx = h > 5.0f ? (i % 2 == 0 ? 2 : 1) : (i % 5 == 0 ? 3 : (i % 7 == 0 ? 4 : 0));
                PlacePrefabOnTerrain(nodePrefabs[idx], new Vector3(x, 0f, z), (float)rng.NextDouble() * 360f);
            }

            // Craggy Coastal Granite Outcrops
            Mesh outcropMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildCoastalRockOutcropMesh(out PbrMatId[] outcropSlots), Root + "/Art/Meshes/Mesh_Coastal_Outcrop.asset");
            Material[] outcropMats = ResolveMaterialArray(outcropSlots, pbrMats);
            for (int r = 0; r < 14; r++)
            {
                float ang = (r / 14f) * Mathf.PI * 2f;
                float rad = 36f + (r % 3) * 8f;
                float rx = Mathf.Cos(ang) * rad;
                float rz = Mathf.Sin(ang) * rad;
                if (Vector2.Distance(new Vector2(rx, rz), new Vector2(0f, -26f)) < 11f) continue;
                float ry = ProceduralItemMeshGenerator.SampleIslandHeight(rx, rz);
                var rockGo = new GameObject($"CoastalRockOutcrop_{r}");
                rockGo.transform.SetPositionAndRotation(new Vector3(rx, ry - 0.35f, rz), Quaternion.Euler(0f, r * 47f, 0f));
                rockGo.transform.localScale = Vector3.one * (0.9f + (r % 3) * 0.35f);
                rockGo.AddComponent<MeshFilter>().sharedMesh = outcropMesh;
                rockGo.AddComponent<MeshRenderer>().sharedMaterials = outcropMats;
                rockGo.AddComponent<MeshCollider>().sharedMesh = outcropMesh;
            }

            // Articulated Wild Boars in Pine Forest
            PlacePrefabOnTerrain(boarPrefab, new Vector3(-9f, 0f, -4f), 40f);
            PlacePrefabOnTerrain(boarPrefab, new Vector3(11f, 0f, 4f), 190f);
            PlacePrefabOnTerrain(boarPrefab, new Vector3(-4f, 0f, 16f), 115f);
            PlacePrefabOnTerrain(boarPrefab, new Vector3(16f, 0f, -9f), 260f);

            // UI Canvas + 3D Item Preview Studio
            EmberIsleUiSceneBuilder.BuildGameCanvasAndPreviewStudio(vitalsEv, timeEv, promptEv, toastEv, narrativeEv, recipes, previewRt);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void PlacePrefabOnTerrain(GameObject prefab, Vector3 xz, float yaw)
        {
            if (prefab == null) return;
            float y = ProceduralItemMeshGenerator.SampleIslandHeight(xz.x, xz.z);
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetPositionAndRotation(new Vector3(xz.x, y, xz.z), Quaternion.Euler(0f, yaw, 0f));
        }

        private static void SpawnWorldPickup(ItemDataSO item, Vector3 xz)
        {
            if (item == null || item.worldPrefab == null) return;
            float y = ProceduralItemMeshGenerator.SampleIslandHeight(xz.x, xz.z) + 0.4f;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(item.worldPrefab);
            inst.transform.position = new Vector3(xz.x, y, xz.z);
        }

        private static void PlaceNarrativeMarker(string name, GameObject visualPrefab, Vector3 xz, string knot, string prompt, string sub)
        {
            float y = ProceduralItemMeshGenerator.SampleIslandHeight(xz.x, xz.z) + 0.5f;
            var go = new GameObject(name);
            go.transform.position = new Vector3(xz.x, y, xz.z);
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.2f, 1.2f, 1.2f);
            if (visualPrefab != null)
            {
                MeshFilter mf = visualPrefab.GetComponentInChildren<MeshFilter>();
                MeshRenderer mr = visualPrefab.GetComponentInChildren<MeshRenderer>();
                if (mf != null && mr != null)
                {
                    go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
                }
            }
            go.AddComponent<JournalRelicInteractable>().Configure(knot, prompt, sub);
        }

        private static void PlaceAncientConduit(Vector3 xz, Dictionary<PbrMatId, Material> pbrMats, GameObject shardPrefab)
        {
            float y = ProceduralItemMeshGenerator.SampleIslandHeight(xz.x, xz.z);
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(Vector3.zero, new Vector3(0, 0.55f, 0), 1.85f, 1.65f, 12, PbrMatId.StoneFlint);
            mb.AddSmoothCylinder(new Vector3(0, 0.55f, 0), new Vector3(0, 4.3f, 0), 0.72f, 0.36f, 12, PbrMatId.StoneFlint);
            mb.AddBeveledBlade(new Vector3(0, 4.95f, 0), Quaternion.identity, 0.85f, 0.42f, 0.06f, 0.42f, 0.06f, PbrMatId.CrystalConduit);
            Mesh mesh = SaveMeshAsset(mb.Build("Mesh_AncientConduit", out PbrMatId[] slots), Root + "/Art/Meshes/Mesh_AncientConduit.asset");

            var go = new GameObject("AncientConduit_Shrine");
            go.transform.position = new Vector3(xz.x, y, xz.z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<JournalRelicInteractable>().Configure("ancient_conduit_gate", "Activate Ancient Conduit", "Act III Finale Choice");

            if (shardPrefab != null)
            {
                GameObject shard = (GameObject)PrefabUtility.InstantiatePrefab(shardPrefab);
                shard.transform.position = new Vector3(xz.x + 2.4f, y + 0.6f, xz.z - 1.5f);
            }
        }

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static Mesh SaveMeshAsset(Mesh mesh, string path)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static RenderTexture CreateOrLoadRenderTexture(string path)
        {
            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt != null) return rt;
            rt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            AssetDatabase.CreateAsset(rt, path);
            return rt;
        }

        private static Material CreateOrUpdateShaderMaterial(string path, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateGhostMaterial(string path, Color color)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
