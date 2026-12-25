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
    [InitializeOnLoad]
    public static class EmberIsleProjectBuilder
    {
        private const string Root = "Assets/_Project";
        private const string TexRoot = Root + "/Art/Textures/PBR";
        private const string ScenePath = Root + "/Scenes/EmberIsle_Main.unity";
        private const string BuildVersionKey = "EmberIsle_VisualBuildVersion";
        private const string CurrentBuildVersion = "EmberIsle_Stage4_OpenWorld8km_MarchingCubes_v32b";

        static EmberIsleProjectBuilder()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorPrefs.GetString(BuildVersionKey, string.Empty) == CurrentBuildVersion) return;

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (EditorPrefs.GetString(BuildVersionKey, string.Empty) == CurrentBuildVersion) return;
                EditorPrefs.SetString(BuildVersionKey, CurrentBuildVersion);
                BuildAll();
            };
        }

        public static void BuildAllFromCli()
        {
            BuildAll();
        }

        [MenuItem("EmberIsle/Test/Open Character Creator")]
        public static void OpenCharacterCreatorForTestMenu()
        {
            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            if (session != null) session.OpenCharacterCreationForTest();
            else Debug.LogWarning("[EmberIsleProjectBuilder] Enter Play Mode to test the Character Creator.");
        }

        [MenuItem("EmberIsle/Rebuild All Assets & Main Scene")]
        public static void BuildAll()
        {
            EditorPrefs.SetString(BuildVersionKey, CurrentBuildVersion);
            EnsureFolders();
            AssetDatabase.Refresh();
            ConfigureUrpQualitySettings();

            // 1. Import PBR & VFX textures cleanly and build Material Library
            Dictionary<PbrMatId, Material> pbrMats = BuildPbrMaterialLibrary();
            EmberIsleAssetImporter.ConfigureMusicImporters();
            EmberIsleAssetImporter.ConfigureCharacterImporters(pbrMats, out GameObject masterCharFbx, out GameObject fpArmsFbx);
            EmberIsleAssetImporter.BuildOrUpdateAnimatorControllers(masterCharFbx, fpArmsFbx, out RuntimeAnimatorController survivor3PCtrl, out RuntimeAnimatorController fpArmsCtrl);
            Cubemap studioCubemap = LoadOrCreateStudioCubemap();
            Material terrainMat = BuildTerrainPbrMaterial();
            Material waterMat = BuildWaterMaterial();
            Material skyboxMat = CreateOrUpdateShaderMaterial(Root + "/Art/Materials/Mat_EmberIsle_Sky.mat", "Skybox/Procedural");
            if (skyboxMat != null)
            {
                skyboxMat.SetFloat("_SunSize", 0.032f);
                skyboxMat.SetFloat("_SunSizeConvergence", 7.5f);
                skyboxMat.SetFloat("_AtmosphereThickness", 0.95f);
                skyboxMat.SetFloat("_Exposure", 1.15f);
                EditorUtility.SetDirty(skyboxMat);
            }

            Material ghostValidMat = CreateGhostMaterial(Root + "/Art/Materials/Mat_GhostValid.mat", new Color(0.20f, 0.92f, 0.55f, 0.42f));
            Material ghostInvalidMat = CreateGhostMaterial(Root + "/Art/Materials/Mat_GhostInvalid.mat", new Color(0.95f, 0.24f, 0.24f, 0.42f));
            Material blueprintSiteMat = CreateGhostMaterial(Root + "/Art/Materials/Mat_BlueprintSite.mat", new Color(0.22f, 0.76f, 0.98f, 0.46f));

            Material fxFlameMat = CreateParticleMaterial(Root + "/Art/Materials/Mat_FX_Flame.mat", "FX_FlameSoft", additive: true);
            Material fxSmokeMat = CreateParticleMaterial(Root + "/Art/Materials/Mat_FX_Smoke.mat", "FX_SmokePuff", additive: false);
            Material fxSparkMat = CreateParticleMaterial(Root + "/Art/Materials/Mat_FX_Spark.mat", "FX_SparkEmber", additive: true);

            // 2. Event Channels & Configs
            var vitalsEv = CreateOrLoadAsset<VitalsEventChannelSO>(Root + "/Config/Events/Ev_Vitals.asset");
            var timeEv = CreateOrLoadAsset<TimeEventChannelSO>(Root + "/Config/Events/Ev_Time.asset");
            var promptEv = CreateOrLoadAsset<InteractionPromptEventChannelSO>(Root + "/Config/Events/Ev_InteractPrompt.asset");
            var toastEv = CreateOrLoadAsset<StringEventChannelSO>(Root + "/Config/Events/Ev_Toast.asset");
            var narrativeEv = CreateOrLoadAsset<NarrativeEventChannelSO>(Root + "/Config/Events/Ev_Narrative.asset");
            var itemToastEv = CreateOrLoadAsset<ItemToastEventChannelSO>(Root + "/Config/Events/Ev_ItemToast.asset");
            var worldBadgeEv = CreateOrLoadAsset<WorldBadgeEventChannelSO>(Root + "/Config/Events/Ev_WorldBadge.asset");
            var invSnapEv = CreateOrLoadAsset<InventorySnapshotEventChannelSO>(Root + "/Config/Events/Ev_InventorySnapshot.asset");
            var craftReqEv = CreateOrLoadAsset<CraftRequestEventChannelSO>(Root + "/Config/Events/Ev_CraftRequest.asset");
            var invActEv = CreateOrLoadAsset<InventoryActionEventChannelSO>(Root + "/Config/Events/Ev_InventoryAction.asset");
            var buildStateEv = CreateOrLoadAsset<BuildModeStateEventChannelSO>(Root + "/Config/Events/Ev_BuildModeState.asset");
            var selectPieceEv = CreateOrLoadAsset<IntEventChannelSO>(Root + "/Config/Events/Ev_SelectBuildPiece.asset");
            var charProfileEv = CreateOrLoadAsset<CharacterProfileEventChannelSO>(Root + "/Config/Events/Ev_CharacterProfile.asset");
            var confirmCharEv = CreateOrLoadAsset<CharacterProfileEventChannelSO>(Root + "/Config/Events/Ev_ConfirmCharacter.asset");
            var creatorStateEv = CreateOrLoadAsset<CharacterCreatorStateEventChannelSO>(Root + "/Config/Events/Ev_CharacterCreatorState.asset");
            var cookingPotSnapEv = CreateOrLoadAsset<CookingPotSnapshotEventChannelSO>(Root + "/Config/Events/Ev_CookingPotSnapshot.asset");
            var cookingPotActEv = CreateOrLoadAsset<CookingPotActionEventChannelSO>(Root + "/Config/Events/Ev_CookingPotAction.asset");
            var chestSnapEv = CreateOrLoadAsset<StorageChestSnapshotEventChannelSO>(Root + "/Config/Events/Ev_ChestSnapshot.asset");
            var chestActEv = CreateOrLoadAsset<StorageChestActionEventChannelSO>(Root + "/Config/Events/Ev_ChestAction.asset");
            var gfxSnapEv = CreateOrLoadAsset<GraphicsSettingsSnapshotEventChannelSO>(Root + "/Config/Events/Ev_GraphicsSettingsSnapshot.asset");
            var gfxActEv = CreateOrLoadAsset<GraphicsSettingsActionEventChannelSO>(Root + "/Config/Events/Ev_GraphicsSettingsAction.asset");
            var radialSnapEv = CreateOrLoadAsset<RadialWheelSnapshotEventChannelSO>(Root + "/Config/Events/Ev_RadialWheelSnapshot.asset");
            var radialSelEv = CreateOrLoadAsset<RadialWheelSelectionEventChannelSO>(Root + "/Config/Events/Ev_RadialWheelSelection.asset");
            var radialConfig = CreateOrLoadAsset<RadialMenuConfigSO>(Root + "/Config/Config_RadialMenu.asset");
            var charProfile = BuildCharacterProfileAsset();
            var feelConfig = BuildGameFeelConfigAsset();

            UiSpriteSet uiSprites = BuildUiSprites();

            SurvivalModeConfigSO[] modes = BuildModes();

            // 3. All 133 Bespoke Realistic 3D Items & Baked 3D PBR Sprite Icons
            Dictionary<string, ItemDataSO> items = BuildAll33Items(pbrMats, fxFlameMat, fxSmokeMat, fxSparkMat);
            AssetDatabase.SaveAssets();
            ItemIconBaker.BakeIcons(items.Values);

            // 4. All 22 Crafting Recipes
            CraftingRecipeSO[] recipes = BuildAll22Recipes(items);

            // 5. All 14 Build Pieces + Multi-Material Prefabs (incl. interactive CookingPot & 16-slot StorageChest)
            BuildPieceDataSO[] buildPieces = BuildAll13BuildPieces(items, recipes, pbrMats, fxFlameMat, fxSmokeMat, fxSparkMat, itemToastEv, cookingPotSnapEv, cookingPotActEv, chestSnapEv, chestActEv);

            // 5B. Boat Prefabs (WoodenRaft & ExplorerSailboat)
            GameObject woodenRaftPrefab = BuildBoatPrefab("Boat_WoodenRaft", "BOAT_WoodenRaft", BoatKind.WoodenRaft, items["WoodenRaft"], 4, "Raft Supply Crate", pbrMats, fxFlameMat, chestSnapEv, chestActEv);
            GameObject explorerSailboatPrefab = BuildBoatPrefab("Boat_ExplorerSailboat", "BOAT_ExplorerSailboat", BoatKind.ExplorerSailboat, items["ExplorerSailboat"], 12, "Sailboat Cargo Hold", pbrMats, fxFlameMat, chestSnapEv, chestActEv);

            // 6. Resource Nodes, Articulated Creatures, Arrow Projectile, Death Pouch, First-Person Arms
            GameObject[] nodePrefabs = BuildResourceNodePrefabs(items, pbrMats);
            GameObject boarPrefab = BuildArticulatedBoarPrefab(items["RawMeat"], pbrMats);
            GameObject stalkerPrefab = BuildArticulatedStalkerPrefab(items["AncientShard"], pbrMats);
            ProjectileArrow arrowPrefab = BuildArrowProjectilePrefab(items["WoodArrow"], pbrMats);
            GameObject deathPouchPrefab = BuildDeathPouchPrefab(pbrMats);
            DeleteLegacyAssetIfExists(Root + "/Art/Meshes/Mesh_FirstPerson_Arms.asset");
            for (int b = 0; b < 4; b++) DeleteLegacyAssetIfExists($"{Root}/Art/Meshes/Mesh_Character_Body_{b}.asset");
            for (int h = 0; h < 8; h++) DeleteLegacyAssetIfExists($"{Root}/Art/Meshes/Mesh_Character_Hair_{h}.asset");
            for (int f = 1; f <= 3; f++) DeleteLegacyAssetIfExists($"{Root}/Art/Meshes/Mesh_Character_FacialHair_{f}.asset");
            for (int a = 1; a <= 3; a++) DeleteLegacyAssetIfExists($"{Root}/Art/Meshes/Mesh_Character_Accessory_{a}.asset");
            if (masterCharFbx == null || fpArmsFbx == null)
            {
                Debug.LogError("[EmberIsleProjectBuilder] Missing Blender character FBX assets (CHAR_Survivor_Master / CHAR_Survivor_FPArms).");
            }

            Mesh fpArmsMesh = null;
            Material[] fpArmMats = null;
            var bodyMeshes = new Mesh[4];
            var bodyMatsPerPreset = new Material[4][];
            var hairMeshes = new Mesh[8];
            var hairMatsPerStyle = new Material[8][];
            var facialHairMeshes = new Mesh[3];
            var facialHairMatsPerStyle = new Material[3][];
            var accessoryMeshes = new Mesh[3];
            var accessoryMatsPerStyle = new Material[3][];

            // 7. URP ACES Post-Processing Volume Profile & Preview RenderTextures
            VolumeProfile volumeProfile = BuildPostProcessProfile();
            RenderTexture previewRt = CreateOrLoadRenderTexture(Root + "/Art/RT_ItemPreview.renderTexture");
            RenderTexture toastPreviewRt = CreateOrLoadRenderTexture(Root + "/Art/RT_ToastPreview.renderTexture");
            RenderTexture charPreviewRt = CreateOrLoadRenderTexture(Root + "/Art/RT_CharacterPreview.renderTexture", 512, 768);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 8. Build Main Scene via EditorSceneManager
            BuildMainScene(
                terrainMat, waterMat, skyboxMat, ghostValidMat, ghostInvalidMat, blueprintSiteMat, pbrMats,
                fxFlameMat, fxSmokeMat, fxSparkMat,
                vitalsEv, timeEv, promptEv, toastEv, narrativeEv, itemToastEv, worldBadgeEv,
                invSnapEv, craftReqEv, invActEv, buildStateEv, selectPieceEv,
                charProfile, charProfileEv, confirmCharEv, creatorStateEv,
                feelConfig, modes, items, recipes, buildPieces,
                nodePrefabs, boarPrefab, stalkerPrefab, arrowPrefab, deathPouchPrefab,
                fpArmsMesh, fpArmMats,
                bodyMeshes, bodyMatsPerPreset, hairMeshes, hairMatsPerStyle, facialHairMeshes, facialHairMatsPerStyle, accessoryMeshes, accessoryMatsPerStyle,
                volumeProfile, previewRt, toastPreviewRt, charPreviewRt, uiSprites,
                masterCharFbx, fpArmsFbx, survivor3PCtrl, fpArmsCtrl, studioCubemap,
                cookingPotSnapEv, cookingPotActEv,
                radialConfig, radialSnapEv, radialSelEv,
                chestSnapEv, chestActEv, woodenRaftPrefab, explorerSailboatPrefab,
                gfxSnapEv, gfxActEv);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EmberIsleProjectBuilder] Completed 6-Region Mega-Island rebuild (370x370m): Castaway Cove, Whispering Pines, Shipwreck Reef, Emerald Lagoon, Signal Cliffs, Ashen Caldera.");
        }

        private static void ConfigureUrpQualitySettings()
        {
            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (rpAsset != null)
            {
                var so = new SerializedObject(rpAsset);
                SetInt(so, "m_RequireDepthTexture", 1);
                SetInt(so, "m_RequireOpaqueTexture", 1);
                SetInt(so, "m_SupportsHDR", 1);
                SetInt(so, "m_ColorGradingMode", 1); // HDR ACES
                SetInt(so, "m_MainLightShadowmapResolution", 4096);
                SetInt(so, "m_AdditionalLightsShadowmapResolution", 2048);
                SetInt(so, "m_AdditionalLightsShadowResolutionTierHigh", 512);
                SetInt(so, "m_AdditionalLightsShadowResolutionTierMedium", 512);
                SetInt(so, "m_AdditionalLightsShadowResolutionTierLow", 256);
                SetInt(so, "m_AdditionalLightShadowsSupported", 1);
                SetFloat(so, "m_ShadowDistance", 120f);
                SetInt(so, "m_ShadowCascadeCount", 4);
                SetVec3(so, "m_Cascade4Split", new Vector3(0.08f, 0.22f, 0.48f));
                SetInt(so, "m_SoftShadowQuality", 3);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rpAsset);
            }

            Object[] rendererSubs = AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset");
            if (rendererSubs != null)
            {
                for (int i = 0; i < rendererSubs.Length; i++)
                {
                    Object sub = rendererSubs[i];
                    if (sub == null || sub.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                    var so = new SerializedObject(sub);
                    SerializedProperty activeProp = so.FindProperty("m_Active");
                    if (activeProp != null) activeProp.boolValue = true;
                    SetFloat(so, "m_Settings.Intensity", 0.78f);
                    SetFloat(so, "m_Settings.DirectLightingStrength", 0.25f);
                    SetFloat(so, "m_Settings.Radius", 0.58f);
                    SetInt(so, "m_Settings.Samples", 2);
                    SetInt(so, "m_Settings.BlurQuality", 1);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(sub);
                }
            }
        }

        private static void SetInt(SerializedObject so, string prop, int val)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.intValue = val;
        }

        private static void SetFloat(SerializedObject so, string prop, float val)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.floatValue = val;
        }

        private static void SetVec3(SerializedObject so, string prop, Vector3 val)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.vector3Value = val;
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                Root,
                Root + "/Art",
                Root + "/Art/Materials",
                Root + "/Art/Meshes",
                Root + "/Art/Meshes/Character",
                Root + "/Art/Meshes/Items",
                Root + "/Art/Textures",
                Root + "/Art/UI",
                Root + "/Art/UI/ItemIcons",
                TexRoot,
                Root + "/Config",
                Root + "/Config/Events",
                Root + "/Config/Modes",
                Root + "/Config/Items",
                Root + "/Config/Recipes",
                Root + "/Config/BuildPieces",
                Root + "/Prefabs",
                Root + "/Prefabs/Character",
                Root + "/Prefabs/Items_World",
                Root + "/Prefabs/Items_Viewmodel",
                Root + "/Prefabs/BuildPieces",
                Root + "/Prefabs/Boats",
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
                mat.enableInstancing = true;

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
                    mat.SetTexture("_OcclusionMap", msk);
                    mat.SetFloat("_OcclusionStrength", 0.92f);
                    mat.EnableKeyword("_OCCLUSIONMAP");
                }

                if (emission != default && emission.maxColorComponent > 0.01f)
                {
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    mat.SetColor("_EmissionColor", emission);
                    mat.EnableKeyword("_EMISSION");
                }
                else
                {
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                    mat.SetColor("_EmissionColor", Color.black);
                    mat.DisableKeyword("_EMISSION");
                }

                EditorUtility.SetDirty(mat);
                dict[id] = mat;
                return mat;
            }

            MakePbr(PbrMatId.BarkPine, "Bark_Pine", Color.white, 1.45f, 0.22f);
            MakePbr(PbrMatId.WoodTimber, "Wood_Timber", Color.white, 1.22f, 0.28f);
            MakePbr(PbrMatId.StoneFlint, "Stone_Flint", Color.white, 1.42f, 0.28f);
            MakePbr(PbrMatId.IronForged, "Iron_Forged", Color.white, 0.98f, 0.56f);
            MakePbr(PbrMatId.IronOre, "Iron_Ore", Color.white, 1.38f, 0.48f);
            MakePbr(PbrMatId.FoliagePine, "Foliage_Pine", Color.white, 1.18f, 0.26f);
            MakePbr(PbrMatId.LeatherFabric, "Leather_Fabric", new Color(0.46f, 0.30f, 0.19f, 1f), 1.05f, 0.34f);
            MakePbr(PbrMatId.MeatRaw, "Meat_Raw", Color.white, 1.08f, 0.46f);
            MakePbr(PbrMatId.MeatCooked, "Meat_Cooked", Color.white, 1.18f, 0.34f);
            MakePbr(PbrMatId.MeatBurnt, "Meat_Burnt", Color.white, 1.32f, 0.18f);
            MakePbr(PbrMatId.SkinBoar, "Skin_Boar", Color.white, 1.28f, 0.30f);
            MakePbr(PbrMatId.SkinStalker, "Skin_Stalker", Color.white, 1.30f, 0.62f);
            Material skinHumanMat = MakePbr(PbrMatId.SkinHuman, "Skin_Human", new Color(0.87f, 0.68f, 0.54f, 1f), 0.06f, 0.82f);
            skinHumanMat.mainTextureScale = new Vector2(3f, 3f);
            skinHumanMat.SetFloat("_OcclusionStrength", 0.25f);
            MakePbr(PbrMatId.CrystalConduit, "Crystal_Conduit", Color.white, 1.1f, 0.90f, new Color(0.15f, 0.95f, 0.88f) * 1.45f);
            MakePbr(PbrMatId.BerryOrganic, "Berry_Organic", Color.white, 0.95f, 0.40f);
            MakePbr(PbrMatId.TerrainGrass, "Terrain_Grass", Color.white, 1.18f, 0.22f);
            MakePbr(PbrMatId.ForestFloor, "Terrain_ForestFloor", Color.white, 1.24f, 0.24f);
            MakePbr(PbrMatId.SoilWet, "Soil_Wet", Color.white, 1.18f, 0.66f);
            MakePbr(PbrMatId.FishScale, "Fish_Scale", Color.white, 1.10f, 0.62f);
            MakePbr(PbrMatId.FishSilverScale, "Fish_SilverScale", Color.white, 1.15f, 0.72f);
            MakePbr(PbrMatId.FishReefStripe, "Fish_ReefStripe", Color.white, 1.05f, 0.62f);
            MakePbr(PbrMatId.FishSpottedSkin, "Fish_SpottedSkin", Color.white, 1.08f, 0.58f);
            MakePbr(PbrMatId.CrustaceanShell, "Crustacean_Shell", Color.white, 1.24f, 0.54f);
            MakePbr(PbrMatId.CephalopodWetSkin, "Cephalopod_WetSkin", Color.white, 1.12f, 0.78f);
            MakePbr(PbrMatId.FishEyeGloss, "Fish_EyeGloss", Color.white, 0.35f, 0.94f);
            Material tunicMat = MakePbr(PbrMatId.ClothTunic, "Cloth_Woven", Color.white, 0.52f, 0.34f);
            tunicMat.mainTextureScale = new Vector2(2f, 2f);
            Material trousersMat = MakePbr(PbrMatId.ClothTrousers, "Cloth_Woven", Color.white, 0.55f, 0.32f);
            trousersMat.mainTextureScale = new Vector2(2f, 2f);
            MakePbr(PbrMatId.HairMat, "Hair_Strand", new Color(0.24f, 0.16f, 0.11f, 1f), 0.85f, 0.48f);
            MakePbr(PbrMatId.EyeSclera, "Eye_Sclera", Color.white, 0.10f, 0.95f);
            MakePbr(PbrMatId.EyeIris, "Eye_Iris", Color.white, 0.18f, 0.95f);
            MakePbr(PbrMatId.MetalCopper, "Metal_Copper", new Color(1.06f, 0.94f, 0.86f, 1f), 0.94f, 0.62f);
            MakePbr(PbrMatId.MetalGold, "Metal_Gold", new Color(1.06f, 1.00f, 0.84f, 1f), 0.80f, 0.74f);
            MakePbr(PbrMatId.CrystalGem, "Crystal_Gem", new Color(1.32f, 1.32f, 1.32f, 1f), 1.10f, 0.88f);
            MakePbr(PbrMatId.MetalBronze, "Metal_Gold", new Color(0.80f, 0.52f, 0.24f, 1f), 0.96f, 0.58f);
            MakePbr(PbrMatId.MetalSteel, "Iron_Forged", new Color(1.16f, 1.22f, 1.30f, 1f), 0.88f, 0.68f);
            MakePbr(PbrMatId.MetalSilver, "Iron_Forged", new Color(1.38f, 1.42f, 1.48f, 1f), 0.76f, 0.76f);
            MakePbr(PbrMatId.ObsidianGlass, "Crystal_Gem", new Color(0.14f, 0.10f, 0.22f, 1f), 1.15f, 0.86f);
            MakePbr(PbrMatId.WoodNeutral, "Wood_Neutral", new Color(0.95f, 0.93f, 0.90f, 1f), 1.15f, 0.26f);
            MakePbr(PbrMatId.StoneNeutral, "Stone_Neutral", new Color(0.95f, 0.95f, 0.95f, 1f), 1.25f, 0.26f);
            MakePbr(PbrMatId.ProduceRed, "Fruit_Skin", new Color(0.84f, 0.16f, 0.16f, 1f), 0.92f, 0.40f);
            MakePbr(PbrMatId.ProduceOrange, "Fruit_Skin", new Color(0.92f, 0.44f, 0.10f, 1f), 1.05f, 0.32f);
            MakePbr(PbrMatId.ProduceYellow, "Fruit_Skin", new Color(0.95f, 0.78f, 0.16f, 1f), 0.95f, 0.34f);
            MakePbr(PbrMatId.ProduceGreen, "Fruit_Skin", new Color(0.46f, 0.74f, 0.24f, 1f), 0.98f, 0.32f);
            MakePbr(PbrMatId.ProducePurple, "Fruit_Skin", new Color(0.56f, 0.24f, 0.62f, 1f), 0.95f, 0.34f);
            MakePbr(PbrMatId.ProduceCream, "Fruit_Skin", new Color(0.94f, 0.90f, 0.78f, 1f), 0.92f, 0.26f);
            MakePbr(PbrMatId.ProducePeach, "Fruit_Skin", new Color(0.96f, 0.56f, 0.42f, 1f), 1.05f, 0.18f);
            MakePbr(PbrMatId.ProduceBrown, "Fruit_Skin", new Color(0.56f, 0.38f, 0.22f, 1f), 1.26f, 0.22f);
            MakePbr(PbrMatId.ProduceCopper, "Fruit_Skin", new Color(0.76f, 0.44f, 0.22f, 1f), 1.08f, 0.30f);
            MakePbr(PbrMatId.LeafFresh, "Plant_Organic", new Color(0.26f, 0.58f, 0.20f, 1f), 1.12f, 0.30f);
            MakePbr(PbrMatId.LeafDeep, "Plant_Organic", new Color(0.16f, 0.40f, 0.16f, 1f), 1.18f, 0.28f);
            MakePbr(PbrMatId.LeafSage, "Plant_Organic", new Color(0.54f, 0.68f, 0.56f, 1f), 1.12f, 0.22f);
            MakePbr(PbrMatId.LeafWheat, "Plant_Organic", new Color(0.86f, 0.70f, 0.30f, 1f), 1.18f, 0.22f);
            MakePbr(PbrMatId.PetalRed, "Petal_Floral", new Color(0.86f, 0.14f, 0.24f, 1f), 0.92f, 0.24f);
            MakePbr(PbrMatId.PetalGold, "Petal_Floral", new Color(0.98f, 0.76f, 0.14f, 1f), 0.92f, 0.24f);
            MakePbr(PbrMatId.PetalViolet, "Petal_Floral", new Color(0.58f, 0.36f, 0.84f, 1f), 0.92f, 0.24f);
            MakePbr(PbrMatId.PetalWhite, "Petal_Floral", new Color(0.96f, 0.95f, 0.90f, 1f), 0.88f, 0.22f);
            MakePbr(PbrMatId.PetalPink, "Petal_Floral", new Color(0.95f, 0.58f, 0.72f, 1f), 0.92f, 0.24f);

            MakePbr(PbrMatId.EmberGlow, "Stone_Flint", new Color(1.0f, 0.48f, 0.12f), 1.0f, 0.30f, new Color(1.0f, 0.48f, 0.10f) * 5.8f);
            MakePbr(PbrMatId.PaperParchment, "Paper_Parchment", new Color(0.94f, 0.89f, 0.78f, 1f), 0.90f, 0.20f);
            MakePbr(PbrMatId.StalkerEyeGlow, "Crystal_Conduit", new Color(1.0f, 0.16f, 0.18f), 0.3f, 0.9f, new Color(1.0f, 0.14f, 0.16f) * 3.2f);

            // Alpha-cutout Wind-Sway Foliage, Ferns, Bush Leaves & Meadow Grass Materials
            Shader foliageShader = Shader.Find("EmberIsle/FoliageWind") ?? urpLit;
            Material MakeFoliageMat(PbrMatId id, string texPrefix, float windStrength, float windSpeed, Color subColor, Color tipColor, float cutoff = 0.36f)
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
                mat.SetColor("_TipColor", tipColor);
                mat.SetColor("_SubsurfaceColor", subColor);
                mat.SetFloat("_Cutoff", cutoff);
                mat.SetFloat("_WindSpeed", windSpeed);
                mat.SetFloat("_WindStrength", windStrength);
                mat.SetFloat("_VariationStrength", 0.18f);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                dict[id] = mat;
                return mat;
            }

            MakePbr(PbrMatId.DryGrassStraw, "DryGrass_Straw", Color.white, 1.24f, 0.22f);
            MakeFoliageMat(PbrMatId.FoliageCard, "Foliage_PineBranch", 0.048f, 1.85f, new Color(0.26f, 0.48f, 0.14f), new Color(1.08f, 1.06f, 0.90f), 0.36f);
            MakeFoliageMat(PbrMatId.GrassField, "Grass_Tuft", 0.14f, 2.35f, new Color(0.45f, 0.62f, 0.16f), new Color(1.16f, 1.08f, 0.82f), 0.34f);
            MakeFoliageMat(PbrMatId.FernCard, "Foliage_Fern", 0.085f, 2.0f, new Color(0.32f, 0.56f, 0.15f), new Color(1.10f, 1.08f, 0.85f), 0.36f);
            MakeFoliageMat(PbrMatId.BushLeafCard, "Foliage_BushLeaves", 0.065f, 2.1f, new Color(0.36f, 0.58f, 0.16f), new Color(1.12f, 1.06f, 0.86f), 0.36f);
            MakeFoliageMat(PbrMatId.DryGrassCard, "Foliage_DryGrass", 0.11f, 2.40f, new Color(0.62f, 0.48f, 0.18f), new Color(1.16f, 1.06f, 0.78f), 0.34f);

            return dict;
        }

        private static Texture2DArray BuildTerrainTextureArray(string assetPath, string[] pngAssetPaths, bool isSrgb)
        {
            const int texSize = 1024;
            int depth = pngAssetPaths.Length;
            var arr = new Texture2DArray(texSize, texSize, depth, TextureFormat.BC7, mipChain: true, linear: !isSrgb)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };

            for (int i = 0; i < depth; i++)
            {
                string fullPath = System.IO.Path.GetFullPath(pngAssetPaths[i]);
                if (!System.IO.File.Exists(fullPath))
                {
                    Debug.LogError($"[EmberIsleProjectBuilder] Missing terrain array slice PNG: {pngAssetPaths[i]}");
                    continue;
                }
                byte[] bytes = System.IO.File.ReadAllBytes(fullPath);
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear: !isSrgb);
                if (!src.LoadImage(bytes, markNonReadable: false) || src.width != texSize || src.height != texSize)
                {
                    Debug.LogError($"[EmberIsleProjectBuilder] Invalid terrain slice ({src.width}x{src.height}): {pngAssetPaths[i]}");
                    Object.DestroyImmediate(src);
                    continue;
                }

                var mipTex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, mipChain: true, linear: !isSrgb);
                mipTex.SetPixels32(src.GetPixels32());
                mipTex.Apply(updateMipmaps: true, makeNoLongerReadable: false);
                EditorUtility.CompressTexture(mipTex, TextureFormat.BC7, TextureCompressionQuality.Fast);
                if (mipTex.format != TextureFormat.BC7)
                {
                    Debug.LogError($"[EmberIsleProjectBuilder] BC7 compression failed for {pngAssetPaths[i]} (got {mipTex.format}).");
                }
                else
                {
                    int mipCount = Mathf.Min(arr.mipmapCount, mipTex.mipmapCount);
                    for (int mip = 0; mip < mipCount; mip++)
                    {
                        var mipData = mipTex.GetPixelData<byte>(mip);
                        arr.SetPixelData(mipData, mip, i);
                    }
                }
                Object.DestroyImmediate(mipTex);
                Object.DestroyImmediate(src);
            }

            arr.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(arr, assetPath);
            EditorUtility.SetDirty(arr);
            AssetDatabase.SaveAssetIfDirty(arr);
            return arr;
        }

        private static Material BuildTerrainPbrMaterial()
        {
            string[] layers =
            {
                "Terrain_Sand",
                "Terrain_Grass",
                "Terrain_ForestFloor",
                "Terrain_Rock",
                "Terrain_LoamSoil",
                "Terrain_SwampMud",
                "Terrain_CaveStone",
                "Terrain_TempleStone",
                "Terrain_DarkObsidian",
                "Terrain_SacredMarble"
            };
            var albPaths = new string[layers.Length];
            var nrmPaths = new string[layers.Length];
            var mskPaths = new string[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                albPaths[i] = $"{TexRoot}/{layers[i]}_Albedo.png";
                nrmPaths[i] = $"{TexRoot}/{layers[i]}_Normal.png";
                mskPaths[i] = $"{TexRoot}/{layers[i]}_Mask.png";
                LoadTexture(albPaths[i], isNormal: false, isMask: false);
                LoadTexture(nrmPaths[i], isNormal: true, isMask: false);
                LoadTexture(mskPaths[i], isNormal: false, isMask: true);
            }

            Texture2DArray albArr = BuildTerrainTextureArray($"{TexRoot}/Terrain_AlbedoArray.asset", albPaths, isSrgb: true);
            Texture2DArray nrmArr = BuildTerrainTextureArray($"{TexRoot}/Terrain_NormalArray.asset", nrmPaths, isSrgb: false);
            Texture2DArray mskArr = BuildTerrainTextureArray($"{TexRoot}/Terrain_MaskArray.asset", mskPaths, isSrgb: false);

            Material mat = CreateOrUpdateShaderMaterial(Root + "/Art/Materials/Mat_EmberIsle_Terrain.mat", "EmberIsle/PBRTerrain");
            mat.SetTexture("_AlbedoArray", albArr);
            mat.SetTexture("_NormalArray", nrmArr);
            mat.SetTexture("_MaskArray", mskArr);
            mat.enableInstancing = true;

            mat.SetFloat("_Tiling", 0.34f);
            mat.SetFloat("_MidTiling", 0.13f);
            mat.SetFloat("_MacroTiling", 0.036f);
            mat.SetFloat("_NormalStrength", 1.38f);
            mat.SetFloat("_WetShoreHeight", 1.25f);
            mat.SetFloat("_DrySmoothnessCap", 0.26f);
            mat.SetColor("_SandTint", new Color(1.04f, 1.01f, 0.94f, 1f));
            mat.SetColor("_GrassTint", new Color(1.02f, 1.10f, 0.92f, 1f));
            mat.SetColor("_ForestTint", new Color(1.14f, 1.08f, 0.98f, 1f));
            mat.SetColor("_RockTint", new Color(1.04f, 1.06f, 1.10f, 1f));
            mat.SetColor("_LoamTint", new Color(1.08f, 1.02f, 0.95f, 1f));
            mat.SetColor("_MudTint", new Color(0.94f, 0.96f, 0.88f, 1f));
            mat.SetColor("_CaveTint", new Color(0.96f, 0.98f, 1.04f, 1f));
            mat.SetColor("_TempleTint", new Color(1.06f, 0.98f, 0.86f, 1f));
            mat.SetColor("_DarkObsidianTint", new Color(0.94f, 0.84f, 1.06f, 1f));
            mat.SetColor("_SacredMarbleTint", new Color(1.08f, 1.05f, 0.96f, 1f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildWaterMaterial()
        {
            Material mat = CreateOrUpdateShaderMaterial(Root + "/Art/Materials/Mat_EmberIsle_Water.mat", "EmberIsle/StylizedWater");
            mat.SetTexture("_WaterNormal", LoadTexture($"{TexRoot}/Water_Normal.png", isNormal: true, isMask: false, isAlphaCutout: false));
            mat.SetColor("_ShallowColor", new Color(0.06f, 0.44f, 0.46f, 1.0f));
            mat.SetColor("_DeepColor", new Color(0.015f, 0.085f, 0.16f, 1.0f));
            mat.SetColor("_ScatterColor", new Color(0.08f, 0.56f, 0.48f, 1.0f));
            mat.SetColor("_FoamColor", new Color(0.90f, 0.95f, 0.98f, 1.0f));
            mat.SetFloat("_AbsorptionDepth", 2.6f);
            mat.SetFloat("_RefractionStrength", 0.032f);
            mat.SetFloat("_FoamDepth", 0.72f);
            mat.SetFloat("_WaveSpeed", 1.05f);
            mat.SetFloat("_WaveHeight", 0.14f);
            mat.SetFloat("_WaveScale", 0.22f);
            mat.SetFloat("_NormalTiling", 0.18f);
            mat.SetFloat("_NormalStrength", 0.85f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D LoadTexture(string path, bool isNormal, bool isMask, bool isAlphaCutout = false, bool isParticle = false)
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
                if ((isAlphaCutout || isParticle) && !isNormal && !importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }
                TextureWrapMode desiredWrap = (isAlphaCutout || isParticle) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (importer.wrapMode != desiredWrap)
                {
                    importer.wrapMode = desiredWrap;
                    changed = true;
                }
                int desiredAniso = isNormal ? 8 : 4;
                if (importer.anisoLevel != desiredAniso)
                {
                    importer.anisoLevel = desiredAniso;
                    changed = true;
                }
                float desiredMipBias = isAlphaCutout ? -0.5f : 0f;
                if (Mathf.Abs(importer.mipMapBias - desiredMipBias) > 0.01f)
                {
                    importer.mipMapBias = desiredMipBias;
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
            survival.buildCostMultiplier = 1f;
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
            hardcore.buildCostMultiplier = 1f;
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
            cozy.buildCostMultiplier = 0.5f;
            EditorUtility.SetDirty(cozy);

            return new[] { survival, hardcore, cozy };
        }

        private static Cubemap LoadOrCreateStudioCubemap()
        {
            string cubemapPath = $"{TexRoot}/StudioSoftbox.cubemap";
            Cubemap existing = AssetDatabase.LoadAssetAtPath<Cubemap>(cubemapPath);
            if (existing != null) return existing;

            Cubemap cube = ItemIconBaker.BuildStudioSoftboxCubemap();
            AssetDatabase.CreateAsset(cube, cubemapPath);
            return AssetDatabase.LoadAssetAtPath<Cubemap>(cubemapPath);
        }

        private static Dictionary<string, ItemDataSO> BuildAll33Items(Dictionary<PbrMatId, Material> pbrMats, Material fxFlameMat, Material fxSmokeMat, Material fxSparkMat)
        {
            var dict = new Dictionary<string, ItemDataSO>(140);
            int fbxPropCount = 0;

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
                so.tier = ItemTier.Wood;
                so.harvestTierRequired = 0;
                so.useVisualTint = false;
                so.visualTint = Color.white;
                so.isFood = false;
                so.isCampfireFuel = false;
                so.isCookable = false;
                so.repelsShadowStalkers = false;
                so.isRangedWeapon = false;
                so.isFishingRod = false;
                so.isWateringTool = false;
                so.isCropSeed = false;
                so.instantHpRestore = 0f;
                so.instantThirstRestore = 0f;
                so.instantWarmthRestore = 0f;
                so.nutritionBonusHp = 0f;
                so.nutritionBonusStamina = 0f;
                so.nutritionDurationSeconds = 150f;
                so.cookedOutput = null;
                so.burntOutput = null;

                Mesh mesh;
                Material[] mats;
                if (EmberIsleAssetImporter.TryLoadPropFbx(id, pbrMats, out Mesh fbxMesh, out Material[] fbxMats))
                {
                    mesh = fbxMesh;
                    mats = fbxMats;
                    DeleteLegacyAssetIfExists($"{Root}/Art/Meshes/Mesh_Item_{id}.asset");
                    fbxPropCount++;
                }
                else
                {
                    Mesh rawMesh = ProceduralItemMeshGenerator.BuildItemMesh(shape, out PbrMatId[] slots);
                    mesh = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/Mesh_Item_{id}.asset");
                    mats = ResolveMaterialArray(slots, pbrMats);
                }

                so.itemMesh = mesh;
                so.worldPrefab = SaveWorldItemPrefab(id, so, mesh, mats, fxFlameMat, fxSmokeMat, fxSparkMat);
                so.viewmodelPrefab = SaveViewmodelPrefab(id, mesh, mats, fxFlameMat, fxSmokeMat, fxSparkMat);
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

            var flask = Def("WaterFlask", "Water Flask", "Stitched leather water canteen (+45 Thirst, also waters Crop Plots).", ItemCategory.Consumable, ItemMeshShape.WaterFlask, new Color(0.26f, 0.62f, 0.88f), 3);
            flask.instantThirstRestore = 45f;
            flask.isWateringTool = true;

            var bandage = Def("HerbBandage", "Herb Bandage", "Antiseptic linen wrap (+35 HP).", ItemCategory.Consumable, ItemMeshShape.HerbBandage, new Color(0.45f, 0.86f, 0.48f), 10);
            bandage.instantHpRestore = 35f;

            var berrySeed = Def("BerrySeed", "Berry Seed", "Plant in a Crop Plot [E] to cultivate fresh Wild Berries.", ItemCategory.Farming, ItemMeshShape.BerrySeed, new Color(0.55f, 0.65f, 0.28f), 20);
            berrySeed.isCropSeed = true;
            Def("AncientShard", "Ancient Shard", "Resonant monolith crystal sought by the Ancient Conduit.", ItemCategory.Relic, ItemMeshShape.AncientShard, new Color(0.20f, 0.96f, 0.90f), 5);
            Def("RadioBattery", "Radio Battery", "High-voltage marine rescue cell for the Conduit SOS beacon.", ItemCategory.Relic, ItemMeshShape.RadioBattery, new Color(0.95f, 0.75f, 0.20f), 3);

            var journal = Def("CastawayJournal", "Castaway Journal", "Click LMB while holding to read survivor notes.", ItemCategory.Narrative, ItemMeshShape.CastawayJournal, new Color(0.68f, 0.42f, 0.24f), 1);
            journal.inkKnotOnRead = "castaway_journal_1";

            // Stage 3 Stardew Farming + Coastal Fishing + Cooking Expansion (9 new 1:1 PBR items)
            var emberSeed = Def("EmberHerbSeed", "Ember Herb Seed", "Plant in a Crop Plot [E] for warming Ember Herbs (water for 2x growth).", ItemCategory.Farming, ItemMeshShape.EmberHerbSeed, new Color(0.95f, 0.50f, 0.20f), 20);
            emberSeed.isCropSeed = true;

            var emberHerb = Def("EmberHerb", "Ember Herb", "Spiced coastal herb restoring warmth and modest stamina.", ItemCategory.Food, ItemMeshShape.EmberHerb, new Color(0.96f, 0.56f, 0.22f), 20);
            emberHerb.isFood = true;
            emberHerb.nutritionBonusHp = 12f;
            emberHerb.nutritionBonusStamina = 12f;
            emberHerb.nutritionDurationSeconds = 120f;
            emberHerb.instantWarmthRestore = 15f;

            var sunSeed = Def("SunRootSeed", "Sun Root Seed", "Plant in a Crop Plot [E] to grow hearty Sun Roots.", ItemCategory.Farming, ItemMeshShape.SunRootSeed, new Color(0.88f, 0.74f, 0.26f), 20);
            sunSeed.isCropSeed = true;

            var sunRoot = Def("SunRoot", "Sun Root", "Dense golden tuber packed with carbohydrates for sprinting.", ItemCategory.Food, ItemMeshShape.SunRoot, new Color(0.92f, 0.76f, 0.30f), 20);
            sunRoot.isFood = true;
            sunRoot.nutritionBonusHp = 18f;
            sunRoot.nutritionBonusStamina = 25f;
            sunRoot.nutritionDurationSeconds = 150f;

            var fishingRod = Def("FishingRod", "Coastal Fishing Rod", "Cast [LMB] toward ocean shore or Emerald Lagoon to catch fresh fish.", ItemCategory.Tool, ItemMeshShape.FishingRod, new Color(0.68f, 0.50f, 0.28f), 1);
            fishingRod.hasDurability = true;
            fishingRod.maxDurability = 80f;
            fishingRod.isFishingRod = true;
            fishingRod.toolSpecialty = ToolSpecialtyKind.FishingRod;

            var grilledFish = Def("GrilledFish", "Grilled Island Fish", "Flaky char-grilled fish fillet (+38 MaxHP, +28 MaxStam).", ItemCategory.Food, ItemMeshShape.GrilledFish, new Color(0.85f, 0.52f, 0.24f), 10);
            grilledFish.isFood = true;
            grilledFish.nutritionBonusHp = 38f;
            grilledFish.nutritionBonusStamina = 28f;
            grilledFish.nutritionDurationSeconds = 210f;
            grilledFish.instantThirstRestore = 6f;
            grilledFish.burnAfterCookSeconds = 18f;
            grilledFish.burntOutput = burnt;

            var trout = Def("CoastalTrout", "Coastal Trout", "Silver ocean trout. Grill on a Campfire [E] or simmer in Hearty Stew.", ItemCategory.Food, ItemMeshShape.CoastalTrout, new Color(0.45f, 0.76f, 0.85f), 10);
            trout.isCookable = true;
            trout.cookSeconds = 10f;
            trout.cookedOutput = grilledFish;

            var perch = Def("LagoonPerch", "Emerald Perch", "Plump lagoon fish rich in protein. Grill on a Campfire [E].", ItemCategory.Food, ItemMeshShape.LagoonPerch, new Color(0.32f, 0.84f, 0.68f), 10);
            perch.isCookable = true;
            perch.cookSeconds = 10f;
            perch.cookedOutput = grilledFish;

            var stew = Def("HeartyStew", "Island Hearty Stew", "Master-tier pot stew of Sun Root, Ember Herb & Trout (+55 MaxHP, +45 MaxStam).", ItemCategory.Food, ItemMeshShape.HeartyStew, new Color(0.95f, 0.64f, 0.24f), 5);
            stew.isFood = true;
            stew.nutritionBonusHp = 55f;
            stew.nutritionBonusStamina = 45f;
            stew.nutritionDurationSeconds = 260f;
            stew.instantThirstRestore = 30f;
            stew.instantWarmthRestore = 20f;

            ItemCatalogBatch1Definitions.BuildBatch1Items(dict, Def);
            ItemCatalogBatch2Definitions.BuildBatch2Items(dict, Def);
            ItemCatalogBatch3Definitions.BuildBatch3Items(dict, Def);

            // Wave 2 (v33b): Ocean Exploration Deployable Boats (WoodenRaft & ExplorerSailboat)
            var raftItem = Def("WoodenRaft", "Wooden Raft", "Hand-lashed pine raft with 4-slot crate & bow torch. Face ocean water and click [LMB] to launch.", ItemCategory.Deployable, ItemMeshShape.WoodenRaft, new Color(0.68f, 0.48f, 0.28f), 1);
            raftItem.deployBoatKind = BoatKind.WoodenRaft;
            raftItem.fingerCurlScale = 0.72f;

            var sailboatItem = Def("ExplorerSailboat", "Explorer Sailboat", "Ocean-going planked sailboat with unfurlable sail [Shift], 12-slot hold & bow brazier.", ItemCategory.Deployable, ItemMeshShape.ExplorerSailboat, new Color(0.84f, 0.66f, 0.36f), 1);
            sailboatItem.deployBoatKind = BoatKind.ExplorerSailboat;
            sailboatItem.fingerCurlScale = 0.72f;

            // Wave 1 (v34a): Fresh Grass, Cordage & Starter Harvesting Tools (265 -> 271 items)
            var freshGrass = Def("FreshGrassBlade", "Fresh Grass Blade", "Lush flexible blades cut with Shears or Sickle. Twist into Plant Fiber or String.", ItemCategory.Resource, ItemMeshShape.FreshGrassBlade, new Color(0.32f, 0.64f, 0.24f), 40);
            freshGrass.isCampfireFuel = true;
            freshGrass.fuelBurnSeconds = 5f;

            var plantString = Def("PlantString", "Plant String", "Hand-spun cordage from grass fibers. Used for fishing rods, bows, torches & basic tools.", ItemCategory.Resource, ItemMeshShape.PlantString, new Color(0.74f, 0.64f, 0.36f), 30);

            var twine = Def("Twine", "Braided Twine", "Resin-treated 2-ply twine for sturdy tools, boats & reinforced bindings.", ItemCategory.Resource, ItemMeshShape.Twine, new Color(0.66f, 0.54f, 0.32f), 25);

            var reinforcedRope = Def("ReinforcedRope", "Reinforced Rope", "Heavy braided nautical rope clasped in bronze for ocean craft & high-tier gear.", ItemCategory.Resource, ItemMeshShape.ReinforcedRope, new Color(0.60f, 0.46f, 0.28f), 20);

            var flintShears = Def("FlintShears", "Flint Grass Shears", "Twin knapped blades for cutting Fresh Grass & harvesting x2 Plant Fiber from Dry Grass.", ItemCategory.Tool, ItemMeshShape.FlintShears, new Color(0.48f, 0.50f, 0.54f), 1);
            flintShears.toolSpecialty = ToolSpecialtyKind.Shears;
            flintShears.foliageHarvestMultiplier = 2.0f;
            flintShears.attackDamage = 10f;
            flintShears.useCooldown = 0.34f;
            flintShears.hasDurability = true;
            flintShears.maxDurability = 90f;

            var woodSickle = Def("WoodSickle", "Flint-Edged Sickle", "Curved harvesting sickle that sweeps Fresh & Dry Grass in a 2.2m swath.", ItemCategory.Tool, ItemMeshShape.WoodSickle, new Color(0.66f, 0.50f, 0.30f), 1);
            woodSickle.toolSpecialty = ToolSpecialtyKind.Sickle;
            woodSickle.foliageHarvestMultiplier = 2.0f;
            woodSickle.harvestAreaRadius = 2.2f;
            woodSickle.attackDamage = 13f;
            woodSickle.useCooldown = 0.40f;
            woodSickle.hasDurability = true;
            woodSickle.maxDurability = 85f;

            // Wave 2 (v34b): Geological Strata Resources & Full 8-Tier Shovel Suite (271 -> 280 items)
            Def("SoilClod", "Rich Soil Clod", "Fertile loam clod dug from meadows and forests.", ItemCategory.Resource, ItemMeshShape.SoilClod, new Color(0.42f, 0.30f, 0.20f), 40);
            Def("GravelPile", "Gravel Pile", "Coarse stone gravel scooped from highlands and ridges.", ItemCategory.Resource, ItemMeshShape.GravelPile, new Color(0.56f, 0.55f, 0.52f), 40);

            void AddShovel(string id, string name, string desc, ItemMeshShape shape, ItemTier tier, Color accent, float digMult, float dmg, float dur)
            {
                var sh = Def(id, name, desc, ItemCategory.Tool, shape, accent, 1);
                sh.tier = tier;
                sh.toolSpecialty = ToolSpecialtyKind.Shovel;
                sh.soilDigMultiplier = digMult;
                sh.attackDamage = dmg;
                sh.hasDurability = true;
                sh.maxDurability = dur;
                sh.useCooldown = 0.40f;
            }

            AddShovel("WoodShovel", "Wooden Spade", "Simple carved spade for scooping soft soil and sand.", ItemMeshShape.WoodShovel, ItemTier.Wood, new Color(0.64f, 0.46f, 0.28f), 1.0f, 9f, 70f);
            AddShovel("FlintShovel", "Flint Shovel", "Knapped flint spade that clears overburden layers cleanly.", ItemMeshShape.FlintShovel, ItemTier.Stone, new Color(0.48f, 0.52f, 0.56f), 1.2f, 12f, 110f);
            AddShovel("CopperShovel", "Copper Shovel", "Sturdy copper spade for deep soil, sand & swamp mud.", ItemMeshShape.CopperShovel, ItemTier.Copper, new Color(0.84f, 0.48f, 0.28f), 1.4f, 14f, 165f);
            AddShovel("BronzeShovel", "Bronze Shovel", "Balanced bronze spade built for rapid trenching.", ItemMeshShape.BronzeShovel, ItemTier.Copper, new Color(0.76f, 0.58f, 0.30f), 1.5f, 15f, 185f);
            AddShovel("SteelShovel", "Steel Shovel", "Hardened steel spade carving broad stepped ramps fast.", ItemMeshShape.SteelShovel, ItemTier.Steel, new Color(0.76f, 0.82f, 0.90f), 1.9f, 19f, 290f);
            AddShovel("GoldShovel", "Gilded Shovel", "Swift ceremonial spade that glides through soft strata.", ItemMeshShape.GoldShovel, ItemTier.Steel, new Color(0.96f, 0.78f, 0.24f), 2.15f, 17f, 210f);
            AddShovel("ObsidianShovel", "Obsidian Shovel", "Volcanic-edge master spade for rapid deep-strata excavation.", ItemMeshShape.ObsidianShovel, ItemTier.Obsidian, new Color(0.32f, 0.20f, 0.46f), 2.4f, 24f, 420f);

            // Tag starter StoneAxe / StonePickaxe tool specialties
            if (dict.TryGetValue("StoneAxe", out var stAxe)) stAxe.toolSpecialty = ToolSpecialtyKind.Axe;
            if (dict.TryGetValue("StonePickaxe", out var stPick)) stPick.toolSpecialty = ToolSpecialtyKind.Pickaxe;

            // Wave 3 (v34c): Remaining 55 tools, upgraded fishing rods & baits (280 -> 335 items)
            ItemCatalogV34Definitions.BuildWave3Items(dict, Def);

            Debug.Log($"[EmberIsleProjectBuilder] Loaded {fbxPropCount} imported Blender FBX prop meshes.");

            foreach (ItemDataSO item in dict.Values)
            {
                ApplyDefaultGripCalibration(item);
                EnsureViewmodelOffHandSocket(item);
                EnsureViewmodelRodTipSocket(item);
                EditorUtility.SetDirty(item);
            }
            return dict;
        }

        private static void ApplyDefaultGripCalibration(ItemDataSO item)
        {
            if (item == null) return;
            item.gripPositionOffset = Vector3.zero;
            item.gripRotationOffset = Vector3.zero;
            item.useOffHandIkTarget = false;
            item.offHandLocalPosition = Vector3.zero;
            item.offHandLocalRotation = Vector3.zero;

            if (item.isRangedWeapon)
            {
                item.fingerCurlScale = 0.82f;
                item.useOffHandIkTarget = true;
                item.offHandLocalPosition = new Vector3(0.03f, -0.02f, -0.17f);
                item.offHandLocalRotation = new Vector3(0f, 90f, 0f);
                return;
            }
            if (item.isFishingRod ||
                item.meshShape == ItemMeshShape.WoodSpear ||
                item.meshShape == ItemMeshShape.IronSpear ||
                item.meshShape == ItemMeshShape.ObsidianSpear)
            {
                item.fingerCurlScale = 0.84f;
                item.useOffHandIkTarget = true;
                item.offHandLocalPosition = item.isFishingRod ? new Vector3(0.015f, 0.14f, 0.03f) : new Vector3(0f, 0.16f, 0f);
                item.offHandLocalRotation = Vector3.zero;
                return;
            }
            if (item.repelsShadowStalkers)
            {
                item.fingerCurlScale = 0.82f;
                return;
            }
            if (item.meshShape == ItemMeshShape.FlintKnife ||
                item.meshShape == ItemMeshShape.CopperSword ||
                item.meshShape == ItemMeshShape.IronSword ||
                item.meshShape == ItemMeshShape.SteelMachete)
            {
                item.fingerCurlScale = 0.86f;
                return;
            }
            if (item.category == ItemCategory.Tool || item.category == ItemCategory.Weapon)
            {
                item.fingerCurlScale = 0.82f;
                return;
            }
            if (item.category == ItemCategory.Ammo)
            {
                item.fingerCurlScale = 0.72f;
                return;
            }

            // PalmCarry thick/bulky objects get clean palm-flush cradle (0.60) & minimal forward-up offset
            string id = item.itemId ?? string.Empty;
            bool bulky = id.EndsWith("Ingot") || id.EndsWith("Log") || id.EndsWith("Ore") ||
                         id.EndsWith("Soup") || id.EndsWith("Stew") || id.EndsWith("Curry") ||
                         id.EndsWith("Bisque") || id.EndsWith("Chowder") || id.EndsWith("Feast") ||
                         id.EndsWith("Broth") || id.EndsWith("Hotpot") || id.EndsWith("Paella") ||
                         id == "CastawayJournal" || id == "RadioBattery" || id == "Pumpkin" ||
                         id == "Cabbage" || id == "Coconut" || id == "CampfireKit" || id == "Driftwood" ||
                         id == "Granite" || id == "Basalt" || id == "Limestone" || id == "Cobblestone";
            if (bulky)
            {
                item.fingerCurlScale = 0.60f;
                item.gripPositionOffset = new Vector3(0f, 0.001f, 0.008f);
                if (id.EndsWith("Ingot") || id.EndsWith("Log") || id == "CastawayJournal")
                {
                    item.gripRotationOffset = new Vector3(0f, 90f, 0f);
                }
            }
            else
            {
                item.fingerCurlScale = (id.Contains("Trout") || id.Contains("Perch") || id.Contains("Fish")) ? 0.58f : 0.62f;
                item.gripPositionOffset = new Vector3(0f, 0.0f, 0.006f);
            }
        }

        private static void EnsureViewmodelOffHandSocket(ItemDataSO item)
        {
            if (item == null || !item.useOffHandIkTarget || item.viewmodelPrefab == null) return;
            string prefabPath = AssetDatabase.GetAssetPath(item.viewmodelPrefab);
            if (string.IsNullOrEmpty(prefabPath)) return;

            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                Transform socket = contents.transform.Find("OffHandSocket");
                if (socket == null)
                {
                    var go = new GameObject("OffHandSocket");
                    go.transform.SetParent(contents.transform, false);
                    socket = go.transform;
                }
                socket.localPosition = item.offHandLocalPosition;
                socket.localRotation = Quaternion.Euler(item.offHandLocalRotation);
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void EnsureViewmodelRodTipSocket(ItemDataSO item)
        {
            if (item == null || !item.isFishingRod || item.viewmodelPrefab == null) return;
            string prefabPath = AssetDatabase.GetAssetPath(item.viewmodelPrefab);
            if (string.IsNullOrEmpty(prefabPath)) return;

            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;
            try
            {
                Transform socket = contents.transform.Find("RodTipSocket");
                if (socket == null)
                {
                    var go = new GameObject("RodTipSocket");
                    go.transform.SetParent(contents.transform, false);
                    socket = go.transform;
                }
                // Exact Blender build_fishing_rod() tip: (0, -0.32, 0.88) -> Unity (0, +0.88, +0.32)
                socket.localPosition = new Vector3(0f, 0.88f, 0.32f);
                socket.localRotation = Quaternion.identity;
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static CraftingRecipeSO[] BuildAll22Recipes(Dictionary<string, ItemDataSO> items)
        {
            var list = new List<CraftingRecipeSO>(22);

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
            Rec("19_FishingRod", "FishingRod", 1, CraftingStationType.Workbench, ("StickBundle", 3), ("PlantFiber", 4));
            Rec("20_GrilledFish_Trout", "GrilledFish", 1, CraftingStationType.Campfire, ("CoastalTrout", 1));
            Rec("21_GrilledFish_Perch", "GrilledFish", 1, CraftingStationType.Campfire, ("LagoonPerch", 1));
            Rec("22_HeartyStew", "HeartyStew", 1, CraftingStationType.Campfire, ("SunRoot", 1), ("EmberHerb", 1), ("CoastalTrout", 1));

            ItemCatalogBatch1Definitions.BuildBatch1Recipes(items, (id, outId, outCount, station, ings) => Rec(id, outId, outCount, station, ings));
            ItemCatalogBatch2Definitions.BuildBatch2Recipes(items, (id, outId, outCount, station, ings) => Rec(id, outId, outCount, station, ings));
            ItemCatalogBatch3Definitions.BuildBatch3Recipes(items, (id, outId, outCount, station, ings) => Rec(id, outId, outCount, station, ings));

            // Wave 2 (v33b): Boat Recipes
            Rec("189_WoodenRaft", "WoodenRaft", 1, CraftingStationType.Hand, ("WoodLog", 8), ("PlantFiber", 6), ("StickBundle", 4));
            Rec("190_ExplorerSailboat", "ExplorerSailboat", 1, CraftingStationType.Workbench, ("WoodPlank", 14), ("PlantFiber", 10), ("IronNails", 8), ("WoodLog", 4));

            // Wave 1 (v34a): Grass, Cordage & Starter Harvesting Tools
            Rec("191_FiberFromFreshGrass", "PlantFiber", 2, CraftingStationType.Hand, ("FreshGrassBlade", 2));
            Rec("192_PlantStringFromFiber", "PlantString", 2, CraftingStationType.Hand, ("PlantFiber", 3));
            Rec("193_PlantStringFromFreshGrass", "PlantString", 2, CraftingStationType.Hand, ("FreshGrassBlade", 3));
            Rec("194_Twine", "Twine", 1, CraftingStationType.Hand, ("PlantString", 3), ("TreeResin", 1));
            Rec("195_ReinforcedRope", "ReinforcedRope", 1, CraftingStationType.Workbench, ("Twine", 3), ("PlantFiber", 4));
            Rec("196_FlintShears", "FlintShears", 1, CraftingStationType.Hand, ("FlintStone", 2), ("StickBundle", 2), ("PlantFiber", 1));
            Rec("197_WoodSickle", "WoodSickle", 1, CraftingStationType.Hand, ("StickBundle", 2), ("FlintStone", 2), ("PlantString", 2));

            // Wave 2 (v34b): Shovel Tier Progression
            Rec("198_WoodShovel", "WoodShovel", 1, CraftingStationType.Hand, ("WoodLog", 1), ("StickBundle", 2));
            Rec("199_FlintShovel", "FlintShovel", 1, CraftingStationType.Hand, ("StickBundle", 2), ("FlintStone", 2), ("PlantString", 1));
            Rec("200_CopperShovel", "CopperShovel", 1, CraftingStationType.Workbench, ("WoodPlank", 1), ("CopperIngot", 2), ("Twine", 1));
            Rec("201_BronzeShovel", "BronzeShovel", 1, CraftingStationType.Workbench, ("WoodPlank", 1), ("BronzeIngot", 2), ("Twine", 1));
            Rec("202_SteelShovel", "SteelShovel", 1, CraftingStationType.Workbench, ("HardwoodPlank", 1), ("SteelIngot", 2), ("IronNails", 2));
            Rec("203_GoldShovel", "GoldShovel", 1, CraftingStationType.Workbench, ("HardwoodPlank", 1), ("GoldIngot", 2), ("ReinforcedRope", 1));
            Rec("204_ObsidianShovel", "ObsidianShovel", 1, CraftingStationType.Workbench, ("HardwoodPlank", 1), ("Obsidian", 2), ("SteelIngot", 1));

            // Wave 3 (v34c): 58 recipes across Shears, Sickles, Hoes, Hammers, Saws, Chisels, Extended Axes/Pickaxes, Fishing Rods & Baits
            ItemCatalogV34Definitions.BuildWave3Recipes(items, (id, outId, outCount, station, ings) => Rec(id, outId, outCount, station, ings));

            return list.ToArray();
        }

        private static BuildPieceDataSO[] BuildAll13BuildPieces(
            Dictionary<string, ItemDataSO> items,
            CraftingRecipeSO[] allRecipes,
            Dictionary<PbrMatId, Material> pbrMats,
            Material fxFlameMat,
            Material fxSmokeMat,
            Material fxSparkMat,
            ItemToastEventChannelSO itemToastEv,
            CookingPotSnapshotEventChannelSO cookingPotSnapEv,
            CookingPotActionEventChannelSO cookingPotActEv,
            StorageChestSnapshotEventChannelSO chestSnapEv = null,
            StorageChestActionEventChannelSO chestActEv = null)
        {
            var list = new List<BuildPieceDataSO>(14);

            var potRecipesList = new List<CraftingRecipeSO>(96);
            if (allRecipes != null)
            {
                for (int i = 0; i < allRecipes.Length; i++)
                {
                    CraftingRecipeSO r = allRecipes[i];
                    if (r != null && (r.requiredStation == CraftingStationType.CookingPot ||
                        (r.requiredStation == CraftingStationType.Campfire && r.outputItem != null && (r.outputItem.isFood || r.outputItem.isCookingSpice))))
                    {
                        potRecipesList.Add(r);
                    }
                }
            }
            CraftingRecipeSO[] potRecipes = potRecipesList.ToArray();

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

                Mesh mesh;
                Material[] mats;
                if (type == BuildPieceType.CookingPot && EmberIsleAssetImporter.TryLoadPropFbx("Station_CookingPot", pbrMats, out Mesh potFbxMesh, out Material[] potFbxMats))
                {
                    mesh = potFbxMesh;
                    mats = potFbxMats;
                }
                else if (EmberIsleAssetImporter.TryLoadBuildPieceFbx(id, pbrMats, out Mesh bpFbxMesh, out Material[] bpFbxMats))
                {
                    mesh = bpFbxMesh;
                    mats = bpFbxMats;
                }
                else
                {
                    Debug.LogWarning($"[EmberIsleProjectBuilder] Missing BUILD_{id}.fbx; falling back to procedural mesh.");
                    Mesh rawMesh = ProceduralItemMeshGenerator.BuildBuildPieceMesh(type == BuildPieceType.CookingPot ? BuildPieceType.Campfire : type, out PbrMatId[] slots);
                    mesh = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/Mesh_Build_{id}.asset");
                    mats = ResolveMaterialArray(slots, pbrMats);
                }
                bp.previewMesh = mesh;
                bp.placedPrefab = SaveBuildPrefab(id, type, mesh, mats, items, pbrMats, fxFlameMat, fxSmokeMat, fxSparkMat, itemToastEv, potRecipes, cookingPotSnapEv, cookingPotActEv, chestSnapEv, chestActEv);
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
            Piece("DeadfallTrap", "Deadfall Trap", BuildPieceType.DeadfallTrap, false, g3, 0f, false, ("WoodLog", 3), ("StickBundle", 2), ("FlintStone", 2));
            Piece("BrazierPalisade", "Brazier Palisade", BuildPieceType.BrazierPalisade, false, g3, 0f, false, ("WoodLog", 3), ("FlintStone", 2), ("IronIngot", 1));
            Piece("CookingPot", "Cooking Pot", BuildPieceType.CookingPot, false, g3, 0f, false, ("IronIngot", 2), ("Cobblestone", 4), ("WoodLog", 3));

            return list.ToArray();
        }

        private static GameObject[] BuildResourceNodePrefabs(Dictionary<string, ItemDataSO> items, Dictionary<PbrMatId, Material> pbrMats)
        {
            GameObject MakeNode(string name, ResourceNodeKind kind, float hp, ItemDataSO primary, int pCount, ItemDataSO sec, int sCount, bool direct, Vector3 colliderCenter, Vector3 colliderSize, bool windSway)
            {
                string path = $"{Root}/Prefabs/Nodes/Node_{name}.prefab";
                var go = new GameObject($"Node_{name}");
                if (EmberIsleAssetImporter.TryLoadNodeFbx(name, pbrMats, out Mesh fbxNodeMesh, out Material[] fbxNodeMats))
                {
                    go.AddComponent<MeshFilter>().sharedMesh = fbxNodeMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterials = fbxNodeMats;
                }
                else
                {
                    Debug.LogWarning($"[EmberIsleProjectBuilder] Missing NODE_{name}.fbx; falling back to procedural mesh.");
                    Mesh rawMesh = ProceduralItemMeshGenerator.BuildResourceNodeMesh(kind, out PbrMatId[] slots);
                    Mesh mesh = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/Mesh_Node_{name}.asset");
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);
                }
                BoxCollider col = go.AddComponent<BoxCollider>();
                col.center = colliderCenter;
                col.size = colliderSize;
                ResourceNode rn = go.AddComponent<ResourceNode>();
                rn.Configure(kind, hp, primary, pCount, sec, sCount, direct);
                if (kind == ResourceNodeKind.DryGrass)
                {
                    rn.ConfigureDropChances(4, 0.25f, items["WheatSeed"], 0.15f);
                }
                if (windSway)
                {
                    float angle = kind == ResourceNodeKind.PineTree ? 1.8f : (kind == ResourceNodeKind.DryGrass ? 3.0f : 2.6f);
                    float speed = kind == ResourceNodeKind.DryGrass ? 1.45f : 1.15f;
                    go.AddComponent<WindSwayAnimation>().Configure(angle, speed);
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
                MakeNode("MushroomCluster", ResourceNodeKind.MushroomCluster, 15f, items["GlowMushroom"], 2, null, 0, true, new Vector3(0, 0.35f, 0), new Vector3(0.9f, 0.7f, 0.9f), false),
                MakeNode("CopperVein", ResourceNodeKind.IronVein, 55f, items["CopperOre"], 3, items["Cobblestone"], 1, false, new Vector3(0, 0.60f, 0), new Vector3(2.1f, 1.45f, 1.9f), false),
                MakeNode("CoalVein", ResourceNodeKind.FlintBoulder, 48f, items["Coal"], 3, items["Sulfur"], 1, false, new Vector3(0, 0.55f, 0), new Vector3(2.0f, 1.4f, 1.8f), false),
                MakeNode("WildHerbPatch", ResourceNodeKind.BerryBush, 12f, items["Chamomile"], 2, items["WildMint"], 2, true, new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 1.2f), true),
                MakeNode("WildFlowerPatch", ResourceNodeKind.BerryBush, 12f, items["WildLavender"], 2, items["GoldenMarigold"], 1, true, new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 1.2f), true),
                MakeNode("AloeCluster", ResourceNodeKind.MushroomCluster, 16f, items["AloeVera"], 2, items["GingerRoot"], 1, true, new Vector3(0, 0.4f, 0), new Vector3(1.0f, 0.8f, 1.0f), false),
                MakeNode("DryGrass", ResourceNodeKind.DryGrass, 25f, items["PlantFiber"], 2, items["StickBundle"], 1, true, new Vector3(0, 0.52f, 0), new Vector3(1.25f, 1.10f, 1.25f), true)
            };
        }

        private static SoundscapeConfigSO BuildOrUpdateSoundscapeConfig()
        {
            string dir = Root + "/Config/Audio";
            if (!AssetDatabase.IsValidFolder(dir))
            {
                AssetDatabase.CreateFolder(Root + "/Config", "Audio");
            }
            string path = dir + "/SoundscapeConfig.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<SoundscapeConfigSO>(path);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<SoundscapeConfigSO>();
                AssetDatabase.CreateAsset(cfg, path);
            }
            cfg.dayExplorationMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Art/Audio/Music/Music_DayExploration.wav");
            cfg.nightMysteryMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Art/Audio/Music/Music_NightMystery.wav");
            cfg.caveDepthsMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Art/Audio/Music/Music_CaveDepths.wav");
            cfg.bloodMoonCombatMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Art/Audio/Music/Music_BloodMoonCombat.wav");
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static Material CreateGlisteningOreMaterial(string matName, Material templateMat, Color baseColor, Color glintColor, float metallic, float smoothness, float emissionIntensity)
        {
            string path = $"{Root}/Art/Materials/{matName}.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != lit)
            {
                mat.shader = lit;
            }
            if (templateMat != null)
            {
                Texture baseMap = templateMat.GetTexture("_BaseMap");
                Texture bumpMap = templateMat.GetTexture("_BumpMap");
                Texture metalGloss = templateMat.GetTexture("_MetallicGlossMap");
                if (baseMap != null) mat.SetTexture("_BaseMap", baseMap);
                if (bumpMap != null)
                {
                    mat.SetTexture("_BumpMap", bumpMap);
                    mat.SetFloat("_BumpScale", templateMat.HasProperty("_BumpScale") ? templateMat.GetFloat("_BumpScale") : 1.1f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (metalGloss != null)
                {
                    mat.SetTexture("_MetallicGlossMap", metalGloss);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
            }
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            if (emissionIntensity > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", glintColor * emissionIntensity);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh BuildFacetedOreClusterMesh(string name, int seed, int shardCount, float baseRadius, float heightScale)
        {
            string meshPath = $"{Root}/Art/Meshes/Nodes/Mesh_{name}.asset";
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var trisHost = new List<int>();
            var trisOre = new List<int>();

            void AddPolyPrism(Vector3 offset, Quaternion rot, float rad, float h, int sides, bool isOre)
            {
                List<int> target = isOre ? trisOre : trisHost;
                Vector3 apex = offset + rot * new Vector3(0f, h, 0f);
                Vector3 baseCenter = offset + rot * new Vector3(0f, -rad * 0.25f, 0f);
                for (int s = 0; s < sides; s++)
                {
                    float a0 = (s / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)sides) * Mathf.PI * 2f;
                    float r0 = rad * (0.85f + (float)rng.NextDouble() * 0.30f);
                    float r1 = rad * (0.85f + (float)rng.NextDouble() * 0.30f);
                    Vector3 p0 = offset + rot * new Vector3(Mathf.Cos(a0) * r0, 0f, Mathf.Sin(a0) * r0);
                    Vector3 p1 = offset + rot * new Vector3(Mathf.Cos(a1) * r1, 0f, Mathf.Sin(a1) * r1);
                    Vector3 m0 = offset + rot * new Vector3(Mathf.Cos(a0) * r0 * 0.62f, h * 0.56f, Mathf.Sin(a0) * r0 * 0.62f);
                    Vector3 m1 = offset + rot * new Vector3(Mathf.Cos(a1) * r1 * 0.62f, h * 0.56f, Mathf.Sin(a1) * r1 * 0.62f);

                    AddFlatTri(p0, m1, p1, target);
                    AddFlatTri(p0, m0, m1, target);
                    AddFlatTri(m0, apex, m1, target);
                    AddFlatTri(p0, p1, baseCenter, target);
                }
            }

            void AddFlatTri(Vector3 a, Vector3 b, Vector3 c, List<int> list)
            {
                int i = verts.Count;
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                verts.Add(a); verts.Add(b); verts.Add(c);
                norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
                list.Add(i); list.Add(i + 1); list.Add(i + 2);
            }

            // Host cave boulder base
            AddPolyPrism(Vector3.zero, Quaternion.identity, baseRadius, baseRadius * 0.85f, 7, isOre: false);
            // Protruding glistening mineral shards / ore nodules
            for (int k = 0; k < shardCount; k++)
            {
                float ang = (k / (float)shardCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.45f;
                float dist = baseRadius * (0.28f + (float)rng.NextDouble() * 0.35f);
                Vector3 pos = new Vector3(Mathf.Cos(ang) * dist, baseRadius * 0.22f, Mathf.Sin(ang) * dist);
                Quaternion tilt = Quaternion.Euler((float)(rng.NextDouble() * 44f - 22f), ang * Mathf.Rad2Deg, (float)(rng.NextDouble() * 44f - 22f));
                float r = baseRadius * (0.24f + (float)rng.NextDouble() * 0.14f);
                float h = baseRadius * heightScale * (0.65f + (float)rng.NextDouble() * 0.55f);
                AddPolyPrism(pos, tilt, r, h, 5, isOre: true);
            }

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            mesh.Clear();
            mesh.name = name;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(trisHost, 0);
            mesh.SetTriangles(trisOre, 1);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static GameObject[] BuildDeepOreVeinPrefabs(Dictionary<string, ItemDataSO> items, Dictionary<PbrMatId, Material> pbrMats)
        {
            pbrMats.TryGetValue(PbrMatId.StoneFlint, out Material stoneTpl);
            pbrMats.TryGetValue(PbrMatId.IronOre, out Material ironTpl);
            pbrMats.TryGetValue(PbrMatId.CrystalGem, out Material crystalTpl);
            Material hostRock = CreateGlisteningOreMaterial("Mat_PBR_DeepHostRock", stoneTpl, new Color(0.28f, 0.30f, 0.34f), Color.black, 0.0f, 0.24f, 0f);
            var specs = new[]
            {
                (id: "DeepCoalVein",     tpl: stoneTpl,   drop: "Coal",       bonus: "FlintStone",   hp: 42f, col: new Color(0.18f, 0.18f, 0.21f), glint: new Color(0.32f, 0.28f, 0.22f), met: 0.15f, sm: 0.36f, em: 0.06f, shards: 5, hScale: 0.78f),
                (id: "DeepCopperVein",   tpl: ironTpl,    drop: "CopperOre",  bonus: "SaltCrystal",  hp: 54f, col: new Color(0.86f, 0.48f, 0.28f), glint: new Color(0.96f, 0.58f, 0.32f), met: 0.78f, sm: 0.58f, em: 0.18f, shards: 6, hScale: 0.85f),
                (id: "DeepIronVein",     tpl: ironTpl,    drop: "IronOre",    bonus: "Sulfur",       hp: 68f, col: new Color(0.68f, 0.72f, 0.76f), glint: new Color(0.78f, 0.84f, 0.90f), met: 0.82f, sm: 0.62f, em: 0.20f, shards: 6, hScale: 0.90f),
                (id: "SilverQuartzVein", tpl: ironTpl,    drop: "SilverOre",  bonus: "Quartz",       hp: 78f, col: new Color(0.88f, 0.92f, 0.98f), glint: new Color(0.85f, 0.92f, 1.00f), met: 0.72f, sm: 0.78f, em: 0.48f, shards: 7, hScale: 1.15f),
                (id: "GoldVein",         tpl: ironTpl,    drop: "GoldOre",    bonus: "Quartz",       hp: 88f, col: new Color(1.00f, 0.80f, 0.26f), glint: new Color(1.00f, 0.84f, 0.32f), met: 0.92f, sm: 0.76f, em: 0.38f, shards: 6, hScale: 0.95f),
                (id: "GemClusterVein",   tpl: crystalTpl, drop: "EmeraldGem", bonus: "RubyGem",      hp: 96f, col: new Color(0.20f, 0.92f, 0.60f), glint: new Color(0.28f, 1.00f, 0.70f), met: 0.25f, sm: 0.90f, em: 0.95f, shards: 8, hScale: 1.32f),
                (id: "ObsidianShardVein",tpl: crystalTpl, drop: "Obsidian",   bonus: "AncientShard", hp: 112f,col: new Color(0.30f, 0.18f, 0.48f), glint: new Color(0.68f, 0.34f, 1.00f), met: 0.40f, sm: 0.86f, em: 0.88f, shards: 7, hScale: 1.38f)
            };

            var prefabs = new GameObject[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                string path = $"{Root}/Prefabs/Nodes/Node_{sp.id}.prefab";
                Material oreMat = CreateGlisteningOreMaterial($"Mat_PBR_OreGlint_{sp.id}", sp.tpl, sp.col, sp.glint, sp.met, sp.sm, sp.em);
                Mesh mesh = BuildFacetedOreClusterMesh(sp.id, 9101 + i * 211, sp.shards, 0.78f, sp.hScale);

                var go = new GameObject($"Node_{sp.id}");
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = new[] { hostRock, oreMat };
                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.48f, 0f);
                col.size = new Vector3(1.55f, 1.25f, 1.55f);

                ItemDataSO dropItem = items.TryGetValue(sp.drop, out var di) ? di : null;
                ItemDataSO bonusItem = items.TryGetValue(sp.bonus, out var bi) ? bi : null;
                go.AddComponent<ResourceNode>().Configure(
                    ResourceNodeKind.IronVein,
                    sp.hp,
                    dropItem,
                    2,
                    bonusItem,
                    1,
                    false);

                prefabs[i] = PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
            }
            return prefabs;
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

        private static GameObject SaveWorldItemPrefab(string id, ItemDataSO item, Mesh mesh, Material[] mats, Material fxFlameMat, Material fxSmokeMat, Material fxSparkMat)
        {
            string path = $"{Root}/Prefabs/Items_World/World_{id}.prefab";
            var root = new GameObject($"World_{id}");
            var vis = new GameObject("Visual");
            vis.transform.SetParent(root.transform, false);
            vis.AddComponent<MeshFilter>().sharedMesh = mesh;
            vis.AddComponent<MeshRenderer>().sharedMaterials = mats;

            BoxCollider col = root.AddComponent<BoxCollider>();
            if (mesh != null)
            {
                Bounds b = mesh.bounds;
                Vector3 sz = new Vector3(
                    Mathf.Max(0.18f, b.size.x),
                    Mathf.Max(0.14f, b.size.y),
                    Mathf.Max(0.18f, b.size.z));
                col.size = sz;
                col.center = new Vector3(b.center.x, b.min.y + sz.y * 0.5f, b.center.z);
            }
            else
            {
                col.size = new Vector3(0.32f, 0.24f, 0.32f);
                col.center = new Vector3(0f, 0.12f, 0f);
            }
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.5f;
            rb.linearDamping = 2.0f;
            rb.angularDamping = 3.0f;
            WorldItemPickup pick = root.AddComponent<WorldItemPickup>();
            pick.Initialize(item, 1);

            if (id == "Torch")
            {
                AttachTorchFireVfx(root.transform, new Vector3(0f, 0.365f, 0f), fxFlameMat, fxSmokeMat, fxSparkMat, worldSpaceSparks: true);
                var wLightGo = new GameObject("WorldTorchLight");
                wLightGo.transform.SetParent(root.transform, false);
                wLightGo.transform.localPosition = new Vector3(0f, 0.40f, 0f);
                Light wl = wLightGo.AddComponent<Light>();
                wl.type = LightType.Point;
                wl.color = new Color(1.0f, 0.56f, 0.18f);
                wl.intensity = 6.5f;
                wl.range = 11.0f;
                wl.shadows = LightShadows.None;
                wl.enabled = true;
                GameFeelConfigSO feel = AssetDatabase.LoadAssetAtPath<GameFeelConfigSO>($"{Root}/Config/GameFeelConfig.asset");
                root.AddComponent<TorchLightFlicker>().ConfigureWorld(wl, feel);
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject SaveViewmodelPrefab(string id, Mesh mesh, Material[] mats, Material fxFlameMat, Material fxSmokeMat, Material fxSparkMat)
        {
            string path = $"{Root}/Prefabs/Items_Viewmodel/Viewmodel_{id}.prefab";
            var root = new GameObject($"Viewmodel_{id}");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;

            if (id == "Torch")
            {
                // Avoid ugly close-range self-shadow triangles from HeldTorchLight across the viewmodel stick/head
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                AttachTorchFireVfx(root.transform, new Vector3(0f, 0.365f, 0f), fxFlameMat, fxSmokeMat, fxSparkMat, worldSpaceSparks: false, compactFirstPerson: true);
                var tipAnchorGo = new GameObject("TorchTipAnchor");
                tipAnchorGo.transform.SetParent(root.transform, false);
                tipAnchorGo.transform.localPosition = new Vector3(0f, 0.375f, 0f);
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void AttachTorchFireVfx(Transform parent, Vector3 tipPos, Material fxFlameMat, Material fxSmokeMat, Material fxSparkMat, bool worldSpaceSparks, bool compactFirstPerson = false)
        {
            // Rotate particle Cone emitters -90Â° around X so flames, sparks & smoke rise strictly along +Y (NOT forward +Z)
            Quaternion emitUp = Quaternion.Euler(-90f, 0f, 0f);

            // 1. Hot incandescent white-gold inner core
            var coreGo = new GameObject("TorchCoreVfx");
            coreGo.transform.SetParent(parent, false);
            coreGo.transform.localPosition = tipPos;
            coreGo.transform.localRotation = emitUp;
            float coreSize = compactFirstPerson ? 0.11f : 0.16f;
            float flameSize = compactFirstPerson ? 0.185f : 0.28f;
            float flameSpeed = compactFirstPerson ? 0.70f : 0.95f;
            float sparkSize = compactFirstPerson ? 0.026f : 0.036f;
            ParticleSystem cps = ConfigureFireParticleSystem(coreGo, fxFlameMat, 22f, 0.26f, compactFirstPerson ? 0.48f : 0.62f, coreSize, 0.028f, new Color(2.4f, 1.95f, 1.05f, 0.98f), new Color(1.3f, 0.52f, 0.10f, 0f));
            var cMain = cps.main;
            cMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            cMain.prewarm = true;

            // 2. Vibrant orange-amber outer flame
            var flameGo = new GameObject("TorchFlameVfx");
            flameGo.transform.SetParent(parent, false);
            flameGo.transform.localPosition = tipPos + new Vector3(0f, 0.015f, 0f);
            flameGo.transform.localRotation = emitUp;
            ParticleSystem ps = ConfigureFireParticleSystem(flameGo, fxFlameMat, 32f, 0.48f, flameSpeed, flameSize, 0.048f, new Color(1.7f, 0.66f, 0.14f, 0.94f), new Color(0.95f, 0.22f, 0.04f, 0f));
            var psMain = ps.main;
            psMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            psMain.prewarm = true;
            var pNoise = ps.noise;
            pNoise.enabled = true;
            pNoise.strength = 0.22f;
            pNoise.frequency = 2.4f;

            // 3. Rising incandescent ember sparks
            var sparkGo = new GameObject("TorchSparksVfx");
            sparkGo.transform.SetParent(parent, false);
            sparkGo.transform.localPosition = tipPos + new Vector3(0f, 0.03f, 0f);
            sparkGo.transform.localRotation = emitUp;
            ParticleSystem sps = ConfigureFireParticleSystem(sparkGo, fxSparkMat, 16f, 0.90f, compactFirstPerson ? 1.05f : 1.35f, sparkSize, 0.06f, new Color(2.6f, 1.55f, 0.40f, 1f), new Color(1.0f, 0.30f, 0.05f, 0f));
            var spsMain = sps.main;
            spsMain.simulationSpace = worldSpaceSparks ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            spsMain.prewarm = true;
            var spNoise = sps.noise;
            spNoise.enabled = true;
            spNoise.strength = 0.45f;
            spNoise.frequency = 2.0f;

            // 4. Thin warm rising alpha-blended smoke wisp
            var smokeGo = new GameObject("TorchSmokeVfx");
            smokeGo.transform.SetParent(parent, false);
            smokeGo.transform.localPosition = tipPos + new Vector3(0f, 0.13f, 0f);
            smokeGo.transform.localRotation = emitUp;
            ParticleSystem mps = ConfigureFireParticleSystem(smokeGo, fxSmokeMat != null ? fxSmokeMat : fxFlameMat, 6.5f, 1.25f, 0.95f, 0.24f, 0.065f, new Color(0.26f, 0.24f, 0.22f, 0.24f), new Color(0.14f, 0.13f, 0.12f, 0f));
            var mMain = mps.main;
            mMain.simulationSpace = ParticleSystemSimulationSpace.World;
            mMain.prewarm = true;
        }

        private static GameObject BuildDeathPouchPrefab(Dictionary<PbrMatId, Material> pbrMats)
        {
            string path = $"{Root}/Prefabs/Items_World/Prefab_DeathPouch.prefab";
            var root = new GameObject("DeathPouch");
            Mesh mesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildDeathPouchMesh(out PbrMatId[] slots), Root + "/Art/Meshes/Mesh_DeathPouch.asset");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.20f, 0f);
            col.size = new Vector3(0.55f, 0.42f, 0.50f);
            root.AddComponent<DeathPouchInteractable>();
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static ParticleSystem ConfigureFireParticleSystem(
            GameObject go, Material mat, float rate, float life, float speed, float size, float shapeRad, Color startCol, Color endCol)
        {
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.72f, life * 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.7f, speed * 1.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.75f, size * 1.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = shapeRad;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(startCol, 0f), new GradientColorKey(endCol, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(startCol.a, 0.16f), new GradientAlphaKey(endCol.a, 1f) });
            col.color = g;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.65f),
                new Keyframe(0.35f, 1.0f),
                new Keyframe(1f, 0.15f)));

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (mat != null) rend.sharedMaterial = mat;
            return ps;
        }

        private static GameObject SaveBuildPrefab(
            string id,
            BuildPieceType type,
            Mesh mesh,
            Material[] mats,
            Dictionary<string, ItemDataSO> items,
            Dictionary<PbrMatId, Material> pbrMats,
            Material fxFlameMat,
            Material fxSmokeMat,
            Material fxSparkMat,
            ItemToastEventChannelSO itemToastEv,
            CraftingRecipeSO[] potRecipes = null,
            CookingPotSnapshotEventChannelSO cookingPotSnapEv = null,
            CookingPotActionEventChannelSO cookingPotActEv = null,
            StorageChestSnapshotEventChannelSO chestSnapEv = null,
            StorageChestActionEventChannelSO chestActEv = null,
            RadialMenuConfigSO radialConfig = null,
            RadialWheelSnapshotEventChannelSO radialSnapEv = null,
            RadialWheelSelectionEventChannelSO radialSelEv = null)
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
                lightGo.transform.localPosition = new Vector3(0f, 0.44f, 0f);
                Light fireLight = lightGo.AddComponent<Light>();
                fireLight.type = LightType.Point;
                fireLight.color = new Color(1.0f, 0.54f, 0.16f);
                fireLight.range = 16f;
                fireLight.intensity = 4.6f;
                fireLight.shadows = LightShadows.Soft;
                fireLight.shadowStrength = 0.85f;
                fireLight.shadowBias = 0.04f;
                fireLight.shadowNormalBias = 0.25f;

                var psGo = new GameObject("FlameParticles");
                psGo.transform.SetParent(root.transform, false);
                psGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);
                ParticleSystem flamePs = ConfigureFireParticleSystem(
                    psGo, fxFlameMat, 26f, 0.58f, 1.45f, 0.34f, 0.15f,
                    new Color(1.0f, 0.68f, 0.20f, 0.95f), new Color(1.0f, 0.26f, 0.04f, 0f));

                var sparksGo = new GameObject("EmberSparks");
                sparksGo.transform.SetParent(root.transform, false);
                sparksGo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                ParticleSystem sparksPs = ConfigureFireParticleSystem(
                    sparksGo, fxSparkMat, 12f, 1.35f, 2.1f, 0.045f, 0.22f,
                    new Color(1.0f, 0.88f, 0.42f, 1.0f), new Color(1.0f, 0.38f, 0.08f, 0f));
                var sVel = sparksPs.noise;
                sVel.enabled = true;
                sVel.strength = 0.85f;
                sVel.frequency = 1.6f;

                var smokeGo = new GameObject("SmokePlume");
                smokeGo.transform.SetParent(root.transform, false);
                smokeGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                ParticleSystem smokePs = ConfigureFireParticleSystem(
                    smokeGo, fxSmokeMat, 6.5f, 3.2f, 1.15f, 0.65f, 0.16f,
                    new Color(0.45f, 0.46f, 0.48f, 0.24f), new Color(0.65f, 0.66f, 0.68f, 0f));
                var smSize = smokePs.sizeOverLifetime;
                smSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.45f),
                    new Keyframe(1f, 1.85f)));
                var smNoise = smokePs.noise;
                smNoise.enabled = true;
                smNoise.strength = 0.42f;
                smNoise.frequency = 0.65f;

                Transform[] anchors = new Transform[3];
                for (int i = 0; i < 3; i++)
                {
                    var a = new GameObject($"GrillSlot_{i}");
                    a.transform.SetParent(root.transform, false);
                    a.transform.localPosition = new Vector3(-0.24f + i * 0.24f, 0.58f, 0f);
                    anchors[i] = a.transform;
                }
                root.AddComponent<CampfireStation>().Configure(fireLight, flamePs, anchors, 90f, new[] { sparksPs, smokePs });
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
                root.AddComponent<StorageChestStation>().Configure(chestSnapEv, chestActEv, 16, "Wooden Storage Chest");
            }
            else if (type == BuildPieceType.CropPlot)
            {
                var soilGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                soilGo.name = "SoilBed";
                Object.DestroyImmediate(soilGo.GetComponent<Collider>());
                soilGo.transform.SetParent(root.transform, false);
                soilGo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                soilGo.transform.localScale = new Vector3(1.38f, 0.14f, 1.38f);
                MeshRenderer soilRend = soilGo.GetComponent<MeshRenderer>();
                soilRend.sharedMaterial = pbrMats[PbrMatId.ForestFloor];

                var plantGo = new GameObject("GrowingPlant");
                plantGo.transform.SetParent(root.transform, false);
                plantGo.transform.localPosition = new Vector3(0f, 0.40f, 0f);
                plantGo.AddComponent<MeshFilter>().sharedMesh = items["WildBerry"].itemMesh;
                plantGo.AddComponent<MeshRenderer>().sharedMaterials = items["WildBerry"].worldPrefab.GetComponentInChildren<MeshRenderer>().sharedMaterials;

                CropPlotStation.CropRecipeEntry[] cropEntries = ItemCatalogBatch2Definitions.BuildAllCropPlotEntries(items);
                root.AddComponent<CropPlotStation>().Configure(cropEntries, plantGo.transform, soilRend, pbrMats[PbrMatId.ForestFloor], pbrMats[PbrMatId.SoilWet], itemToastEv);
            }
            else if (type == BuildPieceType.StoneSmelter)
            {
                root.AddComponent<SmelterStation>().Configure(items["IronOre"], items["IronIngot"]);
            }
            else if (type == BuildPieceType.DeadfallTrap)
            {
                BoxCollider trig = root.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.center = new Vector3(0f, 0.55f, 0f);
                trig.size = new Vector3(2.1f, 1.1f, 1.4f);

                var logGo = new GameObject("HeavyLogPivot");
                logGo.transform.SetParent(root.transform, false);
                logGo.transform.localPosition = new Vector3(0f, 1.38f, 0f);
                Mesh logMesh;
                Material[] logMats;
                if (EmberIsleAssetImporter.TryLoadBuildPieceFbx("DeadfallHeavyLog", pbrMats, out Mesh fbxLogMesh, out Material[] fbxLogMats))
                {
                    logMesh = fbxLogMesh;
                    logMats = fbxLogMats;
                }
                else
                {
                    Debug.LogWarning("[EmberIsleProjectBuilder] Missing BUILD_DeadfallHeavyLog.fbx; falling back to procedural mesh.");
                    logMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildDeadfallHeavyLogMesh(out PbrMatId[] logSlots), Root + "/Art/Meshes/Mesh_Build_DeadfallHeavyLog.asset");
                    logMats = ResolveMaterialArray(logSlots, pbrMats);
                }
                logGo.AddComponent<MeshFilter>().sharedMesh = logMesh;
                logGo.AddComponent<MeshRenderer>().sharedMaterials = logMats;
                root.AddComponent<DeadfallTrapStation>().Configure(logGo.transform, items["StickBundle"], 75f);
            }
            else if (type == BuildPieceType.BrazierPalisade)
            {
                BoxCollider trig = root.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.center = new Vector3(0f, 1.1f, 0f);
                trig.size = new Vector3(2.85f, 2.2f, 0.75f);

                var lightGo = new GameObject("PalisadeFireLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 2.08f, 0.30f);
                Light palLight = lightGo.AddComponent<Light>();
                palLight.type = LightType.Point;
                palLight.color = new Color(1.0f, 0.52f, 0.14f);
                palLight.range = 13f;
                palLight.intensity = 3.5f;
                palLight.shadows = LightShadows.None;

                var flameGo = new GameObject("PalisadeFlames");
                flameGo.transform.SetParent(root.transform, false);
                flameGo.transform.localPosition = new Vector3(0f, 1.92f, 0.30f);
                ParticleSystem palFlame = ConfigureFireParticleSystem(
                    flameGo, fxFlameMat, 18f, 0.50f, 1.25f, 0.28f, 0.14f,
                    new Color(1.0f, 0.68f, 0.20f, 0.92f), new Color(1.0f, 0.24f, 0.04f, 0f));

                root.AddComponent<BrazierPalisadeStation>().Configure(palLight, palFlame, 180f);
            }
            else if (type == BuildPieceType.CookingPot)
            {
                var lightGo = new GameObject("PotFireLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.34f, 0f);
                Light potLight = lightGo.AddComponent<Light>();
                potLight.type = LightType.Point;
                potLight.color = new Color(1.0f, 0.56f, 0.16f);
                potLight.range = 12f;
                potLight.intensity = 3.2f;
                potLight.shadows = LightShadows.None;

                var flameGo = new GameObject("PotFlames");
                flameGo.transform.SetParent(root.transform, false);
                flameGo.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                ParticleSystem potFlame = ConfigureFireParticleSystem(
                    flameGo, fxFlameMat, 20f, 0.45f, 1.05f, 0.28f, 0.16f,
                    new Color(1.0f, 0.68f, 0.20f, 0.92f), new Color(1.0f, 0.26f, 0.04f, 0f));

                var steamGo = new GameObject("PotSteam");
                steamGo.transform.SetParent(root.transform, false);
                steamGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                ParticleSystem potSteam = ConfigureFireParticleSystem(
                    steamGo, fxSmokeMat, 10f, 1.4f, 0.72f, 0.24f, 0.14f,
                    new Color(0.92f, 0.95f, 0.98f, 0.36f), new Color(0.88f, 0.92f, 0.96f, 0f));
                var stMain = potSteam.main;
                stMain.playOnAwake = false;

                root.AddComponent<CookingPotStation>().Configure(potRecipes, cookingPotSnapEv, cookingPotActEv, itemToastEv, potLight, potFlame, potSteam);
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
            bloom.intensity.Override(0.34f);
            bloom.scatter.Override(0.78f);
            bloom.highQualityFiltering.Override(true);

            if (!profile.TryGet(out ColorAdjustments colorAdj)) colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.18f);
            colorAdj.contrast.Override(6f);
            colorAdj.saturation.Override(6f);

            if (!profile.TryGet(out WhiteBalance wb)) wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(5f);
            wb.tint.Override(0f);

            if (!profile.TryGet(out ShadowsMidtonesHighlights smh)) smh = profile.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.97f, 0.99f, 1.03f, 0.03f));
            smh.midtones.Override(new Vector4(1.01f, 1.01f, 0.99f, 0.01f));
            smh.highlights.Override(new Vector4(1.03f, 1.01f, 0.96f, 0.01f));

            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.14f);
            vig.smoothness.Override(0.52f);

            if (!profile.TryGet(out ChromaticAberration ca)) ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.Override(0.025f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void BuildMainScene(
            Material terrainMat, Material waterMat, Material skyboxMat, Material ghostValidMat, Material ghostInvalidMat, Material blueprintSiteMat,
            Dictionary<PbrMatId, Material> pbrMats, Material fxFlameMat, Material fxSmokeMat, Material fxSparkMat,
            VitalsEventChannelSO vitalsEv, TimeEventChannelSO timeEv, InteractionPromptEventChannelSO promptEv,
            StringEventChannelSO toastEv, NarrativeEventChannelSO narrativeEv,
            ItemToastEventChannelSO itemToastEv, WorldBadgeEventChannelSO worldBadgeEv,
            InventorySnapshotEventChannelSO invSnapEv, CraftRequestEventChannelSO craftReqEv, InventoryActionEventChannelSO invActEv,
            BuildModeStateEventChannelSO buildStateEv, IntEventChannelSO selectPieceEv,
            CharacterProfileSO charProfile, CharacterProfileEventChannelSO charProfileEv, CharacterProfileEventChannelSO confirmCharEv, CharacterCreatorStateEventChannelSO creatorStateEv,
            GameFeelConfigSO feelConfig, SurvivalModeConfigSO[] modes,
            Dictionary<string, ItemDataSO> items, CraftingRecipeSO[] recipes, BuildPieceDataSO[] buildPieces,
            GameObject[] nodePrefabs, GameObject boarPrefab, GameObject stalkerPrefab,
            ProjectileArrow arrowPrefab, GameObject deathPouchPrefab, Mesh fpArmsMesh, Material[] fpArmMats,
            Mesh[] bodyMeshes, Material[][] bodyMatsPerPreset,
            Mesh[] hairMeshes, Material[][] hairMatsPerStyle,
            Mesh[] facialHairMeshes, Material[][] facialHairMatsPerStyle,
            Mesh[] accessoryMeshes, Material[][] accessoryMatsPerStyle,
            VolumeProfile volumeProfile, RenderTexture previewRt, RenderTexture toastPreviewRt, RenderTexture charPreviewRt, UiSpriteSet uiSprites,
            GameObject masterCharFbx = null, GameObject fpArmsFbx = null,
            RuntimeAnimatorController survivor3PCtrl = null, RuntimeAnimatorController fpArmsCtrl = null,
            Cubemap studioCubemap = null,
            CookingPotSnapshotEventChannelSO cookingPotSnapEv = null,
            CookingPotActionEventChannelSO cookingPotActEv = null,
            RadialMenuConfigSO radialConfig = null,
            RadialWheelSnapshotEventChannelSO radialSnapEv = null,
            RadialWheelSelectionEventChannelSO radialSelEv = null,
            StorageChestSnapshotEventChannelSO chestSnapEv = null,
            StorageChestActionEventChannelSO chestActEv = null,
            GameObject woodenRaftPrefab = null,
            GameObject explorerSailboatPrefab = null,
            GraphicsSettingsSnapshotEventChannelSO gfxSnapEv = null,
            GraphicsSettingsActionEventChannelSO gfxActEv = null)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0020f;

            // Sun Light
            var sunGo = new GameObject("SunLight");
            Light sunLight = sunGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.92f;
            sunLight.intensity = 1.45f;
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
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution = 256;
            probe.boxProjection = true;
            probe.size = new Vector3(440f, 120f, 440f);

            // Island Terrain (High-res smooth 4-Biome Triplanar PBR)
            var islandGo = new GameObject("EmberIsle_Terrain");
            islandGo.isStatic = true;
            Mesh islandMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildIslandTerrainMesh(), Root + "/Art/Meshes/Mesh_EmberIsle_Terrain.asset");
            islandGo.AddComponent<MeshFilter>().sharedMesh = islandMesh;
            islandGo.AddComponent<MeshRenderer>().sharedMaterial = terrainMat;
            MeshCollider terrainCol = islandGo.AddComponent<MeshCollider>();
            terrainCol.sharedMesh = islandMesh;
            Physics.SyncTransforms();

            // Batched Wind-Swaying Meadow Grass, Woodland Ferns & Shoreline Scenic Props
            var grassGo = new GameObject("EmberIsle_GrassField");
            Mesh grassMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildIslandGrassFieldMesh(out PbrMatId[] grassSlots), Root + "/Art/Meshes/Mesh_EmberIsle_GrassField.asset");
            grassGo.AddComponent<MeshFilter>().sharedMesh = grassMesh;
            grassGo.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(grassSlots, pbrMats);

            var fernGo = new GameObject("EmberIsle_FernField");
            Mesh fernMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildIslandFernFieldMesh(out PbrMatId[] fernSlots), Root + "/Art/Meshes/Mesh_EmberIsle_FernField.asset");
            fernGo.AddComponent<MeshFilter>().sharedMesh = fernMesh;
            fernGo.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(fernSlots, pbrMats);

            var propsGo = new GameObject("EmberIsle_ScenicProps");
            propsGo.isStatic = true;
            Mesh propsMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildIslandScenicPropsMesh(out PbrMatId[] propsSlots), Root + "/Art/Meshes/Mesh_EmberIsle_ScenicProps.asset");
            propsGo.AddComponent<MeshFilter>().sharedMesh = propsMesh;
            propsGo.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(propsSlots, pbrMats);
            propsGo.AddComponent<MeshCollider>().sharedMesh = propsMesh;

            // Realistic Multi-Wave Optical Refraction Ocean
            var oceanGo = new GameObject("EmberIsle_Ocean");
            Mesh oceanMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildOceanMesh(innerRadius: 215f, outerRadius: 1200f, gridRes: 96), Root + "/Art/Meshes/Mesh_EmberIsle_Ocean.asset");
            oceanGo.AddComponent<MeshFilter>().sharedMesh = oceanMesh;
            MeshRenderer oceanRend = oceanGo.AddComponent<MeshRenderer>();
            oceanRend.sharedMaterial = waterMat;
            oceanRend.shadowCastingMode = ShadowCastingMode.Off;

            // Player FPS Rig + First-Person Sculpted Arms (Spawn at Castaway Cove)
            float spawnY = SampleTerrainSurfaceY(terrainCol, 0f, -95f) + 0.08f;
            var playerGo = new GameObject("Player_FPS");
            playerGo.transform.position = new Vector3(0f, spawnY, -95f);

            const string playerPhysMatPath = Root + "/Config/PhysMat_PlayerCapsule.physicMaterial";
            PhysicsMaterial playerPhysMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(playerPhysMatPath);
            if (playerPhysMat == null)
            {
                playerPhysMat = new PhysicsMaterial("PhysMat_PlayerCapsule");
                AssetDatabase.CreateAsset(playerPhysMat, playerPhysMatPath);
            }
            playerPhysMat.staticFriction = 0f;
            playerPhysMat.dynamicFriction = 0f;
            playerPhysMat.bounciness = 0f;
            playerPhysMat.frictionCombine = PhysicsMaterialCombine.Minimum;
            playerPhysMat.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(playerPhysMat);

            CapsuleCollider playerCol = playerGo.AddComponent<CapsuleCollider>();
            playerCol.height = 1.85f;
            playerCol.radius = 0.38f;
            playerCol.center = new Vector3(0f, 0.925f, 0f);
            playerCol.sharedMaterial = playerPhysMat;

            Rigidbody playerRb = playerGo.AddComponent<Rigidbody>();
            playerRb.mass = 75f;
            playerRb.linearDamping = 0f;
            playerRb.angularDamping = 0.05f;
            playerRb.useGravity = false;
            playerRb.interpolation = RigidbodyInterpolation.Interpolate;
            playerRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            playerRb.constraints = RigidbodyConstraints.FreezeRotation;

            var camPivot = new GameObject("CameraPivot");
            camPivot.transform.SetParent(playerGo.transform, false);
            camPivot.transform.localPosition = new Vector3(0f, 1.62f, 0f);

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camPivot.transform, false);
            Camera mainCam = camGo.AddComponent<Camera>();
            mainCam.nearClipPlane = 0.08f;
            mainCam.farClipPlane = 1150f;
            mainCam.fieldOfView = 72f;
            mainCam.allowHDR = true;
            UniversalAdditionalCameraData camData = mainCam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.renderShadows = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
            camGo.AddComponent<AudioListener>();
            CinemachineImpulseSource impulse = camGo.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulse.ImpulseDefinition.ImpulseDuration = 0.20f;
            impulse.DefaultVelocity = new Vector3(0.08f, -0.14f, 0.06f);

            GameObject armsPivot;
            Transform armsMeshTransform;
            Renderer armsRend;
            GameObject handSocket;
            GameObject leftHandSocket = null;
            GameObject palmSocket = null;
            Animator fpAnimator = null;

            if (fpArmsFbx != null)
            {
                armsPivot = (GameObject)PrefabUtility.InstantiatePrefab(fpArmsFbx, camGo.transform);
                armsPivot.name = "FirstPersonArmsRoot";
                armsPivot.transform.localPosition = new Vector3(0.02f, -0.055f, 0.04f);
                armsPivot.transform.localRotation = Quaternion.identity;

                fpAnimator = armsPivot.GetComponent<Animator>();
                if (fpAnimator == null) fpAnimator = armsPivot.AddComponent<Animator>();
                if (fpArmsCtrl != null) fpAnimator.runtimeAnimatorController = fpArmsCtrl;
                fpAnimator.applyRootMotion = false;
                fpAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                fpAnimator.keepAnimatorStateOnDisable = true;

                armsMeshTransform = armsPivot.transform.Find("ArmsMesh") ?? EmberIsleAssetImporter.FindDeepChild(armsPivot.transform, "ArmsMesh");
                foreach (SkinnedMeshRenderer smr in armsPivot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.updateWhenOffscreen = true;
                    smr.shadowCastingMode = ShadowCastingMode.Off;
                }
                armsRend = armsMeshTransform != null
                    ? armsMeshTransform.GetComponentInChildren<Renderer>(true)
                    : armsPivot.GetComponentInChildren<Renderer>(true);

                Transform fpSocketBone = EmberIsleAssetImporter.FindDeepChild(armsPivot.transform, "ViewmodelHandSocket");
                handSocket = new GameObject("ViewmodelItemAnchor");
                handSocket.transform.SetParent(fpSocketBone != null ? fpSocketBone : armsPivot.transform, false);
                handSocket.transform.localPosition = Vector3.zero;
                handSocket.transform.localRotation = Quaternion.identity;

                Transform fpLeftSocketBone = EmberIsleAssetImporter.FindDeepChild(armsPivot.transform, "ViewmodelLeftHandSocket");
                leftHandSocket = new GameObject("ViewmodelLeftItemAnchor");
                leftHandSocket.transform.SetParent(fpLeftSocketBone != null ? fpLeftSocketBone : armsPivot.transform, false);
                leftHandSocket.transform.localPosition = Vector3.zero;
                leftHandSocket.transform.localRotation = Quaternion.identity;

                Transform fpPalmSocketBone = EmberIsleAssetImporter.FindDeepChild(armsPivot.transform, "ViewmodelPalmSocket");
                palmSocket = new GameObject("ViewmodelPalmItemAnchor");
                palmSocket.transform.SetParent(fpPalmSocketBone != null ? fpPalmSocketBone : armsPivot.transform, false);
                palmSocket.transform.localPosition = Vector3.zero;
                palmSocket.transform.localRotation = Quaternion.identity;
            }
            else
            {
                armsPivot = new GameObject("FirstPersonArmsRoot");
                armsPivot.transform.SetParent(camGo.transform, false);
                armsPivot.transform.localPosition = new Vector3(0.30f, -0.25f, 0.50f);

                var armsMeshGo = new GameObject("ArmsMesh");
                armsMeshGo.transform.SetParent(armsPivot.transform, false);
                armsMeshGo.AddComponent<MeshFilter>().sharedMesh = fpArmsMesh;
                armsRend = armsMeshGo.AddComponent<MeshRenderer>();
                armsRend.sharedMaterials = fpArmMats;
                armsMeshTransform = armsMeshGo.transform;

                handSocket = new GameObject("ViewmodelHandSocket");
                handSocket.transform.SetParent(armsPivot.transform, false);
            }

            // Single HeldTorchLight parented under playerGo (NOT _firstPersonArmsRoot) so it stays ON in BOTH 1P & F5 3P!
            var torchLightGo = new GameObject("HeldTorchLight");
            torchLightGo.transform.SetParent(playerGo.transform, false);
            torchLightGo.transform.localPosition = new Vector3(0.28f, 1.48f, 0.38f);
            Light torchLight = torchLightGo.AddComponent<Light>();
            torchLight.type = LightType.Point;
            torchLight.color = new Color(1.0f, 0.56f, 0.18f);
            torchLight.intensity = 11.4f;
            torchLight.range = 14.0f;
            torchLight.shadows = LightShadows.None;
            torchLight.shadowStrength = 0.70f;
            torchLight.shadowBias = 0.05f;
            torchLight.shadowNormalBias = 0.45f;
            torchLight.shadowNearPlane = 0.30f;
            var torchUal = torchLightGo.GetComponent<UniversalAdditionalLightData>() ?? torchLightGo.AddComponent<UniversalAdditionalLightData>();
            var torchUalSo = new SerializedObject(torchUal);
            SerializedProperty tierProp = torchUalSo.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if (tierProp != null)
            {
                tierProp.intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
                torchUalSo.ApplyModifiedPropertiesWithoutUndo();
            }
            torchLight.enabled = false;
            TorchLightFlicker torchFlicker = torchLightGo.AddComponent<TorchLightFlicker>();

            // Third-person Avatar rig (ShadowsOnly in 1P, Visible in F5 3P Back/Front; no colliders)
            GameObject tpAvatarGo;
            GameObject[] tpBodies;
            GameObject[] tpHairs;
            GameObject[] tpFacials;
            GameObject[] tpAccs;
            GameObject[] tpOutfitDetails = null;
            Animator tpAnimator = null;
            GameObject tpHandSocket;
            GameObject tpLeftHandSocket = null;
            GameObject tpPalmSocket = null;
            HairSpringBone tpHairSpring = null;
            HumanoidFootIkDriver tpFootIk = null;

            if (masterCharFbx != null)
            {
                tpAvatarGo = (GameObject)PrefabUtility.InstantiatePrefab(masterCharFbx, playerGo.transform);
                tpAvatarGo.name = "ThirdPersonAvatar";
                tpAvatarGo.transform.localPosition = Vector3.zero;
                tpAvatarGo.transform.localRotation = Quaternion.identity;

                tpAnimator = tpAvatarGo.GetComponent<Animator>();
                if (tpAnimator == null) tpAnimator = tpAvatarGo.AddComponent<Animator>();
                if (survivor3PCtrl != null) tpAnimator.runtimeAnimatorController = survivor3PCtrl;
                tpAnimator.applyRootMotion = false;
                tpAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                foreach (SkinnedMeshRenderer smr in tpAvatarGo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.updateWhenOffscreen = true;
                }

                EmberIsleAssetImporter.CollectCharacterVariantGroups(
                    tpAvatarGo.transform, out tpBodies, out tpHairs, out tpFacials, out tpAccs, out tpOutfitDetails);

                Transform tpSocketBone = EmberIsleAssetImporter.FindDeepChild(tpAvatarGo.transform, "RightHand_GripSocket");
                tpHandSocket = new GameObject("ThirdPersonHandSocket");
                tpHandSocket.transform.SetParent(tpSocketBone != null ? tpSocketBone : tpAvatarGo.transform, false);
                tpHandSocket.transform.localPosition = Vector3.zero;
                tpHandSocket.transform.localRotation = Quaternion.identity;

                Transform tpLeftSocketBone = EmberIsleAssetImporter.FindDeepChild(tpAvatarGo.transform, "LeftHand_GripSocket");
                tpLeftHandSocket = new GameObject("ThirdPersonLeftHandSocket");
                tpLeftHandSocket.transform.SetParent(tpLeftSocketBone != null ? tpLeftSocketBone : tpAvatarGo.transform, false);
                tpLeftHandSocket.transform.localPosition = Vector3.zero;
                tpLeftHandSocket.transform.localRotation = Quaternion.identity;

                Transform tpPalmSocketBone = EmberIsleAssetImporter.FindDeepChild(tpAvatarGo.transform, "RightHand_PalmSocket");
                tpPalmSocket = new GameObject("ThirdPersonPalmSocket");
                tpPalmSocket.transform.SetParent(tpPalmSocketBone != null ? tpPalmSocketBone : tpAvatarGo.transform, false);
                tpPalmSocket.transform.localPosition = Vector3.zero;
                tpPalmSocket.transform.localRotation = Quaternion.identity;

                tpHairSpring = EmberIsleAssetImporter.WireHairSpringBone(tpAvatarGo.transform, feelConfig, playerGo.transform, isStudio: false);
                tpFootIk = tpAvatarGo.AddComponent<HumanoidFootIkDriver>();
                tpFootIk.Configure(feelConfig, Physics.DefaultRaycastLayers);

                PrefabUtility.SaveAsPrefabAsset(tpAvatarGo, Root + "/Prefabs/Character/Prefab_Survivor_3P.prefab");
            }
            else
            {
                tpAvatarGo = new GameObject("ThirdPersonAvatar");
                tpAvatarGo.transform.SetParent(playerGo.transform, false);

                GameObject[] BuildPlayerAvatarGroup(string prefix, Mesh[] meshes, Material[][] matsPerMesh, bool firstActive)
                {
                    int n = meshes != null ? meshes.Length : 0;
                    var arr = new GameObject[n];
                    for (int i = 0; i < n; i++)
                    {
                        var go = new GameObject($"{prefix}_{i}");
                        go.transform.SetParent(tpAvatarGo.transform, false);
                        if (meshes[i] != null)
                        {
                            go.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                            Material[] mats = (matsPerMesh != null && i < matsPerMesh.Length) ? matsPerMesh[i] : null;
                            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                        }
                        go.SetActive(firstActive && i == 0);
                        arr[i] = go;
                    }
                    return arr;
                }

                tpBodies = BuildPlayerAvatarGroup("TP_Body", bodyMeshes, bodyMatsPerPreset, true);
                tpHairs = BuildPlayerAvatarGroup("TP_Hair", hairMeshes, hairMatsPerStyle, true);
                tpFacials = BuildPlayerAvatarGroup("TP_Facial", facialHairMeshes, facialHairMatsPerStyle, false);
                tpAccs = BuildPlayerAvatarGroup("TP_Accessory", accessoryMeshes, accessoryMatsPerStyle, false);

                tpHandSocket = new GameObject("ThirdPersonHandSocket");
                tpHandSocket.transform.SetParent(tpAvatarGo.transform, false);
                tpHandSocket.transform.localPosition = new Vector3(0.30f, 1.05f, 0.34f);
                tpHandSocket.transform.localRotation = Quaternion.Euler(14f, 0f, -6f);
            }

            torchFlicker.ConfigureHeld(torchLight, handSocket.transform, tpHandSocket.transform, feelConfig, fpArmsFbx != null ? new Vector3(0f, 0.38f, 0.015f) : new Vector3(0f, 0.34f, 0.05f), timeEv);
            playerGo.AddComponent<PlayerInputReader>();
            playerGo.AddComponent<FirstPersonController>().Configure(camPivot.transform, feelConfig, impulse);
            ViewmodelRigController vmRig = playerGo.AddComponent<ViewmodelRigController>();
            vmRig.Configure(handSocket.transform, armsPivot.transform, torchLight, feelConfig, fpAnimator, leftHandSocket != null ? leftHandSocket.transform : null, torchFlicker, palmSocket != null ? palmSocket.transform : null);
            playerGo.AddComponent<BaseBuildingController>().Configure(camPivot.transform, buildPieces, ghostValidMat, ghostInvalidMat, blueprintSiteMat, itemToastEv, buildStateEv, selectPieceEv);
            playerGo.AddComponent<RadialWheelController>().Configure(radialSnapEv, radialSelEv);
            var playerSurv = playerGo.AddComponent<PlayerSurvivalController>();
            playerSurv.Configure(camPivot.transform, vmRig, feelConfig, vitalsEv, toastEv, items["WoodArrow"], arrowPrefab, deathPouchPrefab, itemToastEv, invSnapEv, craftReqEv, invActEv);
            playerSurv.ConfigureGrassHarvestItems(items["PlantFiber"], items["FreshGrassBlade"], items["WheatSeed"]);
            playerGo.AddComponent<PlayerInteractionController>().Configure(camPivot.transform, promptEv, worldBadgeEv);
            string[] fishIds = FishingRegionResolver.GetAllCatchableIds();
            var fishCatalog = new List<ItemDataSO>(fishIds.Length);
            for (int fi = 0; fi < fishIds.Length; fi++)
            {
                if (items.TryGetValue(fishIds[fi], out ItemDataSO fso) && fso != null) fishCatalog.Add(fso);
            }
            playerGo.AddComponent<CoastalFishingController>().Configure(camPivot.transform, handSocket.transform, items["CoastalTrout"], items["LagoonPerch"], itemToastEv, fishCatalog.ToArray());
            playerGo.AddComponent<BoatDeploymentController>().Configure(camPivot.transform, woodenRaftPrefab, explorerSailboatPrefab, ghostValidMat, ghostInvalidMat);
            playerGo.AddComponent<CharacterAppearanceSync>().Configure(
                charProfile, charProfileEv, armsPivot, armsMeshTransform, armsRend,
                tpAvatarGo, tpBodies, tpHairs, tpFacials, tpAccs, tpHandSocket.transform, tpOutfitDetails, tpAnimator,
                tpLeftHandSocket != null ? tpLeftHandSocket.transform : null, tpHairSpring, tpFootIk, feelConfig, torchFlicker,
                tpPalmSocket != null ? tpPalmSocket.transform : null);

            // Ambient drifting sunlit dust motes / forest pollen attached subtly near player
            var atmoGo = new GameObject("IslandAtmosphereParticles");
            atmoGo.transform.SetParent(playerGo.transform, false);
            atmoGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            ParticleSystem atmoPs = atmoGo.AddComponent<ParticleSystem>();
            var amain = atmoPs.main;
            amain.startLifetime = 6.5f;
            amain.startSpeed = 0.25f;
            amain.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
            amain.startColor = new Color(1.0f, 0.94f, 0.78f, 0.45f);
            amain.simulationSpace = ParticleSystemSimulationSpace.World;
            amain.maxParticles = 90;
            var aem = atmoPs.emission;
            aem.rateOverTime = 12f;
            var ashape = atmoPs.shape;
            ashape.shapeType = ParticleSystemShapeType.Box;
            ashape.scale = new Vector3(18f, 5f, 18f);
            var anoise = atmoPs.noise;
            anoise.enabled = true;
            anoise.strength = 0.35f;
            anoise.frequency = 0.4f;
            if (fxSparkMat != null) atmoGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = fxSparkMat;

            // Weather Particle Systems (Rainstorm & Volcanic Ashfall)
            var rainGo = new GameObject("Weather_RainParticles");
            rainGo.transform.position = new Vector3(0f, 16f, -95f);
            ParticleSystem rainPs = rainGo.AddComponent<ParticleSystem>();
            var rmain = rainPs.main;
            rmain.playOnAwake = false;
            rmain.startLifetime = 0.9f;
            rmain.startSpeed = 24f;
            rmain.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
            rmain.startColor = new Color(0.76f, 0.86f, 0.96f, 0.55f);
            rmain.simulationSpace = ParticleSystemSimulationSpace.World;
            rmain.maxParticles = 600;
            rainGo.transform.rotation = Quaternion.Euler(84f, 0f, 0f);
            var rem = rainPs.emission;
            rem.rateOverTime = 0f;
            var rshape = rainPs.shape;
            rshape.shapeType = ParticleSystemShapeType.Box;
            rshape.scale = new Vector3(26f, 26f, 2f);
            var rrend = rainGo.GetComponent<ParticleSystemRenderer>();
            rrend.renderMode = ParticleSystemRenderMode.Stretch;
            rrend.lengthScale = 6f;
            if (fxSparkMat != null) rrend.sharedMaterial = fxSparkMat;

            var ashGo = new GameObject("Weather_AshParticles");
            ashGo.transform.position = new Vector3(0f, 10f, -95f);
            ParticleSystem ashPs = ashGo.AddComponent<ParticleSystem>();
            var ashMain = ashPs.main;
            ashMain.playOnAwake = false;
            ashMain.startLifetime = 4.8f;
            ashMain.startSpeed = 0.9f;
            ashMain.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            ashMain.startColor = new Color(0.95f, 0.48f, 0.20f, 0.72f);
            ashMain.simulationSpace = ParticleSystemSimulationSpace.World;
            ashMain.maxParticles = 240;
            ashGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var ashEm = ashPs.emission;
            ashEm.rateOverTime = 0f;
            var ashShape = ashPs.shape;
            ashShape.shapeType = ParticleSystemShapeType.Box;
            ashShape.scale = new Vector3(24f, 24f, 4f);
            var ashNoise = ashPs.noise;
            ashNoise.enabled = true;
            ashNoise.strength = 0.65f;
            if (fxSparkMat != null) ashGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = fxSparkMat;

            // Managers
            var managersGo = new GameObject("_Managers");
            managersGo.AddComponent<AudioManager>().Configure(feelConfig);
            managersGo.AddComponent<ImpactVfxManager>().Configure(fxSmokeMat, fxSparkMat);
            managersGo.AddComponent<DayNightController>().Configure(sunLight, skyboxMat, timeEv, toastEv, probe);
            managersGo.AddComponent<WeatherController>().Configure(rainPs, ashPs, toastEv);
            managersGo.AddComponent<WorldExplorationManager>().Configure(toastEv);
            managersGo.AddComponent<WorldSpawnerDirector>().Configure(stalkerPrefab, boarPrefab);

            foreach (string key in new List<string>(items.Keys))
            {
                if (items[key] == null)
                {
                    items[key] = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{Root}/Config/Items/Item_{key}.asset");
                }
            }
            ItemDataSO[] allItemsArr = new List<ItemDataSO>(items.Values).ToArray();
            TextAsset inkAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Narrative/emberisle_story.ink");
            managersGo.AddComponent<NarrativeManager>().ConfigureRuntime(inkAsset, narrativeEv, allItemsArr);
            managersGo.AddComponent<SaveLoadManager>().Configure(allItemsArr, toastEv, woodenRaftPrefab, explorerSailboatPrefab);
            FloatingOriginManager floatingOrigin = managersGo.AddComponent<FloatingOriginManager>();
            GameObject[] deepOrePrefabs = BuildDeepOreVeinPrefabs(items, pbrMats);
            SoundscapeConfigSO soundscapeConfig = BuildOrUpdateSoundscapeConfig();
            managersGo.AddComponent<DynamicSoundscapeManager>().Configure(soundscapeConfig);
            managersGo.AddComponent<WorldChunkManager>().Configure(terrainMat, islandGo, oceanGo.transform, deepOrePrefabs, WorldTerrainConfig.CanonicalSeed);

            // Wave 3: Chunk-based random vegetation & Zero-GC GPU-instanced foliage (Grass, Fern, DryGrass)
            Mesh instGrassMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildSingleGrassTuftMesh(out _), Root + "/Art/Meshes/Mesh_Instanced_GrassTuft.asset");
            Mesh instFernMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildSingleFernTuftMesh(out _), Root + "/Art/Meshes/Mesh_Instanced_FernTuft.asset");
            Mesh instDryGrassMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildSingleDryGrassTuftMesh(out _), Root + "/Art/Meshes/Mesh_Instanced_DryGrassTuft.asset");
            Material instGrassMat = pbrMats[PbrMatId.GrassField];
            Material instFernMat = pbrMats[PbrMatId.FernCard];
            Material instDryGrassMat = pbrMats[PbrMatId.DryGrassCard];
            if (instGrassMat != null) instGrassMat.enableInstancing = true;
            if (instFernMat != null) instFernMat.enableInstancing = true;
            if (instDryGrassMat != null) instDryGrassMat.enableInstancing = true;
            managersGo.AddComponent<ChunkVegetationStreamer>().Configure(
                nodePrefabs,
                new[] { instGrassMesh, instFernMesh, instDryGrassMesh },
                new[] { instGrassMat, instFernMat, instDryGrassMat });

            // Wave 1 (v33a) + Wave 2 (v33b): Procedural Biome Structure Scattering + Wilderness Loot Chests
            ItemDataSO[] commonLoot = { items["PlantFiber"], items["StickBundle"], items["IronIngot"], items["HerbBandage"], items["GrilledFish"], items["WoodArrow"] };
            ItemDataSO[] rareLoot = { items["AncientShard"], items["IronIngot"], items["CopperIngot"], items["HerbBandage"], items["HeartyStew"], items["RadioBattery"] };
            GameObject[] structPrefabs = BuildProceduralStructurePrefabs(pbrMats, buildPieces[7].placedPrefab, chestSnapEv, chestActEv, commonLoot, rareLoot);
            managersGo.AddComponent<ChunkStructureStreamer>().Configure(structPrefabs);
            managersGo.AddComponent<TitleScreenCameraDirector>();

            playerGo.AddComponent<VoxelExcavationController>().Configure(allItemsArr, toastEv);

            ItemDataSO[] starterKit =
            {
                items["StoneAxe"],
                items["Torch"],
                items["WaterFlask"],
                items["WildBerry"],
                items["CastawayJournal"],
                items["StickBundle"]
            };
            GameSessionManager gsm = managersGo.AddComponent<GameSessionManager>();
            gsm.Configure(modes, starterKit);
            gsm.ConfigureCharacterCreation(charProfile, charProfileEv, confirmCharEv, creatorStateEv);
            gsm.ConfigureGraphicsEvents(gfxSnapEv, gfxActEv);
            gsm.ConfigureProceduralStarterCamp(
                buildPieces[4].placedPrefab,
                buildPieces[7].placedPrefab,
                new[] { items["WoodLog"], items["PlantFiber"], items["WildBerry"], items["WoodenRaft"] },
                new[] { 6, 8, 4, 1 });

            // 1. CASTAWAY COVE (0, -95): Starter Campfire, CropPlot, DeadfallTrap, BrazierPalisade, Journal, Wooden Jetty, Beach Pickups
            PlacePrefabOnTerrain(terrainCol, buildPieces[4].placedPrefab, new Vector3(3.5f, 0f, -92f), 0f, sinkOffset: -0.02f);
            // Starter 16-slot Storage Chest right beside Castaway Cove camp (serialized starter supplies persist into PlayMode!)
            if (TrySampleTerrainHit(terrainCol, 4.8f, -90.6f, out RaycastHit chestHit))
            {
                var starterChestGo = (GameObject)PrefabUtility.InstantiatePrefab(buildPieces[7].placedPrefab);
                starterChestGo.name = "Build_StorageChest";
                starterChestGo.transform.SetPositionAndRotation(new Vector3(4.8f, chestHit.point.y - 0.02f, -90.6f), Quaternion.Euler(0f, -135f, 0f));
                var stComp = starterChestGo.GetComponent<StorageChestStation>();
                if (stComp != null)
                {
                    stComp.Configure(chestSnapEv, chestActEv, 16, "Camp Storage Chest", "chest_starter_cove");
                    stComp.SetSerializedStarterSupplies(
                        new[] { items["WoodLog"], items["PlantFiber"], items["WildBerry"], items["WoodenRaft"] },
                        new[] { 6, 8, 4, 1 });
                }
            }
            GameObject potPrefab = (buildPieces.Length > 13 && buildPieces[13] != null && buildPieces[13].placedPrefab != null)
                ? buildPieces[13].placedPrefab
                : AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/BuildPieces/Build_CookingPot.prefab");
            if (potPrefab != null)
            {
                PlacePrefabOnTerrain(terrainCol, potPrefab, new Vector3(1.4f, 0f, -89.8f), -25f, sinkOffset: -0.02f);
                Debug.Log("[EmberIsleProjectBuilder] Placed starter CookingPotStation in Castaway Cove at (1.4, y, -89.8).");
            }
            else
            {
                Debug.LogWarning("[EmberIsleProjectBuilder] Build_CookingPot.prefab missing; starter CookingPotStation was not placed.");
            }
            PlacePrefabOnTerrain(terrainCol, buildPieces[9].placedPrefab, new Vector3(6.2f, 0f, -90.5f), 15f, sinkOffset: -0.02f);
            PlacePrefabOnTerrain(terrainCol, buildPieces[11].placedPrefab, new Vector3(8.8f, 0f, -86.5f), -25f, sinkOffset: -0.02f);
            PlacePrefabOnTerrain(terrainCol, buildPieces[12].placedPrefab, new Vector3(-6.2f, 0f, -87.5f), 22f, sinkOffset: -0.02f);
            PlaceNarrativeMarker(terrainCol, "CastawayJournal_Relic", items["CastawayJournal"].worldPrefab, new Vector3(-2.8f, 0f, -93f), "castaway_journal_1", "Read Washed-Ashore Journal", "Act I Lore");
            PlaceStaticMesh(terrainCol, "Landmark_WoodenJetty", ProceduralItemMeshGenerator.BuildWoodenJettyMesh(out PbrMatId[] jSlots), jSlots, pbrMats, new Vector3(18f, 0.45f, -112f), 12f, snapTerrain: false);

            SpawnWorldPickup(scene, terrainCol, "StickBundle", items["StickBundle"], new Vector3(2.2f, 0f, -97.5f));
            SpawnWorldPickup(scene, terrainCol, "StickBundle", items["StickBundle"], new Vector3(-3.2f, 0f, -98f));
            SpawnWorldPickup(scene, terrainCol, "FlintStone", items["FlintStone"], new Vector3(4.8f, 0f, -95.5f));
            SpawnWorldPickup(scene, terrainCol, "FlintStone", items["FlintStone"], new Vector3(-4.5f, 0f, -94f));
            SpawnWorldPickup(scene, terrainCol, "PlantFiber", items["PlantFiber"], new Vector3(0.1f, 0f, -92.5f));
            SpawnWorldPickup(scene, terrainCol, "EmberHerbSeed", items["EmberHerbSeed"], new Vector3(5.6f, 0f, -93.2f));
            SpawnWorldPickup(scene, terrainCol, "SunRootSeed", items["SunRootSeed"], new Vector3(6.8f, 0f, -93.0f));
            SpawnWorldPickup(scene, terrainCol, "CarrotSeed", items["CarrotSeed"], new Vector3(7.6f, 0f, -92.6f));
            SpawnWorldPickup(scene, terrainCol, "TomatoSeed", items["TomatoSeed"], new Vector3(8.2f, 0f, -91.8f));
            SpawnWorldPickup(scene, terrainCol, "WheatSeed", items["WheatSeed"], new Vector3(7.4f, 0f, -89.2f));
            SpawnWorldPickup(scene, terrainCol, "PotatoSeed", items["PotatoSeed"], new Vector3(5.4f, 0f, -88.8f));
            SpawnWorldPickup(scene, terrainCol, "PumpkinSeed", items["PumpkinSeed"], new Vector3(6.4f, 0f, -88.4f));
            SpawnWorldPickup(scene, terrainCol, "RedApple", items["RedApple"], new Vector3(4.6f, 0f, -91.2f));
            SpawnWorldPickup(scene, terrainCol, "FishingRod", items["FishingRod"], new Vector3(14.5f, 0f, -104f));

            // 2. WHISPERING PINES (-5, -10): Hunter's Watchtower, Supply Crate, Ancient Brazier
            PlaceStaticMesh(terrainCol, "Landmark_Watchtower", ProceduralItemMeshGenerator.BuildWatchtowerMesh(out PbrMatId[] wtSlots), wtSlots, pbrMats, new Vector3(-12f, 0f, -16f), 25f);
            PlaceLootCrate(terrainCol, "Ranger's Supply Crate", new Vector3(-8.5f, 0f, -15f), 40f, pbrMats, new[] { items["WoodArrow"], items["HerbBandage"], items["CookedMeat"] }, new[] { 10, 2, 2 });
            PlaceLootCrate(terrainCol, "Orchard Supply Crate", new Vector3(-6.2f, 0f, -18.5f), -15f, pbrMats,
                new[] { items["RedApple"], items["GreenPear"], items["IslandPeach"], items["GoldenLemon"], items["WildOrange"], items["WildAcorn"], items["WildHoneycomb"] },
                new[] { 3, 3, 3, 2, 2, 6, 2 });
            PlaceAncientBrazier(terrainCol, "Brazier_WhisperingPines", new Vector3(-15f, 0f, -20f), pbrMats, fxFlameMat, startLit: false);

            // 3. SHIPWRECK REEF (105, -62): Beached Shipwreck Hull, Captain's Log, 2 Salvage Crates
            PlaceStaticMesh(terrainCol, "Landmark_ShipwreckHull", ProceduralItemMeshGenerator.BuildShipwreckHullMesh(out PbrMatId[] swSlots), swSlots, pbrMats, new Vector3(106f, -0.2f, -64f), -35f, snapTerrain: true, extraTiltZ: 11f);
            PlaceNarrativeMarker(terrainCol, "ShipwreckLog_Relic", items["CastawayJournal"].worldPrefab, new Vector3(102f, 0f, -61f), "shipwreck_captains_log", "Read Captain's Waterlogged Log", "Shipwreck Reef Lore");
            PlaceLootCrate(terrainCol, "Shipwreck Armory Crate", new Vector3(108f, 0f, -59f), 110f, pbrMats, new[] { items["IronIngot"], items["WoodArrow"], items["HerbBandage"] }, new[] { 3, 12, 2 });
            PlaceLootCrate(terrainCol, "Shipwreck Quartermaster Crate", new Vector3(99f, 0f, -66f), -25f, pbrMats, new[] { items["RadioBattery"], items["WaterFlask"], items["CookedMeat"] }, new[] { 1, 1, 2 });
            PlaceLootCrate(terrainCol, "Tropical Cargo Crate", new Vector3(103.5f, 0f, -68.0f), 45f, pbrMats,
                new[] { items["Coconut"], items["IslandBanana"], items["TurnipSeed"], items["CornSeed"], items["CabbageSeed"], items["StrawberrySeed"] },
                new[] { 3, 4, 4, 4, 4, 4 });

            // 4. EMERALD LAGOON (-102, -8): Stone Bridge Arch, Freshwater Spring, Supply Crate
            PlaceStaticMesh(terrainCol, "Landmark_StoneBridge", ProceduralItemMeshGenerator.BuildStoneBridgeArchMesh(out PbrMatId[] sbSlots), sbSlots, pbrMats, new Vector3(-92f, 0f, -16f), -42f);
            PlaceFreshwaterSpring(terrainCol, new Vector3(-102f, 0.1f, -8f), pbrMats);
            PlaceLootCrate(terrainCol, "Lagoon Explorer Crate", new Vector3(-96f, 0f, -21f), 65f, pbrMats, new[] { items["BerrySeed"], items["MushroomSoup"], items["HerbBandage"] }, new[] { 5, 1, 2 });
            PlaceLootCrate(terrainCol, "Botanist Satchel Crate", new Vector3(-99.5f, 0f, -19.0f), -30f, pbrMats,
                new[] { items["OnionSeed"], items["GarlicSeed"], items["ChiliPepperSeed"], items["Sunflower"], items["CrimsonRose"], items["CoastalDaisy"], items["NightLotus"], items["SilverSage"] },
                new[] { 4, 4, 4, 3, 3, 3, 2, 4 });

            // 5. SIGNAL CLIFFS (92, 82): Coastal Radio Relay Tower & Bunker, Beacon Light, Radio Log, Crate
            PlaceStaticMesh(terrainCol, "Landmark_RadioTower", ProceduralItemMeshGenerator.BuildRadioTowerMesh(out PbrMatId[] rtSlots), rtSlots, pbrMats, new Vector3(92f, 0f, 82f), 20f);
            var towerBeaconGo = new GameObject("RadioTower_BeaconLight");
            float towerBaseY = SampleFootprintMinY(terrainCol, 92f, 82f, 2.2f);
            towerBeaconGo.transform.position = new Vector3(92f, towerBaseY + 21.0f, 82f);
            Light beaconLight = towerBeaconGo.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.color = new Color(1.0f, 0.18f, 0.16f);
            beaconLight.range = 24f;
            beaconLight.intensity = 5.5f;
            beaconLight.shadows = LightShadows.None;
            PlaceNarrativeMarker(terrainCol, "CoastalRadio_Transceiver", items["RadioBattery"].worldPrefab, new Vector3(94.2f, 0f, 80.5f), "coastal_radio_log", "Inspect Coastal Radio Relay", "Act II Lore");
            SpawnWorldPickup(scene, terrainCol, "RadioBattery", items["RadioBattery"], new Vector3(96f, 0f, 84f));
            PlaceLootCrate(terrainCol, "Signal Bunker Crate", new Vector3(88f, 0f, 84f), -18f, pbrMats, new[] { items["IronIngot"], items["WoodArrow"], items["Torch"] }, new[] { 2, 10, 1 });

            // 6. ASHEN CALDERA (-88, 92): 3 Basalt Ruins Arches, Ancient Conduit, Scorched Tablet, 3 Braziers, Crater Light & Crate
            for (int a = 0; a < 3; a++)
            {
                float ang = (a / 3f) * Mathf.PI * 2f + 0.35f;
                Vector3 archPos = new Vector3(-88f + Mathf.Cos(ang) * 14f, 0f, 92f + Mathf.Sin(ang) * 14f);
                PlaceStaticMesh(terrainCol, $"Landmark_CalderaArch_{a}", ProceduralItemMeshGenerator.BuildCalderaRuinsArchMesh(out PbrMatId[] caSlots), caSlots, pbrMats, archPos, -ang * Mathf.Rad2Deg + 90f);
            }
            PlaceAncientConduit(terrainCol, new Vector3(-88f, 0f, 92f), pbrMats, items["AncientShard"].worldPrefab);
            PlaceNarrativeMarker(terrainCol, "CalderaTablet_Relic", items["CastawayJournal"].worldPrefab, new Vector3(-80f, 0f, 85f), "caldera_tablet_lore", "Read Scorched Basalt Tablet", "Ashen Caldera Lore");
            PlaceAncientBrazier(terrainCol, "Brazier_CalderaEast", new Vector3(-76f, 0f, 82f), pbrMats, fxFlameMat, startLit: true);
            PlaceAncientBrazier(terrainCol, "Brazier_CalderaNorth", new Vector3(-88f, 0f, 104f), pbrMats, fxFlameMat, startLit: false);
            PlaceAncientBrazier(terrainCol, "Brazier_CalderaWest", new Vector3(-100f, 0f, 88f), pbrMats, fxFlameMat, startLit: false);
            PlaceLootCrate(terrainCol, "Caldera Relic Cache", new Vector3(-83f, 0f, 97f), 145f, pbrMats, new[] { items["AncientShard"], items["MushroomSoup"], items["IronIngot"] }, new[] { 1, 2, 2 });

            var magmaLightGo = new GameObject("Caldera_MagmaGlowLight");
            magmaLightGo.transform.position = new Vector3(-88f, SampleTerrainSurfaceY(terrainCol, -88f, 92f) + 2.5f, 92f);
            Light magmaLight = magmaLightGo.AddComponent<Light>();
            magmaLight.type = LightType.Point;
            magmaLight.color = new Color(1.0f, 0.38f, 0.08f);
            magmaLight.range = 28f;
            magmaLight.intensity = 3.2f;
            magmaLight.shadows = LightShadows.None;

            // Biome Resource Clusters across 370m Mega-Island (215 natural nodes)
            var rng = new System.Random(2026);
            int spawnedNodes = 0;
            for (int i = 0; i < 800 && spawnedNodes < 215; i++)
            {
                float x = Mathf.Lerp(-148f, 148f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-122f, 138f, (float)rng.NextDouble());
                if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, -95f)) < 11f) continue; // keep landing clear
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-88f, 92f)) < 26f) continue; // keep caldera floor clear
                if (Vector2.Distance(new Vector2(x, z), new Vector2(92f, 82f)) < 9f) continue;  // keep radio pad clear
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-12f, -16f)) < 7f) continue; // keep watchtower clear

                if (!TrySampleTerrainHit(terrainCol, x, z, out RaycastHit hit)) continue;
                float h = hit.point.y;
                if (h < 1.35f || hit.normal.y < 0.72f) continue; // skip shoreline water & sheer cliffs

                RegionId reg = IslandRegionCatalog.GetRegionAt(new Vector3(x, h, z)).id;
                int idx;
                if (reg == RegionId.SignalCliffs || reg == RegionId.AshenCaldera || h > 10.5f)
                {
                    int orePick = i % 4;
                    idx = orePick == 0 ? 1 : (orePick == 1 ? 2 : (orePick == 2 ? 5 : 6)); // Flint, Iron, Copper, Coal
                }
                else if (reg == RegionId.EmeraldLagoon)
                {
                    int lagPick = i % 6;
                    idx = lagPick == 0 ? 4 : (lagPick == 1 ? 3 : (lagPick == 2 ? 7 : (lagPick == 3 ? 8 : (lagPick == 4 ? 9 : 0)))); // Mushrooms, Berries, Herbs, Flowers, Aloe, Pines
                }
                else if (reg == RegionId.ShipwreckReef)
                {
                    int reefPick = i % 3;
                    idx = reefPick == 0 ? 1 : (reefPick == 1 ? 3 : 9); // Flint, Berries, Aloe
                }
                else
                {
                    idx = (i % 8 == 0) ? 7 : ((i % 10 == 0) ? 8 : ((i % 6 == 0) ? 3 : ((i % 9 == 0) ? 4 : ((i % 11 == 0) ? 1 : 0)))); // Dense Pines + herbs/flowers/bushes/boulders
                }

                float scale = Mathf.Lerp(0.84f, 1.38f, (float)rng.NextDouble());
                float leanX = Mathf.Lerp(-3.2f, 3.2f, (float)rng.NextDouble());
                float leanZ = Mathf.Lerp(-3.2f, 3.2f, (float)rng.NextDouble());
                float nodeSink = (idx == 1 || idx == 2 || idx == 5 || idx == 6) ? -0.08f : -0.04f;
                PlacePrefabOnTerrain(terrainCol, nodePrefabs[idx], new Vector3(x, 0f, z), (float)rng.NextDouble() * 360f, scale, leanX, leanZ, nodeSink);
                spawnedNodes++;
            }

            // 40 3D DryGrass Clusters (8 CastawayCove near spawn, 18 WhisperingPines, 14 EmeraldLagoon)
            if (nodePrefabs.Length > 10 && nodePrefabs[10] != null)
            {
                var dgRng = new System.Random(3030);
                var dgPlaced = new List<Vector2>(40);

                bool CanPlaceDryGrass(float x, float z, float minSpacing)
                {
                    if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, -95f)) < 9.5f) return false;
                    if (Vector2.Distance(new Vector2(x, z), new Vector2(3.5f, -92f)) < 4.5f) return false;
                    if (Vector2.Distance(new Vector2(x, z), new Vector2(1.4f, -89.8f)) < 4.0f) return false;
                    if (Vector2.Distance(new Vector2(x, z), new Vector2(-12f, -16f)) < 8.0f) return false;
                    if (Vector2.Distance(new Vector2(x, z), new Vector2(-92f, -16f)) < 7.5f) return false;
                    for (int k = 0; k < dgPlaced.Count; k++)
                    {
                        if (Vector2.Distance(new Vector2(x, z), dgPlaced[k]) < minSpacing) return false;
                    }
                    return true;
                }

                int SpawnDryGrassBatch(RegionId targetRegion, int count, Vector2 center, float minR, float maxR, float minSpacing)
                {
                    int spawned = 0;
                    for (int attempt = 0; attempt < 2500 && spawned < count; attempt++)
                    {
                        float ang = (float)(dgRng.NextDouble() * Mathf.PI * 2.0);
                        float rad = Mathf.Lerp(minR, maxR, Mathf.Sqrt((float)dgRng.NextDouble()));
                        float x = center.x + Mathf.Cos(ang) * rad;
                        float z = center.y + Mathf.Sin(ang) * rad;
                        if (!CanPlaceDryGrass(x, z, minSpacing)) continue;
                        if (!TrySampleTerrainHit(terrainCol, x, z, out RaycastHit hit)) continue;
                        if (hit.point.y < 1.35f || hit.normal.y < 0.72f) continue;
                        if (IslandRegionCatalog.GetRegionAt(hit.point).id != targetRegion) continue;

                        float scale = Mathf.Lerp(0.85f, 1.30f, (float)dgRng.NextDouble());
                        float yaw = (float)dgRng.NextDouble() * 360f;
                        float leanX = Mathf.Lerp(-2.5f, 2.5f, (float)dgRng.NextDouble());
                        float leanZ = Mathf.Lerp(-2.5f, 2.5f, (float)dgRng.NextDouble());
                        PlacePrefabOnTerrain(terrainCol, nodePrefabs[10], new Vector3(x, 0f, z), yaw, scale, leanX, leanZ, sinkOffset: -0.04f);
                        dgPlaced.Add(new Vector2(x, z));
                        spawned++;
                    }
                    return spawned;
                }

                int dgCoveNear = SpawnDryGrassBatch(RegionId.CastawayCove, 4, new Vector2(0f, -95f), 10f, 19f, 3.0f);
                int dgCoveOuter = SpawnDryGrassBatch(RegionId.CastawayCove, 8 - dgCoveNear, new Vector2(0f, -95f), 12f, 32f, 3.0f);
                int dgCove = dgCoveNear + dgCoveOuter;
                int dgPines = SpawnDryGrassBatch(RegionId.WhisperingPines, 18, new Vector2(-5f, -10f), 10f, 68f, 3.2f);
                int dgLagoon = SpawnDryGrassBatch(RegionId.EmeraldLagoon, 14, new Vector2(-102f, -8f), 8f, 58f, 3.2f);
                Debug.Log($"[EmberIsleProjectBuilder] Placed DryGrass clusters: CastawayCove={dgCove}, WhisperingPines={dgPines}, EmeraldLagoon={dgLagoon}, Total={dgCove + dgPines + dgLagoon}");
            }

            // Craggy Coastal Granite Outcrops (28 around expanded perimeter)
            Mesh outcropMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildCoastalRockOutcropMesh(out PbrMatId[] outcropSlots), Root + "/Art/Meshes/Mesh_Coastal_Outcrop.asset");
            Material[] outcropMats = ResolveMaterialArray(outcropSlots, pbrMats);
            for (int r = 0; r < 28; r++)
            {
                float ang = (r / 28f) * Mathf.PI * 2f;
                float rad = 112f + (r % 4) * 12f;
                float rx = Mathf.Cos(ang) * rad;
                float rz = Mathf.Sin(ang) * rad;
                if (Vector2.Distance(new Vector2(rx, rz), new Vector2(0f, -95f)) < 16f) continue;
                float ry = SampleTerrainSurfaceY(terrainCol, rx, rz);
                var rockGo = new GameObject($"CoastalRockOutcrop_{r}");
                rockGo.transform.SetPositionAndRotation(new Vector3(rx, ry - 0.85f, rz), Quaternion.Euler(0f, r * 47f, 0f));
                rockGo.transform.localScale = Vector3.one * (0.95f + (r % 3) * 0.42f);
                rockGo.AddComponent<MeshFilter>().sharedMesh = outcropMesh;
                rockGo.AddComponent<MeshRenderer>().sharedMaterials = outcropMats;
                rockGo.AddComponent<MeshCollider>().sharedMesh = outcropMesh;
            }

            // Articulated Wild Boars across Whispering Pines, Emerald Lagoon & Reef Edge (14 total)
            Vector2[] boarSpots =
            {
                new Vector2(-24f, -35f), new Vector2(18f, -28f), new Vector2(-18f, 12f), new Vector2(22f, 14f),
                new Vector2(6f, 38f), new Vector2(-36f, -8f), new Vector2(-78f, -18f), new Vector2(-118f, 18f),
                new Vector2(45f, -45f), new Vector2(78f, -38f), new Vector2(54f, 48f), new Vector2(-48f, 42f),
                new Vector2(28f, -65f), new Vector2(-32f, -62f)
            };
            for (int b = 0; b < boarSpots.Length; b++)
            {
                PlacePrefabOnTerrain(terrainCol, boarPrefab, new Vector3(boarSpots[b].x, 0f, boarSpots[b].y), (b * 53f) % 360f);
            }

            // Group starter-island static world separately from relocatable Ink Story Landmarks & starter camp
            var starterWorldGo = new GameObject("EmberIsle_StarterWorld");
            var storyLandmarksGo = new GameObject("EmberIsle_StoryLandmarks");
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject go = roots[r];
                if (go == null || go == starterWorldGo || go == storyLandmarksGo || go == managersGo || go == playerGo || go == oceanGo) continue;
                string n = go.name;
                if (n == "Directional Light" || n == "Main Camera" || n == "Global Volume") continue;
                if (go.GetComponent<Light>() != null && go.GetComponent<Light>().type == LightType.Directional) continue;
                if (go.GetComponent<NightCreatureAI>() != null) continue;

                // Story landmarks & minimal starter camp stay active in Free Procedural mode and relocate to Seed!
                if (n == "Landmark_RadioTower" ||
                    n == "RadioTower_BeaconLight" ||
                    n == "CoastalRadio_Transceiver" ||
                    n == "AncientConduit_Shrine" ||
                    n == "CalderaTablet_Relic" ||
                    n == "Caldera_MagmaGlowLight" ||
                    n == "Landmark_ShipwreckHull" ||
                    n == "ShipwreckLog_Relic" ||
                    n == "Landmark_StoneBridge" ||
                    n == "Build_Campfire" ||
                    n == "Build_CookingPot" ||
                    n == "CastawayJournal_Relic" ||
                    (go.GetComponent<CampfireStation>() != null && n.Contains("Campfire")) ||
                    (go.GetComponent<CookingPotStation>() != null && n.Contains("CookingPot")))
                {
                    if (go.GetComponent<CampfireStation>() != null && go.name != "Build_Campfire") go.name = "Build_Campfire";
                    if (go.GetComponent<CookingPotStation>() != null && go.name != "Build_CookingPot") go.name = "Build_CookingPot";
                    go.transform.SetParent(storyLandmarksGo.transform, worldPositionStays: true);
                    continue;
                }

                if (n.StartsWith("EmberIsle_Terrain") ||
                    n.StartsWith("EmberIsle_GrassField") ||
                    n.StartsWith("EmberIsle_FernField") ||
                    n.StartsWith("EmberIsle_ScenicProps") ||
                    n.StartsWith("Landmark_") ||
                    n.StartsWith("Brazier_") ||
                    n.StartsWith("CoastalRockOutcrop_") ||
                    n.StartsWith("FreshwaterSpring") ||
                    go.GetComponent<ResourceNode>() != null ||
                    go.GetComponent<PlacedBuildPieceMarker>() != null ||
                    go.GetComponent<WorldItemPickup>() != null ||
                    go.GetComponent<LootCrateInteractable>() != null ||
                    go.GetComponent<JournalRelicInteractable>() != null ||
                    go.GetComponent<FreshwaterSpringInteractable>() != null ||
                    go.GetComponent<AncientBrazierInteractable>() != null)
                {
                    go.transform.SetParent(starterWorldGo.transform, worldPositionStays: true);
                }
            }
            floatingOrigin.Configure(starterWorldGo.transform, storyLandmarksGo.transform);

            // UI Canvas + 3D Item & Character Preview Studios
            EmberIsleUiSceneBuilder.BuildGameCanvasAndPreviewStudio(
                vitalsEv, timeEv, promptEv, toastEv, narrativeEv, recipes, previewRt,
                itemToastEv, worldBadgeEv, toastPreviewRt,
                invSnapEv, craftReqEv, invActEv, buildStateEv, selectPieceEv,
                charProfile, charProfileEv, confirmCharEv, creatorStateEv,
                charPreviewRt,
                bodyMeshes, bodyMatsPerPreset, hairMeshes, hairMatsPerStyle, facialHairMeshes, facialHairMatsPerStyle, accessoryMeshes, accessoryMatsPerStyle,
                uiSprites, masterCharFbx, survivor3PCtrl, studioCubemap, feelConfig,
                cookingPotSnapEv, cookingPotActEv,
                radialConfig, radialSnapEv, radialSelEv,
                chestSnapEv, chestActEv,
                gfxSnapEv, gfxActEv);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static bool TrySampleTerrainHit(MeshCollider terrainCol, float x, float z, out RaycastHit hit)
        {
            if (terrainCol != null && terrainCol.Raycast(new Ray(new Vector3(x, 120f, z), Vector3.down), out hit, 240f))
            {
                return true;
            }
            hit = default;
            return false;
        }

        private static float SampleTerrainSurfaceY(MeshCollider terrainCol, float x, float z)
        {
            return TrySampleTerrainHit(terrainCol, x, z, out RaycastHit hit) ? hit.point.y : IslandTopology.SampleHeight(x, z);
        }

        private static float SampleFootprintMinY(MeshCollider terrainCol, float x, float z, float radius, float maxDrop = 0.75f)
        {
            float centerY = SampleTerrainSurfaceY(terrainCol, x, z);
            if (radius <= 0.05f) return centerY;

            float minY = centerY;
            float diag = radius * 0.707f;
            float[] ox = { radius, -radius, 0f, 0f, diag, -diag, diag, -diag };
            float[] oz = { 0f, 0f, radius, -radius, diag, diag, -diag, -diag };
            for (int i = 0; i < ox.Length; i++)
            {
                float sy = SampleTerrainSurfaceY(terrainCol, x + ox[i], z + oz[i]);
                if (sy < minY) minY = sy;
            }
            return Mathf.Max(centerY - maxDrop, minY);
        }

        private static float GetPrefabMeshMinY(GameObject prefabOrObj)
        {
            if (prefabOrObj == null) return 0f;
            MeshFilter mf = prefabOrObj.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) return mf.sharedMesh.bounds.min.y;
            return 0f;
        }

        private static void PlaceStaticMesh(MeshCollider terrainCol, string name, Mesh rawMesh, PbrMatId[] slots, Dictionary<PbrMatId, Material> pbrMats, Vector3 xzOrPos, float yaw, bool snapTerrain = true, float extraTiltZ = 0f)
        {
            Mesh saved = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/{rawMesh.name}.asset");
            var go = new GameObject(name);
            go.isStatic = true;
            float radius = Mathf.Clamp(Mathf.Max(saved.bounds.extents.x, saved.bounds.extents.z) * 0.75f, 0.8f, 2.5f);
            float y = snapTerrain ? SampleFootprintMinY(terrainCol, xzOrPos.x, xzOrPos.z, radius, 0.65f) + xzOrPos.y : xzOrPos.y;
            go.transform.SetPositionAndRotation(new Vector3(xzOrPos.x, y, xzOrPos.z), Quaternion.Euler(0f, yaw, extraTiltZ));
            go.AddComponent<MeshFilter>().sharedMesh = saved;
            go.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);
            go.AddComponent<MeshCollider>().sharedMesh = saved;
        }

        private static void PlaceLootCrate(MeshCollider terrainCol, string title, Vector3 xz, float yaw, Dictionary<PbrMatId, Material> pbrMats, ItemDataSO[] items, int[] counts)
        {
            float y = SampleFootprintMinY(terrainCol, xz.x, xz.z, 0.48f, 0.35f) - 0.02f;
            var go = new GameObject($"LootCrate_{title.Replace(" ", "")}");
            go.transform.SetPositionAndRotation(new Vector3(xz.x, y, xz.z), Quaternion.Euler(0f, yaw, 0f));

            Mesh bodyMesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildLootCrateMesh(out PbrMatId[] slots), Root + "/Art/Meshes/Mesh_Prop_LootCrate.asset");
            go.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);

            var lidGo = new GameObject("CrateLid");
            lidGo.transform.SetParent(go.transform, false);
            lidGo.transform.localPosition = new Vector3(0f, 0.68f, -0.38f);
            var mb = new PbrMeshBuilder();
            mb.AddUvBox(new Vector3(0f, 0.05f, 0.38f), new Vector3(1.18f, 0.10f, 0.84f), Quaternion.identity, PbrMatId.WoodTimber, 0.9f);
            Mesh lidMesh = SaveMeshAsset(mb.Build("Mesh_Prop_LootCrateLid", out PbrMatId[] lidSlots), Root + "/Art/Meshes/Mesh_Prop_LootCrateLid.asset");
            lidGo.AddComponent<MeshFilter>().sharedMesh = lidMesh;
            lidGo.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(lidSlots, pbrMats);

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.42f, 0f);
            col.size = new Vector3(1.25f, 0.85f, 0.90f);
            go.AddComponent<LootCrateInteractable>().Configure(title, items, counts, lidGo.transform);
        }

        private static void PlaceFreshwaterSpring(MeshCollider terrainCol, Vector3 xz, Dictionary<PbrMatId, Material> pbrMats)
        {
            float y = Mathf.Max(0.05f, SampleTerrainSurfaceY(terrainCol, xz.x, xz.z));
            var go = new GameObject("EmeraldLagoon_FreshwaterSpring");
            go.transform.position = new Vector3(xz.x, y, xz.z);

            var mb = new PbrMeshBuilder();
            // Deep submerged stone basin column so the spring anchors firmly into the lagoon bed
            mb.AddSmoothCylinder(new Vector3(0f, -1.6f, 0f), new Vector3(0f, 0.16f, 0f), 1.55f, 1.32f, 12, PbrMatId.StoneFlint);
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f;
                mb.AddCraggyRock(new Vector3(Mathf.Cos(a) * 1.35f, 0.14f, Mathf.Sin(a) * 1.35f), new Vector3(0.45f, 0.38f, 0.40f), Quaternion.Euler(0f, i * 45f, 0f), 400 + i, PbrMatId.StoneFlint);
            }
            mb.AddSmoothSphere(new Vector3(0f, 0.12f, 0f), new Vector3(1.05f, 0.12f, 1.05f), Quaternion.identity, 5, 10, PbrMatId.CrystalConduit);
            Mesh mesh = SaveMeshAsset(mb.Build("Mesh_Lagoon_FreshwaterSpring", out PbrMatId[] slots), Root + "/Art/Meshes/Mesh_Lagoon_FreshwaterSpring.asset");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.35f, 0f);
            col.size = new Vector3(2.4f, 1.0f, 2.4f);
            go.AddComponent<FreshwaterSpringInteractable>();
        }

        private static void PlaceAncientBrazier(MeshCollider terrainCol, string name, Vector3 xz, Dictionary<PbrMatId, Material> pbrMats, Material fxFlameMat, bool startLit)
        {
            float y = SampleFootprintMinY(terrainCol, xz.x, xz.z, 0.55f, 0.40f);
            var go = new GameObject(name);
            go.transform.position = new Vector3(xz.x, y, xz.z);

            Mesh mesh = SaveMeshAsset(ProceduralItemMeshGenerator.BuildAncientBrazierMesh(out PbrMatId[] slots), Root + "/Art/Meshes/Mesh_Prop_AncientBrazier.asset");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = ResolveMaterialArray(slots, pbrMats);
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 0f);
            col.size = new Vector3(1.25f, 1.45f, 1.25f);

            var lightGo = new GameObject("BrazierLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            Light fireLight = lightGo.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1.0f, 0.56f, 0.18f);
            fireLight.range = 18f;
            fireLight.intensity = 4.6f;
            fireLight.shadows = LightShadows.None;

            var flameGo = new GameObject("BrazierFlames");
            flameGo.transform.SetParent(go.transform, false);
            flameGo.transform.localPosition = new Vector3(0f, 1.36f, 0f);
            ParticleSystem flamePs = ConfigureFireParticleSystem(
                flameGo, fxFlameMat, 24f, 0.65f, 1.55f, 0.42f, 0.18f,
                new Color(1.0f, 0.68f, 0.20f, 0.95f), new Color(1.0f, 0.24f, 0.04f, 0f));

            go.AddComponent<AncientBrazierInteractable>().Configure(fireLight, flamePs, startLit);
        }

        private static void PlacePrefabOnTerrain(MeshCollider terrainCol, GameObject prefab, Vector3 xz, float yaw, float scale = 1f, float leanX = 0f, float leanZ = 0f, float sinkOffset = 0f)
        {
            if (prefab == null) return;
            float y = SampleTerrainSurfaceY(terrainCol, xz.x, xz.z) + sinkOffset;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetPositionAndRotation(new Vector3(xz.x, y, xz.z), Quaternion.Euler(leanX, yaw, leanZ));
            if (Mathf.Abs(scale - 1f) > 0.001f)
            {
                inst.transform.localScale = Vector3.one * scale;
            }
        }

        private static void SpawnWorldPickup(Scene scene, MeshCollider terrainCol, string itemId, ItemDataSO item, Vector3 xz)
        {
            if (item == null)
            {
                item = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{Root}/Config/Items/Item_{itemId}.asset");
            }
            GameObject prefab = item != null ? item.worldPrefab : null;
            if (prefab == null)
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Items_World/World_{itemId}.prefab");
            }
            if (prefab == null)
            {
                Debug.LogWarning($"[EmberIsleProjectBuilder] SpawnWorldPickup: missing prefab for {itemId}");
                return;
            }

            float groundY = SampleTerrainSurfaceY(terrainCol, xz.x, xz.z);
            float minY = GetPrefabMeshMinY(prefab);
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            if (inst == null)
            {
                inst = Object.Instantiate(prefab);
                SceneManager.MoveGameObjectToScene(inst, scene);
            }
            inst.transform.position = new Vector3(xz.x, groundY - minY + 0.02f, xz.z);
        }

        private static void PlaceNarrativeMarker(MeshCollider terrainCol, string name, GameObject visualPrefab, Vector3 xz, string knot, string prompt, string sub)
        {
            float groundY = SampleTerrainSurfaceY(terrainCol, xz.x, xz.z);
            float minY = GetPrefabMeshMinY(visualPrefab);
            var go = new GameObject(name);
            go.transform.position = new Vector3(xz.x, groundY - minY + 0.02f, xz.z);
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, minY + 0.25f, 0f);
            col.size = new Vector3(0.95f, 0.65f, 0.95f);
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

        private static void PlaceAncientConduit(MeshCollider terrainCol, Vector3 xz, Dictionary<PbrMatId, Material> pbrMats, GameObject shardPrefab)
        {
            float y = SampleFootprintMinY(terrainCol, xz.x, xz.z, 1.5f, 0.45f) - 0.04f;
            var mb = new PbrMeshBuilder();
            mb.AddSmoothCylinder(new Vector3(0, -0.55f, 0), new Vector3(0, 0.55f, 0), 1.92f, 1.65f, 12, PbrMatId.StoneFlint);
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
                float sx = xz.x + 2.4f;
                float sz = xz.z - 1.5f;
                float sy = SampleTerrainSurfaceY(terrainCol, sx, sz) - GetPrefabMeshMinY(shardPrefab) + 0.02f;
                GameObject shard = (GameObject)PrefabUtility.InstantiatePrefab(shardPrefab);
                shard.transform.position = new Vector3(sx, sy, sz);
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

        private static RenderTexture CreateOrLoadRenderTexture(string path, int width = 512, int height = 512)
        {
            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt != null) return rt;
            rt = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
            AssetDatabase.CreateAsset(rt, path);
            return rt;
        }

        private static CharacterProfileSO BuildCharacterProfileAsset()
        {
            var profile = CreateOrLoadAsset<CharacterProfileSO>(Root + "/Config/CharacterProfile.asset");
            CharacterProfileSO defaults = ScriptableObject.CreateInstance<CharacterProfileSO>();
            profile.bodyNames = defaults.bodyNames;
            profile.skinTones = defaults.skinTones;
            profile.outfits = defaults.outfits;
            profile.hairNames = defaults.hairNames;
            profile.hairColors = defaults.hairColors;
            profile.eyeColors = defaults.eyeColors;
            profile.facialHairNames = defaults.facialHairNames;
            profile.accessoryNames = defaults.accessoryNames;
            profile.activeAppearance = defaults.activeAppearance;
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static GameFeelConfigSO BuildGameFeelConfigAsset()
        {
            var cfg = CreateOrLoadAsset<GameFeelConfigSO>(Root + "/Config/GameFeelConfig.asset");
            if (cfg.baseFov < 40f) cfg.baseFov = 72f;
            if (cfg.sprintFovBoost <= 0.1f) cfg.sprintFovBoost = 6.0f;
            cfg.coyoteTime = 0.12f;
            cfg.jumpBufferTime = 0.12f;
            cfg.accelDuration = 0.12f;
            cfg.decelDuration = 0.10f;
            cfg.directionSmoothTime = 0.07f;
            cfg.groundedGraceTime = 0.08f;
            cfg.accelerationCurve = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 2.2f),
                new Keyframe(1f, 1f, 0.15f, 0f));
            cfg.decelerationCurve = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 1.8f),
                new Keyframe(1f, 1f, 0.2f, 0f));
            if (cfg.equipRaiseCurve == null || cfg.equipRaiseCurve.length < 2)
                cfg.equipRaiseCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
            if (cfg.swingWindupCurve == null || cfg.swingWindupCurve.length < 2)
                cfg.swingWindupCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            if (cfg.swingSlashCurve == null || cfg.swingSlashCurve.length < 2)
                cfg.swingSlashCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            if (cfg.swingRecoveryCurve == null || cfg.swingRecoveryCurve.length < 2)
                cfg.swingRecoveryCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            if (cfg.jumpLandDipCurve == null || cfg.jumpLandDipCurve.length < 2)
            {
                cfg.jumpLandDipCurve = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.32f, -0.09f),
                    new Keyframe(1f, 0f));
            }
            cfg.hairNatural = new HairSpringParams { stiffness = 0.19f, damping = 0.24f, gravity = 6.2f, windScale = 1.0f, maxAngleDeg = 38f };
            cfg.hairFlowing = new HairSpringParams { stiffness = 0.11f, damping = 0.15f, gravity = 5.4f, windScale = 1.40f, maxAngleDeg = 50f };
            cfg.hairCompact = new HairSpringParams { stiffness = 0.38f, damping = 0.38f, gravity = 4.8f, windScale = 0.38f, maxAngleDeg = 14f };
            if (cfg.footIkRayHeight <= 0.01f) cfg.footIkRayHeight = 0.45f;
            if (cfg.footIkRayDepth <= 0.01f) cfg.footIkRayDepth = 0.65f;
            if (cfg.footIkSoleOffset <= 0.001f) cfg.footIkSoleOffset = 0.04f;
            cfg.footIkMaxPelvisDrop = 0.26f;
            cfg.footIkMaxAnkleAngleDeg = 35f;
            cfg.footIkSprintWeight = 0.18f;
            if (cfg.footIkBlendSpeed <= 0.1f) cfg.footIkBlendSpeed = 12f;
            cfg.footIkUngroundedGraceTime = 0.07f;
            cfg.footIkGroundRampRate = 4.5f;
            cfg.crouchSpeedMultiplier = 0.55f;
            cfg.maxTorsoPitchLeanDeg = 4.5f;
            cfg.maxTorsoRollLeanDeg = 6.5f;
            cfg.maxTurnBankDeg = 5.5f;
            cfg.torsoLeanSmoothTime = 0.11f;
            if (cfg.torsoLeanCurve == null || cfg.torsoLeanCurve.length < 2)
            {
                cfg.torsoLeanCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            }
            cfg.torchDayIntensityMin = 1.8f;
            cfg.torchDayIntensityMax = 2.8f;
            cfg.torchDayRange = 7.0f;
            cfg.torchLightIntensityMin = 10.6f;
            cfg.torchLightIntensityMax = 12.8f;
            cfg.torchLightRange = 14.0f;
            cfg.torchNightShadowStrength = 0.70f;
            cfg.torchShadowBias = 0.05f;
            cfg.torchShadowNormalBias = 0.45f;
            cfg.torchShadowNearPlane = 0.30f;
            cfg.torchWorldLightIntensity = 6.5f;
            cfg.torchWorldLightRange = 11.0f;
            cfg.torchFlickerSpeed = 10.5f;
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static void DeleteLegacyAssetIfExists(string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
        }

        private static UiSpriteSet BuildUiSprites()
        {
            var set = new UiSpriteSet
            {
                roundedCard = ImportUiSpriteAsset(Root + "/Art/UI/UI_RoundedCard.png", new Vector4(22f, 22f, 22f, 22f)),
                whiteFill = ImportUiSpriteAsset(Root + "/Art/UI/UI_WhiteFill.png", Vector4.zero),
                circleRing = ImportUiSpriteAsset(Root + "/Art/UI/UI_CircleRing.png", Vector4.zero),
                circleTrack = ImportUiSpriteAsset(Root + "/Art/UI/UI_CircleTrack.png", Vector4.zero),
                barTrack = ImportUiSpriteAsset(Root + "/Art/UI/UI_BarTrack.png", new Vector4(18f, 12f, 18f, 12f)),
                barFill = ImportUiSpriteAsset(Root + "/Art/UI/UI_BarFill.png", Vector4.zero),
                barTicks = ImportUiSpriteAsset(Root + "/Art/UI/UI_BarTicks.png", Vector4.zero),
                slotFrame = ImportUiSpriteAsset(Root + "/Art/UI/UI_SlotFrame.png", new Vector4(18f, 18f, 18f, 18f)),
                slotSelected = ImportUiSpriteAsset(Root + "/Art/UI/UI_SlotSelected.png", new Vector4(18f, 18f, 18f, 18f)),
                crosshair = ImportUiSpriteAsset(Root + "/Art/UI/UI_Crosshair.png", Vector4.zero),
                compassPointer = ImportUiSpriteAsset(Root + "/Art/UI/UI_CompassPointer.png", Vector4.zero),
                iconHeart = ImportUiSpriteAsset(Root + "/Art/UI/UI_Icon_Heart.png", Vector4.zero),
                iconStamina = ImportUiSpriteAsset(Root + "/Art/UI/UI_Icon_Stamina.png", Vector4.zero),
                iconThirst = ImportUiSpriteAsset(Root + "/Art/UI/UI_Icon_Thirst.png", Vector4.zero),
                iconWarmth = ImportUiSpriteAsset(Root + "/Art/UI/UI_Icon_Warmth.png", Vector4.zero),
                iconFood = ImportUiSpriteAsset(Root + "/Art/UI/UI_Icon_Food.png", Vector4.zero),
                iconSun = ImportUiSpriteAsset(Root + "/Art/UI/UI_Icon_Sun.png", Vector4.zero),
                iconMoon = ImportUiSpriteAsset(Root + "/Art/UI/UI_Icon_Moon.png", Vector4.zero),
                iconCompass = ImportUiSpriteAsset(Root + "/Art/UI/UI_Icon_Compass.png", Vector4.zero),
                categoryIcons = new Sprite[10]
            };

            string[] catNames =
            {
                "UI_Cat_0_Resource.png",
                "UI_Cat_1_Tool.png",
                "UI_Cat_2_Weapon.png",
                "UI_Cat_3_Ammo.png",
                "UI_Cat_4_Food.png",
                "UI_Cat_5_Consumable.png",
                "UI_Cat_6_Farming.png",
                "UI_Cat_7_Relic.png",
                "UI_Cat_8_Narrative.png",
                "UI_Cat_9_Deployable.png"
            };
            for (int i = 0; i < catNames.Length; i++)
            {
                set.categoryIcons[i] = ImportUiSpriteAsset($"{Root}/Art/UI/{catNames[i]}", Vector4.zero);
            }
            return set;
        }

        private static Sprite ImportUiSpriteAsset(string assetPath, Vector4 border)
        {
            if (System.IO.File.Exists(System.IO.Path.GetFullPath(assetPath)))
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spriteBorder = border;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
                Sprite loaded = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (loaded != null) return loaded;
            }
            return CreateOrLoadUiSprite(assetPath, 64, isRing: assetPath.Contains("Circle"), isRounded: border.sqrMagnitude > 0.1f, border);
        }

        private static Sprite CreateOrLoadUiSprite(string assetPath, int size, bool isRing, bool isRounded, Vector4 border)
        {
            string fullPath = System.IO.Path.GetFullPath(assetPath);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath));

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float radius = 12f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    byte a = 255;
                    if (isRing)
                    {
                        float dx = x + 0.5f - half;
                        float dy = y + 0.5f - half;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float outer = half - 2f;
                        float inner = half - 9f;
                        float alpha = Mathf.Clamp01(outer - d + 0.75f) * Mathf.Clamp01(d - inner + 0.75f);
                        a = (byte)Mathf.RoundToInt(alpha * 255f);
                    }
                    else if (isRounded)
                    {
                        float px = Mathf.Abs(x + 0.5f - half) - (half - radius);
                        float py = Mathf.Abs(y + 0.5f - half) - (half - radius);
                        float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f)) + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                        float alpha = Mathf.Clamp01(0.5f - dist);
                        a = (byte)Mathf.RoundToInt(alpha * 255f);
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            System.IO.File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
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
            else if (urpLit != null && mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateParticleMaterial(string path, string texName, bool additive)
        {
            Shader partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(partShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (partShader != null && mat.shader != partShader)
            {
                mat.shader = partShader;
            }

            Texture2D tex = LoadTexture($"{TexRoot}/{texName}.png", isNormal: false, isMask: false, isAlphaCutout: false, isParticle: true);
            if (texName == "FX_FlameSoft")
            {
                EnsureSoftFlameAlphaEdge($"{TexRoot}/{texName}.png");
                tex = LoadTexture($"{TexRoot}/{texName}.png", isNormal: false, isMask: false, isAlphaCutout: false, isParticle: true);
            }
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureSoftFlameAlphaEdge(string assetPath)
        {
            string fullPath = System.IO.Path.GetFullPath(assetPath);
            bool needsGenerate = !System.IO.File.Exists(fullPath);

            if (!needsGenerate)
            {
                byte[] raw = System.IO.File.ReadAllBytes(fullPath);
                var existing = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!existing.LoadImage(raw) || existing.width < 64 || existing.height < 64)
                {
                    needsGenerate = true;
                }
                else
                {
                    Color32 centerPx = existing.GetPixel(existing.width / 2, existing.height / 2);
                    Color32 cornerPx = existing.GetPixel(0, 0);
                    if (centerPx.a < 220 || cornerPx.a > 8)
                    {
                        needsGenerate = true;
                    }
                }
                Object.DestroyImmediate(existing);
            }

            if (!needsGenerate) return;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f; // -1 bottom, +1 top
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    // Teardrop upward flame silhouette: wider rounded base near ny=-0.15, tapering to tip ny=+0.72
                    float shiftedY = ny + 0.14f;
                    float widthScale = Mathf.Lerp(0.56f, 0.22f, Mathf.InverseLerp(-0.35f, 0.72f, ny));
                    float wisp = (Mathf.PerlinNoise(nx * 2.8f + 3.1f, ny * 3.2f + 1.7f) - 0.5f) * 0.18f;
                    float fx = nx / Mathf.Max(0.14f, widthScale);
                    float fy = shiftedY < 0f ? shiftedY / 0.54f : shiftedY / 0.88f;
                    float radial = Mathf.Sqrt(fx * fx + fy * fy) + wisp * Mathf.Clamp01(0.6f + ny * 0.5f);
                    float outerR = Mathf.Sqrt(nx * nx + ny * ny);
                    float edgeGuard = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.86f, outerR));
                    float flameAlpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.96f, radial))) * edgeGuard;

                    // Hot white-gold center -> rich amber -> deep ember outer edge
                    float heat = Mathf.Clamp01(1f - radial * 0.95f);
                    float rCol = Mathf.Lerp(1.0f, 1.0f, heat);
                    float gCol = Mathf.Lerp(0.32f, 0.97f, Mathf.Pow(heat, 1.15f));
                    float bCol = Mathf.Lerp(0.05f, 0.86f, Mathf.Pow(heat, 2.2f));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Pow(flameAlpha, 0.85f) * 255f);
                    byte r = (byte)Mathf.RoundToInt(rCol * flameAlpha * 255f);
                    byte g = (byte)Mathf.RoundToInt(gCol * flameAlpha * 255f);
                    byte b = (byte)Mathf.RoundToInt(bCol * flameAlpha * 255f);
                    if (outerR >= 0.86f) { r = 0; g = 0; b = 0; a = 0; }
                    px[y * size + x] = new Color32(r, g, b, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            System.IO.File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static GameObject BuildBoatPrefab(
            string prefabName,
            string fbxName,
            BoatKind kind,
            ItemDataSO boatItemData,
            int chestSlots,
            string chestTitle,
            Dictionary<PbrMatId, Material> pbrMats,
            Material fxFlameMat,
            StorageChestSnapshotEventChannelSO chestSnapEv,
            StorageChestActionEventChannelSO chestActEv)
        {
            string dir = Root + "/Prefabs/Boats";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Root + "/Prefabs", "Boats");
            string path = $"{dir}/{prefabName}.prefab";

            var root = new GameObject(prefabName);
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.mass = kind == BoatKind.ExplorerSailboat ? 220f : 95f;

            var hullPivot = new GameObject("HullPivot");
            hullPivot.transform.SetParent(root.transform, false);

            Transform sailTf = null;
            if (EmberIsleAssetImporter.TryLoadBoatFbx(fbxName, pbrMats, out GameObject fbxPrefab))
            {
                GameObject meshInst = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, hullPivot.transform);
                meshInst.name = "MeshRoot";
                meshInst.transform.localPosition = Vector3.zero;
                meshInst.transform.localRotation = Quaternion.identity;
                foreach (MeshRenderer mr in meshInst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material[] raw = mr.sharedMaterials;
                    var mapped = new Material[raw.Length];
                    for (int i = 0; i < raw.Length; i++)
                    {
                        mapped[i] = raw[i];
                        if (raw[i] != null && raw[i].name.StartsWith("Mat_PBR_"))
                        {
                            string suffix = raw[i].name.Substring("Mat_PBR_".Length);
                            int sp = suffix.IndexOf(' ');
                            if (sp > 0) suffix = suffix.Substring(0, sp);
                            if (System.Enum.TryParse(suffix, out PbrMatId mid) && pbrMats.TryGetValue(mid, out Material pm)) mapped[i] = pm;
                        }
                    }
                    mr.sharedMaterials = mapped;
                }
                Transform foundSail = EmberIsleAssetImporter.FindDeepChild(meshInst.transform, "SailMesh");
                if (foundSail != null) sailTf = foundSail;
            }
            else
            {
                Debug.LogWarning($"[EmberIsleProjectBuilder] Missing {fbxName}.fbx — creating fallback box hull.");
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.transform.SetParent(hullPivot.transform, false);
                fallback.transform.localScale = kind == BoatKind.ExplorerSailboat ? new Vector3(2.2f, 0.5f, 4.8f) : new Vector3(2.0f, 0.35f, 3.2f);
            }

            BoxCollider hullCol = root.AddComponent<BoxCollider>();
            if (kind == BoatKind.ExplorerSailboat)
            {
                hullCol.center = new Vector3(0f, 0.35f, 0f);
                hullCol.size = new Vector3(2.35f, 0.90f, 4.90f);
            }
            else
            {
                hullCol.center = new Vector3(0f, 0.18f, 0f);
                hullCol.size = new Vector3(2.10f, 0.45f, 3.30f);
            }

            var seatGo = new GameObject("SeatAnchor");
            seatGo.transform.SetParent(hullPivot.transform, false);
            seatGo.transform.localPosition = kind == BoatKind.ExplorerSailboat ? new Vector3(0f, 0.28f, -1.15f) : new Vector3(0f, 0.24f, -0.45f);

            // Bow torch light & flame particle (IWarmthSource!)
            var torchGo = new GameObject("BowTorchLight");
            torchGo.transform.SetParent(hullPivot.transform, false);
            torchGo.transform.localPosition = kind == BoatKind.ExplorerSailboat ? new Vector3(0f, 1.50f, 2.42f) : new Vector3(0f, 1.28f, 1.52f);
            Light bowLight = torchGo.AddComponent<Light>();
            bowLight.type = LightType.Point;
            bowLight.color = new Color(1.0f, 0.56f, 0.18f);
            bowLight.range = kind == BoatKind.ExplorerSailboat ? 14.5f : 12.0f;
            bowLight.intensity = 5.6f;
            bowLight.shadows = LightShadows.None;
            bowLight.shadowStrength = 0.68f;
            bowLight.enabled = false;

            var flameGo = new GameObject("BowTorchFlame");
            flameGo.transform.SetParent(torchGo.transform, false);
            flameGo.transform.localPosition = Vector3.zero;
            ParticleSystem bowPs = ConfigureFireParticleSystem(
                flameGo, fxFlameMat, 18f, 0.45f, 0.95f, 0.22f, 0.08f,
                new Color(1.0f, 0.72f, 0.24f, 0.92f), new Color(1.0f, 0.28f, 0.05f, 0f));
            bowPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // Clickable deck StorageChestStation collider + component
            var chestGo = new GameObject("BoatStorageChest");
            chestGo.transform.SetParent(hullPivot.transform, false);
            chestGo.transform.localPosition = kind == BoatKind.ExplorerSailboat ? new Vector3(0f, 0.46f, -0.72f) : new Vector3(-0.42f, 0.36f, 0.78f);
            BoxCollider chestCol = chestGo.AddComponent<BoxCollider>();
            chestCol.size = kind == BoatKind.ExplorerSailboat ? new Vector3(0.92f, 0.45f, 0.58f) : new Vector3(0.56f, 0.34f, 0.42f);
            StorageChestStation chestStation = chestGo.AddComponent<StorageChestStation>();
            chestStation.Configure(chestSnapEv, chestActEv, chestSlots, chestTitle, "", null, false, ownedByBoat: true);

            BoatController bc = root.AddComponent<BoatController>();
            bc.Configure(kind, boatItemData, hullPivot.transform, seatGo.transform, sailTf, bowLight, bowPs, chestStation);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject[] BuildProceduralStructurePrefabs(
            Dictionary<PbrMatId, Material> pbrMats,
            GameObject chestPrefab = null,
            StorageChestSnapshotEventChannelSO chestSnapEv = null,
            StorageChestActionEventChannelSO chestActEv = null,
            ItemDataSO[] commonLoot = null,
            ItemDataSO[] rareLoot = null)
        {
            string dir = Root + "/Prefabs/Structures";
            if (!AssetDatabase.IsValidFolder(dir))
            {
                AssetDatabase.CreateFolder(Root + "/Prefabs", "Structures");
            }

            GameObject SaveStructClean(string name, Mesh rawMesh, PbrMatId[] slots, Color? accentGlow = null, Vector3? glowOffset = null, float scale = 1.0f, float tiltZ = 0f, PbrMatId? overrideMatId = null, bool addLootChest = false, Vector3? chestLocalPos = null, string chestTitle = "Wilderness Chest", ItemDataSO[] lootPool = null)
            {
                string path = $"{dir}/{name}.prefab";
                Mesh mesh = SaveMeshAsset(rawMesh, $"{Root}/Art/Meshes/Mesh_{name}.asset");
                var root = new GameObject(name);
                root.transform.localScale = Vector3.one * scale;
                root.transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = root.AddComponent<MeshRenderer>();
                if (overrideMatId.HasValue && pbrMats.TryGetValue(overrideMatId.Value, out Material om))
                {
                    var arr = new Material[Mathf.Max(1, slots.Length)];
                    for (int i = 0; i < arr.Length; i++) arr[i] = om;
                    mr.sharedMaterials = arr;
                }
                else
                {
                    mr.sharedMaterials = ResolveMaterialArray(slots, pbrMats);
                }
                root.AddComponent<MeshCollider>().sharedMesh = mesh;

                if (accentGlow.HasValue)
                {
                    var lGo = new GameObject("AccentGlow");
                    lGo.transform.SetParent(root.transform, false);
                    lGo.transform.localPosition = glowOffset ?? new Vector3(0f, 3.2f, 0f);
                    Light l = lGo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = accentGlow.Value;
                    l.intensity = 4.6f;
                    l.range = 20f;
                    l.shadows = LightShadows.None;
                }

                if (addLootChest && chestPrefab != null)
                {
                    GameObject chGo = (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab, root.transform);
                    chGo.name = "WildernessLootChest";
                    chGo.transform.localPosition = chestLocalPos ?? new Vector3(1.6f, 0.05f, 0.6f);
                    StorageChestStation st = chGo.GetComponent<StorageChestStation>();
                    if (st != null)
                    {
                        st.Configure(chestSnapEv, chestActEv, 8, chestTitle, "", lootPool, isWildernessLoot: true);
                    }
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
                return saved;
            }

            return new[]
            {
                SaveStructClean("Struct_Watchtower", ProceduralItemMeshGenerator.BuildWatchtowerMesh(out PbrMatId[] s0), s0, new Color(1.0f, 0.72f, 0.34f), new Vector3(0f, 6.2f, 0f), 0.92f),
                SaveStructClean("Struct_HunterCamp", ProceduralItemMeshGenerator.BuildWoodenJettyMesh(out PbrMatId[] s1), s1, new Color(1.0f, 0.56f, 0.22f), new Vector3(0f, 1.8f, 0f), 0.72f, addLootChest: true, chestLocalPos: new Vector3(1.5f, 0.1f, 0.5f), chestTitle: "Hunter's Cache", lootPool: commonLoot),
                SaveStructClean("Struct_Shipwreck", ProceduralItemMeshGenerator.BuildShipwreckHullMesh(out PbrMatId[] s2), s2, null, null, 0.85f, 10f),
                SaveStructClean("Struct_TempleRuins", ProceduralItemMeshGenerator.BuildStoneBridgeArchMesh(out PbrMatId[] s3), s3, new Color(1.0f, 0.84f, 0.46f), new Vector3(0f, 4.4f, 0f), 1.15f, addLootChest: true, chestLocalPos: new Vector3(0f, 0.15f, 0.8f), chestTitle: "Temple Relic Chest", lootPool: rareLoot),
                SaveStructClean("Struct_MineOutpost", ProceduralItemMeshGenerator.BuildCalderaRuinsArchMesh(out PbrMatId[] s4), s4, new Color(1.0f, 0.65f, 0.26f), new Vector3(0f, 2.8f, 0f), 0.95f),
                SaveStructClean("Struct_DarkAltar", ProceduralItemMeshGenerator.BuildCalderaRuinsArchMesh(out PbrMatId[] s5), s5, new Color(0.72f, 0.28f, 1.0f), new Vector3(0f, 4.0f, 0f), 1.25f, 0f, PbrMatId.ObsidianGlass, addLootChest: true, chestLocalPos: new Vector3(1.2f, 0.15f, 0.4f), chestTitle: "Cursed Altar Chest", lootPool: rareLoot),
                SaveStructClean("Struct_SacredShrine", ProceduralItemMeshGenerator.BuildStoneBridgeArchMesh(out PbrMatId[] s6), s6, new Color(1.0f, 0.94f, 0.68f), new Vector3(0f, 5.2f, 0f), 1.20f, 0f, PbrMatId.StoneFlint, addLootChest: true, chestLocalPos: new Vector3(0f, 0.15f, 0.9f), chestTitle: "Sacred Shrine Chest", lootPool: rareLoot)
            };
        }
    }
}
