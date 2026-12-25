using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class WorldV35MiningAndAudioTests
    {
        [Test]
        public void StrataHardness_AndDeepRockClassification_FollowGeologicalHierarchy()
        {
            float hSoil = VoxelStrataClassifier.GetStratumHardness(VoxelStratumKind.Soil);
            float hSand = VoxelStrataClassifier.GetStratumHardness(VoxelStratumKind.Sand);
            float hGravel = VoxelStrataClassifier.GetStratumHardness(VoxelStratumKind.Gravel);
            float hStone = VoxelStrataClassifier.GetStratumHardness(VoxelStratumKind.Stone);
            float hGranite = VoxelStrataClassifier.GetStratumHardness(VoxelStratumKind.Granite);
            float hBasalt = VoxelStrataClassifier.GetStratumHardness(VoxelStratumKind.Basalt);
            float hDeepRock = VoxelStrataClassifier.GetStratumHardness(VoxelStratumKind.DeepRock);
            float hBedrock = VoxelStrataClassifier.GetStratumHardness(VoxelStratumKind.Bedrock);

            Assert.AreEqual(hSoil, hSand, 0.001f);
            Assert.Less(hSoil, hGravel);
            Assert.Less(hGravel, hStone);
            Assert.Less(hStone, hGranite);
            Assert.Less(hGranite, hBasalt);
            Assert.AreEqual(hBasalt, hDeepRock, 0.001f);
            Assert.Greater(hBedrock, 1000f);

            var deep = VoxelStrataClassifier.Classify(new Vector3(12f, -115f, 18f), 742191, out _, out _, out int minTier);
            Assert.AreEqual(VoxelStratumKind.DeepRock, deep, "Depth -115m should classify as DeepRock stratum.");
            Assert.GreaterOrEqual(minTier, 2);
        }

        [Test]
        public void OreStratification_TriangularCurves_And3DVeinClustering_AreStratifiedByDepth()
        {
            Assert.Greater(OreStratificationTable.TriangularDepthWeight(-14f, -48f, -14f, -2f), 0.99f);
            Assert.AreEqual(0f, OreStratificationTable.TriangularDepthWeight(-120f, -48f, -14f, -2f), 0.001f);
            Assert.Greater(OreStratificationTable.TriangularDepthWeight(-108f, -127f, -108f, -72f), 0.99f);
            Assert.Greater(OreStratificationTable.TriangularDepthWeight(-110f, -127f, -108f, -72f), 0.85f);
            Assert.AreEqual(0f, OreStratificationTable.TriangularDepthWeight(-10f, -127f, -108f, -72f), 0.001f);

            int seed = 551923;
            int shallowCoalCopper = 0;
            int midIronSilver = 0;
            int deepGoldGemObs = 0;
            int neighborCoherent = 0;
            int neighborChecks = 0;

            for (int x = -120; x <= 120; x += 24)
            {
                for (int z = -120; z <= 120; z += 24)
                {
                    if (OreStratificationTable.SampleOreVeinAt(new Vector3(x, -16f, z), seed, out UndergroundOreKind sk, out _))
                    {
                        if (sk == UndergroundOreKind.Coal || sk == UndergroundOreKind.Copper) shallowCoalCopper++;
                    }
                    if (OreStratificationTable.SampleOreVeinAt(new Vector3(x, -56f, z), seed, out UndergroundOreKind mk, out _))
                    {
                        if (mk == UndergroundOreKind.Iron || mk == UndergroundOreKind.SilverQuartz) midIronSilver++;
                    }
                    Vector3 deepPt = new Vector3(x, -106f, z);
                    if (OreStratificationTable.SampleOreVeinAt(deepPt, seed, out UndergroundOreKind dk, out _))
                    {
                        if (dk == UndergroundOreKind.Gold || dk == UndergroundOreKind.GemCluster || dk == UndergroundOreKind.ObsidianShard)
                        {
                            deepGoldGemObs++;
                        }
                        neighborChecks++;
                        if (OreStratificationTable.SampleOreVeinAt(deepPt + new Vector3(1.2f, 0f, 0f), seed, out UndergroundOreKind dk2, out _) && dk2 == dk)
                        {
                            neighborCoherent++;
                        }
                    }
                }
            }

            Assert.Greater(shallowCoalCopper, 0, "Expected Coal/Copper veins in shallow stratum (-16m).");
            Assert.Greater(midIronSilver, 0, "Expected Iron/SilverQuartz veins in mid stratum (-56m).");
            Assert.Greater(deepGoldGemObs, 0, "Expected Gold/Gem/Obsidian veins in deep stratum (-106m).");
            Assert.Greater(neighborCoherent, 0, "3D ore veins should form coherent multi-meter clusters.");
            Debug.Log($"[V35_ORE_CURVES] Shallow={shallowCoalCopper} Mid={midIronSilver} Deep={deepGoldGemObs} Coherent={neighborCoherent}/{neighborChecks}");
        }

        [Test]
        public void DeepOreVeinPrefabs_AllSevenExist_WithCalibratedPbrAndInstancing()
        {
            string[] names =
            {
                "Node_DeepCoalVein", "Node_DeepCopperVein", "Node_DeepIronVein",
                "Node_SilverQuartzVein", "Node_GoldVein", "Node_GemClusterVein", "Node_ObsidianShardVein"
            };
            for (int i = 0; i < names.Length; i++)
            {
                string path = $"Assets/_Project/Prefabs/Nodes/{names[i]}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing deep ore prefab: {path}");
                Assert.IsNotNull(prefab.GetComponent("ResourceNode"), $"{names[i]} must include ResourceNode.");
                var mr = prefab.GetComponent<MeshRenderer>();
                Assert.IsNotNull(mr, $"{names[i]} must include MeshRenderer.");
                foreach (Material m in mr.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{names[i]} has null material slot.");
                    Assert.IsTrue(m.enableInstancing, $"{m.name} must keep GPU Instancing enabled.");
                    Assert.IsNotNull(m.GetTexture("_BumpMap"), $"{m.name} missing _BumpMap.");
                    Assert.IsNotNull(m.GetTexture("_MetallicGlossMap"), $"{m.name} missing _MetallicGlossMap.");
                }
            }
        }

        [Test]
        public void SoundscapeConfigAsset_HasFourStereoStreamingMusicTracks()
        {
            const string path = "Assets/_Project/Config/Audio/SoundscapeConfig.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<SoundscapeConfigSO>(path);
            Assert.IsNotNull(cfg, $"Missing {path}.");

            AudioClip[] tracks =
            {
                cfg.dayExplorationMusic,
                cfg.nightMysteryMusic,
                cfg.caveDepthsMusic,
                cfg.bloodMoonCombatMusic
            };
            string[] labels = { "DayExploration", "NightMystery", "CaveDepths", "BloodMoonCombat" };

            for (int i = 0; i < tracks.Length; i++)
            {
                Assert.IsNotNull(tracks[i], $"SoundscapeConfig missing {labels[i]} music clip.");
                Assert.AreEqual(2, tracks[i].channels, $"{labels[i]} must be Stereo (2 channels).");
                Assert.AreEqual(44100, tracks[i].frequency, $"{labels[i]} must be 44100 Hz.");
                Assert.GreaterOrEqual(tracks[i].length, 30f, $"{labels[i]} must be >= 30s studio loop.");

                string clipPath = AssetDatabase.GetAssetPath(tracks[i]);
                var importer = AssetImporter.GetAtPath(clipPath) as AudioImporter;
                Assert.IsNotNull(importer, $"Missing AudioImporter for {clipPath}.");
                Assert.AreEqual(AudioClipLoadType.Streaming, importer.defaultSampleSettings.loadType, $"{labels[i]} should use Streaming load type.");
            }
        }

        [Test]
        public void GraphicsSettings_FiveAudioBuses_ClampAndMigrateLegacyJson()
        {
            // Legacy JSON without audio fields should migrate cleanly to defaults
            string legacyJson = "{\"preset\":1,\"detailedChunkRadius\":4,\"lodChunkRadius\":10,\"renderScale\":0.9,\"msaaSamples\":2,\"shadowQuality\":1,\"shadowDistance\":65,\"foliageDensity\":0.75,\"postProcessingEnabled\":true,\"vSyncCount\":1,\"targetFrameRate\":60}";
            GraphicsSettingsData migrated = JsonUtility.FromJson<GraphicsSettingsData>(legacyJson).Sanitized();
            Assert.IsTrue(migrated.hasAudioVolumes);
            Assert.AreEqual(1.00f, migrated.masterVolume, 0.001f);
            Assert.AreEqual(0.65f, migrated.musicVolume, 0.001f);
            Assert.AreEqual(0.90f, migrated.sfxVolume, 0.001f);
            Assert.AreEqual(0.80f, migrated.ambienceVolume, 0.001f);
            Assert.AreEqual(0.85f, migrated.uiVolume, 0.001f);

            // Clamping bounds check
            GraphicsSettingsData dirty = migrated;
            dirty.masterVolume = 2.4f;
            dirty.musicVolume = -0.5f;
            dirty.sfxVolume = 0.55f;
            dirty.ambienceVolume = 1.8f;
            dirty.uiVolume = -1.2f;
            dirty = dirty.Sanitized();
            Assert.AreEqual(1.0f, dirty.masterVolume, 0.001f);
            Assert.AreEqual(0.0f, dirty.musicVolume, 0.001f);
            Assert.AreEqual(0.55f, dirty.sfxVolume, 0.001f);
            Assert.AreEqual(1.0f, dirty.ambienceVolume, 0.001f);
            Assert.AreEqual(0.0f, dirty.uiVolume, 0.001f);
        }
    }
}
