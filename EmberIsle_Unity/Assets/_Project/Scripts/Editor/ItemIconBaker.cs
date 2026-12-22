using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using EmberIsle.Core;

namespace EmberIsle.Editor
{
    /// <summary>
    /// Renders transparent 256x256 3D PBR sprite icons (512x512 2x supersampled)
    /// for all ItemDataSO assets inside an isolated URP preview studio.
    /// </summary>
    public static class ItemIconBaker
    {
        public const string IconFolder = "Assets/_Project/Art/UI/ItemIcons";
        private const int RenderSize = 512;
        private const int OutputSize = 256;

        [MenuItem("EmberIsle/Bake All 3D Item Icons")]
        public static void BakeAllItemIconsMenu()
        {
            string[] guids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { "Assets/_Project/Config/Items" });
            var items = new List<ItemDataSO>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
                if (item != null) items.Add(item);
            }

            BakeIcons(items);
            AssetDatabase.SaveAssets();
        }

        public static void BakeAllItemIconsFromCli()
        {
            BakeAllItemIconsMenu();
        }

        public static void BakeIcons(IEnumerable<ItemDataSO> items)
        {
            if (items == null) return;
            EnsureFolderHierarchy(IconFolder);

            var itemList = new List<ItemDataSO>();
            foreach (ItemDataSO item in items)
            {
                if (item != null && !string.IsNullOrEmpty(item.itemId))
                {
                    itemList.Add(item);
                }
            }
            itemList.Sort((a, b) => string.CompareOrdinal(a.itemId, b.itemId));
            if (itemList.Count == 0) return;

            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Debug.LogWarning("[ItemIconBaker] GraphicsDeviceType is Null (-nographics). Skipping PNG bake and linking existing icon sprites.");
                LinkExistingSprites(itemList);
                return;
            }

            // Save caller RenderSettings
            AmbientMode prevAmbientMode = RenderSettings.ambientMode;
            Color prevSky = RenderSettings.ambientSkyColor;
            Color prevEquator = RenderSettings.ambientEquatorColor;
            Color prevGround = RenderSettings.ambientGroundColor;
            DefaultReflectionMode prevReflMode = RenderSettings.defaultReflectionMode;
            Texture prevCustomRefl = RenderSettings.customReflectionTexture;
            float prevReflIntensity = RenderSettings.reflectionIntensity;
            Material prevSkybox = RenderSettings.skybox;
            bool prevFog = RenderSettings.fog;

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            Cubemap studioCubemap = null;
            RenderTexture rt = null;
            Texture2D texBlack = null;
            Texture2D texWhite = null;
            Texture2D texOut = null;

            var bakedPaths = new List<string>(itemList.Count);
            var bakedThumbs = new List<Color32[]>(itemList.Count);
            string contactSheetPath = Environment.GetEnvironmentVariable("EMBERISLE_ICON_SHEET_PATH");
            bool buildSheet = !string.IsNullOrWhiteSpace(contactSheetPath);

            try
            {
                studioCubemap = BuildStudioSoftboxCubemap();
                RenderSettings.fog = false;
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.82f);
                RenderSettings.ambientEquatorColor = new Color(0.46f, 0.44f, 0.42f);
                RenderSettings.ambientGroundColor = new Color(0.26f, 0.24f, 0.22f);
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = studioCubemap;
                RenderSettings.reflectionIntensity = 1.25f;
                DynamicGI.UpdateEnvironment();

                SetupStudioScene(previewScene, studioCubemap, out Camera cam);

                rt = new RenderTexture(RenderSize, RenderSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    antiAliasing = 1,
                    filterMode = FilterMode.Bilinear
                };
                rt.Create();
                cam.targetTexture = rt;

                texBlack = new Texture2D(RenderSize, RenderSize, TextureFormat.RGBA32, false, false);
                texWhite = new Texture2D(RenderSize, RenderSize, TextureFormat.RGBA32, false, false);
                texOut = new Texture2D(OutputSize, OutputSize, TextureFormat.RGBA32, false, false);

                var mpb = new MaterialPropertyBlock();
                int baseColorId = Shader.PropertyToID("_BaseColor");
                var vertBuf = new List<Vector3>(256);

                for (int i = 0; i < itemList.Count; i++)
                {
                    ItemDataSO item = itemList[i];
                    GameObject source = item.viewmodelPrefab != null ? item.viewmodelPrefab : item.worldPrefab;
                    if (source == null) continue;

                    GameObject instance = UnityEngine.Object.Instantiate(source);
                    EditorSceneManager.MoveGameObjectToScene(instance, previewScene);
                    PreparePreviewInstance(instance, item, baseColorId, mpb);

                    instance.transform.position = Vector3.zero;
                    instance.transform.rotation = GetItemPose(item);
                    instance.transform.localScale = Vector3.one;

                    FrameInstanceTightly(cam, instance, vertBuf);

                    Color32[] outPixels = RenderTransparentIcon(cam, rt, texBlack, texWhite, texOut);
                    string assetPath = $"{IconFolder}/Icon_{item.itemId}.png";
                    string fullPath = Path.GetFullPath(assetPath);
                    File.WriteAllBytes(fullPath, texOut.EncodeToPNG());
                    bakedPaths.Add(assetPath);
                    if (buildSheet) bakedThumbs.Add(outPixels);

                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }
            finally
            {
                RenderTexture.active = null;
                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
                if (texBlack != null) UnityEngine.Object.DestroyImmediate(texBlack);
                if (texWhite != null) UnityEngine.Object.DestroyImmediate(texWhite);
                if (texOut != null) UnityEngine.Object.DestroyImmediate(texOut);
                if (studioCubemap != null) UnityEngine.Object.DestroyImmediate(studioCubemap);

                EditorSceneManager.ClosePreviewScene(previewScene);

                RenderSettings.ambientMode = prevAmbientMode;
                RenderSettings.ambientSkyColor = prevSky;
                RenderSettings.ambientEquatorColor = prevEquator;
                RenderSettings.ambientGroundColor = prevGround;
                RenderSettings.defaultReflectionMode = prevReflMode;
                RenderSettings.customReflectionTexture = prevCustomRefl;
                RenderSettings.reflectionIntensity = prevReflIntensity;
                RenderSettings.skybox = prevSkybox;
                RenderSettings.fog = prevFog;
                DynamicGI.UpdateEnvironment();
            }

            if (bakedPaths.Count > 0)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.StartAssetEditing();
                try
                {
                    for (int i = 0; i < bakedPaths.Count; i++)
                    {
                        ConfigureIconTextureImporter(bakedPaths[i]);
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            int linkedCount = LinkExistingSprites(itemList);

            if (buildSheet && bakedThumbs.Count > 0)
            {
                WriteContactSheet(contactSheetPath, bakedThumbs);
            }

            Debug.Log($"[ItemIconBaker] Baked {bakedPaths.Count} transparent 256x256 3D PBR icons and linked {linkedCount}/{itemList.Count} ItemDataSO assets.");
        }

        private static int LinkExistingSprites(List<ItemDataSO> items)
        {
            int linked = 0;
            for (int i = 0; i < items.Count; i++)
            {
                ItemDataSO item = items[i];
                string assetPath = $"{IconFolder}/Icon_{item.itemId}.png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite != null)
                {
                    if (item.icon != sprite)
                    {
                        item.icon = sprite;
                        EditorUtility.SetDirty(item);
                    }
                    linked++;
                }
            }
            return linked;
        }

        private static void ConfigureIconTextureImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.mipmapEnabled = true;
            importer.mipMapBias = -0.5f;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = OutputSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.isReadable = false;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = 100f;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        private static void SetupStudioScene(Scene previewScene, Cubemap studioCubemap, out Camera cam)
        {
            var camGo = new GameObject("IconStudioCamera");
            EditorSceneManager.MoveGameObjectToScene(camGo, previewScene);
            camGo.transform.position = new Vector3(0f, 0f, -2.5f);
            camGo.transform.rotation = Quaternion.identity;

            cam = camGo.AddComponent<Camera>();
            cam.scene = previewScene;
            cam.cameraType = CameraType.Game;
            cam.cullingMask = ~0;
            cam.fieldOfView = 28f;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 20f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowHDR = false;
            cam.allowMSAA = false;

            UniversalAdditionalCameraData uac = camGo.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = false;
            uac.renderShadows = false;
            uac.requiresColorOption = CameraOverrideOption.Off;
            uac.requiresDepthOption = CameraOverrideOption.Off;
            uac.antialiasing = AntialiasingMode.None;
            uac.stopNaN = true;
            uac.dithering = false;

            var probeGo = new GameObject("IconStudioReflectionProbe");
            EditorSceneManager.MoveGameObjectToScene(probeGo, previewScene);
            probeGo.transform.position = Vector3.zero;
            ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = studioCubemap;
            probe.boxProjection = false;
            probe.size = new Vector3(24f, 24f, 24f);
            probe.intensity = 1.25f;
            probe.importance = 10;

            CreateDirectionalLight(previewScene, "StudioKeyLight", Quaternion.Euler(34f, -36f, 0f), new Color(1.0f, 0.96f, 0.90f), 1.90f);
            CreatePointLight(previewScene, "StudioFillLight", new Vector3(-1.8f, 0.9f, -1.9f), new Color(0.76f, 0.85f, 0.98f), 12f, 7.0f);
            CreatePointLight(previewScene, "StudioRimLight", new Vector3(-1.5f, 1.1f, 1.8f), new Color(0.68f, 0.86f, 1.0f), 12f, 10.5f);
            CreatePointLight(previewScene, "StudioBounceLight", new Vector3(1.1f, -1.6f, -1.1f), new Color(1.0f, 0.88f, 0.74f), 12f, 3.0f);
        }

        private static void CreateDirectionalLight(Scene scene, string name, Quaternion rot, Color color, float intensity)
        {
            var go = new GameObject(name);
            EditorSceneManager.MoveGameObjectToScene(go, scene);
            go.transform.rotation = rot;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = color;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        private static void CreatePointLight(Scene scene, string name, Vector3 pos, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            EditorSceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        internal static Cubemap BuildStudioSoftboxCubemap()
        {
            const int size = 64;
            var cube = new Cubemap(size, TextureFormat.RGBA32, true);
            Vector3 keyDir = new Vector3(0.55f, 0.72f, -0.45f).normalized;
            Vector3 rimDir = new Vector3(-0.72f, 0.35f, 0.60f).normalized;
            Vector3 fillDir = new Vector3(-0.65f, 0.20f, -0.72f).normalized;

            CubemapFace[] faces =
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };

            var pixels = new Color[size * size];
            for (int f = 0; f < faces.Length; f++)
            {
                for (int y = 0; y < size; y++)
                {
                    float v = (y + 0.5f) / size * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f;
                        Vector3 d = CubemapTexelDirection(faces[f], u, v);

                        float upFactor = Mathf.Clamp01(d.y * 0.5f + 0.5f);
                        Color baseCol = Color.Lerp(new Color(0.22f, 0.20f, 0.19f), new Color(0.46f, 0.52f, 0.62f), upFactor);
                        if (d.y > 0.2f)
                        {
                            baseCol = Color.Lerp(baseCol, new Color(0.74f, 0.82f, 0.92f), Mathf.SmoothStep(0.2f, 0.9f, d.y));
                        }

                        float keyDot = Mathf.Clamp01(Vector3.Dot(d, keyDir));
                        float keySoft = Mathf.Pow(keyDot, 5f) * 0.75f + Mathf.SmoothStep(0.76f, 0.92f, keyDot) * 1.15f;
                        baseCol += new Color(1.0f, 0.96f, 0.88f) * keySoft;

                        float rimDot = Mathf.Clamp01(Vector3.Dot(d, rimDir));
                        float rimSoft = Mathf.Pow(rimDot, 6f) * 0.65f + Mathf.SmoothStep(0.78f, 0.93f, rimDot) * 0.95f;
                        baseCol += new Color(0.62f, 0.82f, 1.0f) * rimSoft;

                        float fillDot = Mathf.Clamp01(Vector3.Dot(d, fillDir));
                        baseCol += new Color(0.68f, 0.74f, 0.82f) * (Mathf.Pow(fillDot, 4f) * 0.45f);

                        baseCol.r = Mathf.Clamp01(baseCol.r);
                        baseCol.g = Mathf.Clamp01(baseCol.g);
                        baseCol.b = Mathf.Clamp01(baseCol.b);
                        baseCol.a = 1f;
                        pixels[y * size + x] = baseCol;
                    }
                }
                cube.SetPixels(pixels, faces[f]);
            }

            cube.SmoothEdges(4);
            cube.Apply(true, false);
            return cube;
        }

        private static Vector3 CubemapTexelDirection(CubemapFace face, float u, float v)
        {
            switch (face)
            {
                case CubemapFace.PositiveX: return new Vector3(1f, -v, -u).normalized;
                case CubemapFace.NegativeX: return new Vector3(-1f, -v, u).normalized;
                case CubemapFace.PositiveY: return new Vector3(u, 1f, v).normalized;
                case CubemapFace.NegativeY: return new Vector3(u, -1f, -v).normalized;
                case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f).normalized;
                default: return new Vector3(-u, -v, -1f).normalized;
            }
        }

        private static void PreparePreviewInstance(GameObject instance, ItemDataSO item, int baseColorId, MaterialPropertyBlock mpb)
        {
            foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
            {
                col.enabled = false;
            }
            foreach (Rigidbody rb in instance.GetComponentsInChildren<Rigidbody>(true))
            {
                UnityEngine.Object.DestroyImmediate(rb);
            }
            foreach (Light l in instance.GetComponentsInChildren<Light>(true))
            {
                l.enabled = false;
            }
            foreach (ParticleSystem ps in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            foreach (ParticleSystemRenderer pr in instance.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                pr.enabled = false;
            }

            if (item.useVisualTint)
            {
                foreach (Renderer rend in instance.GetComponentsInChildren<Renderer>(true))
                {
                    if (rend == null || rend is ParticleSystemRenderer) continue;
                    int subCount = rend.sharedMaterials != null ? rend.sharedMaterials.Length : 1;
                    for (int m = 0; m < subCount; m++)
                    {
                        rend.GetPropertyBlock(mpb, m);
                        mpb.SetColor(baseColorId, item.visualTint);
                        rend.SetPropertyBlock(mpb, m);
                    }
                }
            }
        }

        private static Quaternion GetItemPose(ItemDataSO item)
        {
            switch (item.meshShape)
            {
                case ItemMeshShape.StoneAxe:
                case ItemMeshShape.CopperAxe:
                case ItemMeshShape.IronAxe:
                case ItemMeshShape.SteelAxe:
                case ItemMeshShape.StonePickaxe:
                case ItemMeshShape.CopperPickaxe:
                case ItemMeshShape.IronPickaxe:
                case ItemMeshShape.SteelPickaxe:
                case ItemMeshShape.CopperHoe:
                case ItemMeshShape.RepairHammer:
                    return Quaternion.Euler(12f, 0f, -38f) * Quaternion.Euler(0f, 108f, 0f);

                case ItemMeshShape.IronShovel:
                    return Quaternion.Euler(12f, 0f, -38f) * Quaternion.Euler(0f, 22f, 0f);

                case ItemMeshShape.HuntingBow:
                case ItemMeshShape.CompositeBow:
                    return Quaternion.Euler(10f, 0f, -34f) * Quaternion.Euler(0f, 108f, 0f);

                case ItemMeshShape.FishingRod:
                    return Quaternion.Euler(10f, 0f, -38f) * Quaternion.Euler(0f, 108f, 0f);

                case ItemMeshShape.FlintKnife:
                case ItemMeshShape.CopperSword:
                case ItemMeshShape.IronSword:
                case ItemMeshShape.SteelMachete:
                    return Quaternion.Euler(12f, 0f, -42f) * Quaternion.Euler(0f, 108f, 0f);

                case ItemMeshShape.GrilledFish:
                    return Quaternion.Euler(14f, 20f, -26f);

                case ItemMeshShape.WoodArrow:
                case ItemMeshShape.IronArrow:
                case ItemMeshShape.SteelArrow:
                case ItemMeshShape.FireArrow:
                case ItemMeshShape.WoodSpear:
                case ItemMeshShape.IronSpear:
                case ItemMeshShape.ObsidianSpear:
                    return Quaternion.Euler(10f, 0f, -42f) * Quaternion.Euler(0f, 108f, 0f);

                case ItemMeshShape.Torch:
                    return Quaternion.Euler(10f, 0f, -28f) * Quaternion.Euler(0f, 40f, 0f);

                case ItemMeshShape.CoastalTrout:
                case ItemMeshShape.LagoonPerch:
                case ItemMeshShape.SilverSardine:
                case ItemMeshShape.CoastalMackerel:
                case ItemMeshShape.SandFlounder:
                case ItemMeshShape.LagoonBream:
                case ItemMeshShape.SpottedMullet:
                case ItemMeshShape.GoldenSnapper:
                case ItemMeshShape.SeaBass:
                case ItemMeshShape.RedGrouper:
                case ItemMeshShape.EmeraldCatfish:
                case ItemMeshShape.TidepoolGoby:
                case ItemMeshShape.ReefParrotfish:
                case ItemMeshShape.BlueTang:
                case ItemMeshShape.ClownWrasse:
                case ItemMeshShape.Lionfish:
                case ItemMeshShape.MorayEel:
                case ItemMeshShape.StripedTriggerfish:
                case ItemMeshShape.CoralGrouper:
                case ItemMeshShape.BarredBarracuda:
                case ItemMeshShape.SunsetAngelfish:
                case ItemMeshShape.BluefinTuna:
                case ItemMeshShape.IslandSalmon:
                case ItemMeshShape.SilverSwordfish:
                case ItemMeshShape.MahiMahi:
                case ItemMeshShape.DeepCod:
                case ItemMeshShape.MoonlightLanternfish:
                case ItemMeshShape.ObsidianSquid:
                case ItemMeshShape.KingHalibut:
                case ItemMeshShape.AbyssalAngler:
                case ItemMeshShape.CrimsonOarfish:
                case ItemMeshShape.TigerPrawn:
                case ItemMeshShape.SpinyLobster:
                case ItemMeshShape.MantisShrimp:
                    return Quaternion.Euler(12f, 0f, 18f) * Quaternion.Euler(0f, 18f, 0f);

                case ItemMeshShape.CharredSardineSkewer:
                case ItemMeshShape.ChargrilledOctopus:
                case ItemMeshShape.SmokedEelSkewers:
                case ItemMeshShape.SpicyMantisGrill:
                    return Quaternion.Euler(14f, 20f, -26f);

                case ItemMeshShape.IslandBouillabaisse:
                case ItemMeshShape.KelpDashiMisoSoup:
                case ItemMeshShape.CreamyClamChowder:
                case ItemMeshShape.SpicyTomYumPrawn:
                case ItemMeshShape.CoconutCrabCurry:
                case ItemMeshShape.GrouperGingerBroth:
                case ItemMeshShape.AbyssalLanternConsomme:
                case ItemMeshShape.AbaloneGinsengStew:
                case ItemMeshShape.CaviarVelvetBisque:
                case ItemMeshShape.FishermanHotpot:
                case ItemMeshShape.LagoonCeviche:
                case ItemMeshShape.SeaGrapeCitrusSalad:
                case ItemMeshShape.WakameCucumberSalad:
                case ItemMeshShape.SeaCucumberBraise:
                case ItemMeshShape.RoyalTidepoolRamen:
                case ItemMeshShape.MackerelSaltGrill:
                case ItemMeshShape.SnapperHerbRoast:
                case ItemMeshShape.EmberSpicedTunaSteak:
                case ItemMeshShape.GarlicButterLobster:
                case ItemMeshShape.OysterRockefeller:
                case ItemMeshShape.GrilledSwordfishFillet:
                case ItemMeshShape.BlackPepperKingCrab:
                case ItemMeshShape.ChiliGarlicSquid:
                case ItemMeshShape.TamarindMahiGlaze:
                case ItemMeshShape.HoneyGlazedSalmon:
                case ItemMeshShape.ButterSearedScallops:
                case ItemMeshShape.OysterSauceKelpStirFry:
                case ItemMeshShape.CrispyBatteredCod:
                case ItemMeshShape.CitrusPanFlounder:
                case ItemMeshShape.CuminSearedBarracuda:
                case ItemMeshShape.TurmericCatfishSkillet:
                case ItemMeshShape.NoriTunaRoll:
                case ItemMeshShape.SeaUrchinNigiri:
                case ItemMeshShape.PickledHerringMullet:
                case ItemMeshShape.CoconutRedDulseWrap:
                case ItemMeshShape.ChilledMusselVinaigrette:
                case ItemMeshShape.GoldenCaviarCanape:
                case ItemMeshShape.SmokedParrotfishTartare:
                case ItemMeshShape.SailorFishPie:
                case ItemMeshShape.BakedHalibutEnPapillote:
                case ItemMeshShape.StuffedGiantClamBake:
                case ItemMeshShape.CrimsonOarfishBanquet:
                case ItemMeshShape.EmberCalderaSeafoodPaella:
                case ItemMeshShape.CoastalSmokedPlatter:
                case ItemMeshShape.ReefKingSurfAndTurf:
                case ItemMeshShape.SovereignOceanFeast:
                case ItemMeshShape.RefinedSeaSalt:
                case ItemMeshShape.IslandBlackPepper:
                case ItemMeshShape.SmokedPaprika:
                case ItemMeshShape.CrushedChiliFlakes:
                case ItemMeshShape.TurmericPowder:
                case ItemMeshShape.RoastedGarlicPowder:
                case ItemMeshShape.CoconutCream:
                case ItemMeshShape.HoneyGlaze:
                case ItemMeshShape.HerbButter:
                case ItemMeshShape.TamarindPaste:
                case ItemMeshShape.DashiKelpBroth:
                case ItemMeshShape.RichFishStock:
                case ItemMeshShape.ShellfishBisqueBase:
                case ItemMeshShape.BoneBroth:
                case ItemMeshShape.FermentedMiso:
                case ItemMeshShape.SeasonedBatter:
                case ItemMeshShape.FlatbreadDough:
                case ItemMeshShape.EmberSpiceRub:
                case ItemMeshShape.GoldenCaviar:
                case ItemMeshShape.KingCrab:
                case ItemMeshShape.ReefOctopus:
                    return Quaternion.Euler(-42f, -28f, 0f);

                case ItemMeshShape.CastawayJournal:
                    return Quaternion.Euler(-46f, -30f, -10f);

                case ItemMeshShape.WoodenRaft:
                case ItemMeshShape.ExplorerSailboat:
                    return Quaternion.Euler(-22f, -38f, 0f);

                case ItemMeshShape.RawMeat:
                case ItemMeshShape.CookedMeat:
                case ItemMeshShape.BurntMeat:
                case ItemMeshShape.BakedPotato:
                case ItemMeshShape.WildHoneycomb:
                    return Quaternion.Euler(-38f, -28f, 0f);

                case ItemMeshShape.MushroomSoup:
                case ItemMeshShape.HeartyStew:
                case ItemMeshShape.PumpkinSoup:
                    return Quaternion.Euler(-50f, -32f, 0f);

                case ItemMeshShape.CampfireKit:
                case ItemMeshShape.ChamomileTea:
                case ItemMeshShape.AloeSalve:
                    return Quaternion.Euler(-34f, -32f, 0f);

                case ItemMeshShape.WoodLog:
                case ItemMeshShape.StickBundle:
                case ItemMeshShape.OakLog:
                case ItemMeshShape.BirchLog:
                case ItemMeshShape.CedarLog:
                case ItemMeshShape.Driftwood:
                case ItemMeshShape.WoodPlank:
                case ItemMeshShape.HardwoodPlank:
                    return Quaternion.Euler(-24f, 34f, -10f);

                case ItemMeshShape.IronNails:
                    return Quaternion.Euler(-36f, -26f, 0f);

                case ItemMeshShape.IronIngot:
                case ItemMeshShape.CopperIngot:
                case ItemMeshShape.BronzeIngot:
                case ItemMeshShape.SteelIngot:
                case ItemMeshShape.SilverIngot:
                case ItemMeshShape.GoldIngot:
                    return Quaternion.Euler(-28f, 38f, -8f);

                default:
                    return Quaternion.Euler(-24f, -34f, 0f);
            }
        }

        private static void FrameInstanceTightly(Camera cam, GameObject instance, List<Vector3> worldVerts)
        {
            CollectWorldVertices(instance, worldVerts);
            if (worldVerts.Count == 0)
            {
                cam.transform.position = new Vector3(0f, 0f, -1.5f);
                cam.nearClipPlane = 0.02f;
                cam.farClipPlane = 10f;
                return;
            }

            ComputeMinMax(worldVerts, out Vector3 min, out Vector3 max);
            Vector3 center = (min + max) * 0.5f;
            instance.transform.position -= center;

            CollectWorldVertices(instance, worldVerts);
            ComputeMinMax(worldVerts, out min, out max);

            float tanHalfFov = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            const float fillRatio = 0.84f;
            float maxTan = tanHalfFov * fillRatio;

            float halfExtent = Mathf.Max((max.x - min.x) * 0.5f, (max.y - min.y) * 0.5f);
            float cx = 0f;
            float cy = 0f;
            float camZ = min.z - Mathf.Max(0.35f, halfExtent / Mathf.Max(0.05f, maxTan));

            for (int iter = 0; iter < 3; iter++)
            {
                float minNx = float.PositiveInfinity;
                float maxNx = float.NegativeInfinity;
                float minNy = float.PositiveInfinity;
                float maxNy = float.NegativeInfinity;

                for (int i = 0; i < worldVerts.Count; i++)
                {
                    Vector3 v = worldVerts[i];
                    float dz = Mathf.Max(0.05f, v.z - camZ);
                    float nx = (v.x - cx) / dz;
                    float ny = (v.y - cy) / dz;
                    if (nx < minNx) minNx = nx;
                    if (nx > maxNx) maxNx = nx;
                    if (ny < minNy) minNy = ny;
                    if (ny > maxNy) maxNy = ny;
                }

                float depthCenter = Mathf.Max(0.25f, -camZ);
                cx += (minNx + maxNx) * 0.5f * depthCenter;
                cy += (minNy + maxNy) * 0.5f * depthCenter;

                float reqCamZ = min.z - 0.15f;
                for (int i = 0; i < worldVerts.Count; i++)
                {
                    Vector3 v = worldVerts[i];
                    float reqX = v.z - Mathf.Abs(v.x - cx) / maxTan;
                    float reqY = v.z - Mathf.Abs(v.y - cy) / maxTan;
                    if (reqX < reqCamZ) reqCamZ = reqX;
                    if (reqY < reqCamZ) reqCamZ = reqY;
                }
                camZ = Mathf.Min(reqCamZ, -0.28f);
            }

            cam.transform.position = new Vector3(cx, cy, camZ);
            cam.transform.rotation = Quaternion.identity;
            cam.nearClipPlane = Mathf.Max(0.01f, (min.z - camZ) * 0.5f);
            cam.farClipPlane = (max.z - camZ) + 4f;
        }

        private static void CollectWorldVertices(GameObject root, List<Vector3> outVerts)
        {
            outVerts.Clear();
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int f = 0; f < filters.Length; f++)
            {
                MeshFilter mf = filters[f];
                if (mf == null || mf.sharedMesh == null) continue;
                MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;

                Matrix4x4 l2w = mf.transform.localToWorldMatrix;
                Vector3[] verts = mf.sharedMesh.vertices;
                for (int v = 0; v < verts.Length; v++)
                {
                    outVerts.Add(l2w.MultiplyPoint3x4(verts[v]));
                }
            }
        }

        private static void ComputeMinMax(List<Vector3> verts, out Vector3 min, out Vector3 max)
        {
            min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 v = verts[i];
                if (v.x < min.x) min.x = v.x;
                if (v.y < min.y) min.y = v.y;
                if (v.z < min.z) min.z = v.z;
                if (v.x > max.x) max.x = v.x;
                if (v.y > max.y) max.y = v.y;
                if (v.z > max.z) max.z = v.z;
            }
        }

        private static Color32[] RenderTransparentIcon(Camera cam, RenderTexture rt, Texture2D texBlack, Texture2D texWhite, Texture2D texOut)
        {
            var rect = new Rect(0, 0, RenderSize, RenderSize);

            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.Render();
            RenderTexture.active = rt;
            texBlack.ReadPixels(rect, 0, 0);
            texBlack.Apply(false, false);

            cam.backgroundColor = new Color(1f, 1f, 1f, 1f);
            cam.Render();
            RenderTexture.active = rt;
            texWhite.ReadPixels(rect, 0, 0);
            texWhite.Apply(false, false);
            RenderTexture.active = null;

            Color32[] blk = texBlack.GetPixels32();
            Color32[] wht = texWhite.GetPixels32();

            var hiLinearR = new float[RenderSize * RenderSize];
            var hiLinearG = new float[RenderSize * RenderSize];
            var hiLinearB = new float[RenderSize * RenderSize];
            var hiAlpha = new float[RenderSize * RenderSize];

            const float inv255 = 1f / 255f;
            for (int i = 0; i < blk.Length; i++)
            {
                float br = blk[i].r * inv255;
                float bg = blk[i].g * inv255;
                float bb = blk[i].b * inv255;

                float wr = wht[i].r * inv255;
                float wg = wht[i].g * inv255;
                float wb = wht[i].b * inv255;

                float bgLeak = Mathf.Clamp01(((wr - br) + (wg - bg) + (wb - bb)) / 3f);
                float a = 1f - bgLeak;
                if (a < 0.02f)
                {
                    hiAlpha[i] = 0f;
                    continue;
                }

                float r = Mathf.Clamp01(br / a);
                float g = Mathf.Clamp01(bg / a);
                float b = Mathf.Clamp01(bb / a);

                hiLinearR[i] = Mathf.GammaToLinearSpace(r);
                hiLinearG[i] = Mathf.GammaToLinearSpace(g);
                hiLinearB[i] = Mathf.GammaToLinearSpace(b);
                hiAlpha[i] = a;
            }

            var outPixels = new Color32[OutputSize * OutputSize];
            for (int y = 0; y < OutputSize; y++)
            {
                int sy = y * 2;
                for (int x = 0; x < OutputSize; x++)
                {
                    int sx = x * 2;
                    int i0 = sy * RenderSize + sx;
                    int i1 = i0 + 1;
                    int i2 = (sy + 1) * RenderSize + sx;
                    int i3 = i2 + 1;

                    float a0 = hiAlpha[i0];
                    float a1 = hiAlpha[i1];
                    float a2 = hiAlpha[i2];
                    float a3 = hiAlpha[i3];
                    float sumA = a0 + a1 + a2 + a3;

                    if (sumA <= 0.01f)
                    {
                        outPixels[y * OutputSize + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float lr = (hiLinearR[i0] * a0 + hiLinearR[i1] * a1 + hiLinearR[i2] * a2 + hiLinearR[i3] * a3) / sumA;
                    float lg = (hiLinearG[i0] * a0 + hiLinearG[i1] * a1 + hiLinearG[i2] * a2 + hiLinearG[i3] * a3) / sumA;
                    float lb = (hiLinearB[i0] * a0 + hiLinearB[i1] * a1 + hiLinearB[i2] * a2 + hiLinearB[i3] * a3) / sumA;

                    byte cr = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.LinearToGammaSpace(lr) * 255f), 0, 255);
                    byte cg = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.LinearToGammaSpace(lg) * 255f), 0, 255);
                    byte cb = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.LinearToGammaSpace(lb) * 255f), 0, 255);
                    byte ca = (byte)Mathf.Clamp(Mathf.RoundToInt((sumA * 0.25f) * 255f), 0, 255);

                    outPixels[y * OutputSize + x] = new Color32(cr, cg, cb, ca);
                }
            }

            texOut.SetPixels32(outPixels);
            texOut.Apply(false, false);
            return outPixels;
        }

        private static void WriteContactSheet(string sheetPath, List<Color32[]> icons)
        {
            const int cols = 12;
            const int cell = 96;
            const int pad = 6;
            int rows = Mathf.CeilToInt(icons.Count / (float)cols);
            int width = cols * (cell + pad) + pad;
            int height = rows * (cell + pad) + pad;

            var pixels = new Color32[width * height];
            var bgPage = new Color32(14, 19, 28, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bgPage;

            for (int idx = 0; idx < icons.Count; idx++)
            {
                int col = idx % cols;
                int row = idx / cols;
                int ox = pad + col * (cell + pad);
                int oy = height - pad - (row + 1) * (cell + pad) + pad;

                Color32[] src = icons[idx];
                for (int y = 0; y < cell; y++)
                {
                    int srcY = Mathf.Clamp(Mathf.FloorToInt((y + 0.5f) * OutputSize / cell), 0, OutputSize - 1);
                    for (int x = 0; x < cell; x++)
                    {
                        int srcX = Mathf.Clamp(Mathf.FloorToInt((x + 0.5f) * OutputSize / cell), 0, OutputSize - 1);
                        Color32 fg = src[srcY * OutputSize + srcX];
                        bool checker = ((x >> 3) ^ (y >> 3)) % 2 == 0;
                        Color32 tile = checker ? new Color32(22, 30, 44, 255) : new Color32(27, 36, 52, 255);

                        float a = fg.a / 255f;
                        byte r = (byte)Mathf.RoundToInt(fg.r * a + tile.r * (1f - a));
                        byte g = (byte)Mathf.RoundToInt(fg.g * a + tile.g * (1f - a));
                        byte b = (byte)Mathf.RoundToInt(fg.b * a + tile.b * (1f - a));
                        pixels[(oy + y) * width + (ox + x)] = new Color32(r, g, b, 255);
                    }
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(sheetPath)));
            var sheet = new Texture2D(width, height, TextureFormat.RGBA32, false);
            sheet.SetPixels32(pixels);
            sheet.Apply(false, false);
            File.WriteAllBytes(sheetPath, sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);
        }

        private static void EnsureFolderHierarchy(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
