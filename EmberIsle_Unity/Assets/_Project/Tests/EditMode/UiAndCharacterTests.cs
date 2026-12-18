using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class UiAndCharacterTests
    {
        [Test]
        public void SurvivalModeConfig_ResolveBuildCost_AppliesMultiplierAndFreeMode()
        {
            SurvivalModeConfigSO mode = ScriptableObject.CreateInstance<SurvivalModeConfigSO>();
            mode.freeBuildCost = false;
            mode.buildCostMultiplier = 0.5f;

            Assert.AreEqual(1, mode.ResolveBuildCost(1));
            Assert.AreEqual(1, mode.ResolveBuildCost(2));
            Assert.AreEqual(2, mode.ResolveBuildCost(3));
            Assert.AreEqual(2, mode.ResolveBuildCost(4));

            mode.freeBuildCost = true;
            Assert.AreEqual(0, mode.ResolveBuildCost(5));

            Object.DestroyImmediate(mode);
        }

        [Test]
        public void CharacterProfileSO_SanitizesOutOfRangeValues()
        {
            CharacterProfileSO profile = ScriptableObject.CreateInstance<CharacterProfileSO>();
            CharacterAppearanceData sanitized = profile.Sanitize(new CharacterAppearanceData
            {
                survivorName = "   ",
                bodyPreset = 99,
                hairStyle = -5,
                hairColorIndex = 99,
                skinToneIndex = 42,
                eyeColorIndex = -2,
                facialHairIndex = 20,
                accessoryIndex = -1,
                outfitIndex = 99,
                hasCreatedCharacter = true
            });

            Assert.AreEqual("Castaway", sanitized.survivorName);
            Assert.AreEqual(3, sanitized.bodyPreset);
            Assert.AreEqual(0, sanitized.hairStyle);
            Assert.AreEqual(7, sanitized.hairColorIndex);
            Assert.AreEqual(7, sanitized.skinToneIndex);
            Assert.AreEqual(0, sanitized.eyeColorIndex);
            Assert.AreEqual(3, sanitized.facialHairIndex);
            Assert.AreEqual(0, sanitized.accessoryIndex);
            Assert.AreEqual(5, sanitized.outfitIndex);
            Assert.IsTrue(sanitized.hasCreatedCharacter);

            Object.DestroyImmediate(profile);
        }

        [Test]
        public void CharacterAppearanceData_RoundTripsThroughEmberIsleSaveData()
        {
            var src = new EmberIsleSaveData
            {
                hasCreatedCharacter = true,
                survivorName = "Kaelen",
                bodyPreset = 2,
                hairStyle = 6,
                hairColorIndex = 4,
                skinToneIndex = 5,
                eyeColorIndex = 3,
                facialHairIndex = 2,
                accessoryIndex = 1,
                outfitIndex = 4
            };

            string json = JsonUtility.ToJson(src);
            EmberIsleSaveData dst = JsonUtility.FromJson<EmberIsleSaveData>(json);

            Assert.IsTrue(dst.hasCreatedCharacter);
            Assert.AreEqual("Kaelen", dst.survivorName);
            Assert.AreEqual(2, dst.bodyPreset);
            Assert.AreEqual(6, dst.hairStyle);
            Assert.AreEqual(4, dst.hairColorIndex);
            Assert.AreEqual(5, dst.skinToneIndex);
            Assert.AreEqual(3, dst.eyeColorIndex);
            Assert.AreEqual(2, dst.facialHairIndex);
            Assert.AreEqual(1, dst.accessoryIndex);
            Assert.AreEqual(4, dst.outfitIndex);
        }

        [Test]
        public void GeneratedUiSprites_ExistAsValidSpriteAssets()
        {
            string[] paths =
            {
                "Assets/_Project/Art/UI/UI_RoundedCard.png",
                "Assets/_Project/Art/UI/UI_WhiteFill.png",
                "Assets/_Project/Art/UI/UI_CircleRing.png"
            };
            for (int i = 0; i < paths.Length; i++)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
                Assert.IsNotNull(sp, $"Expected UI Sprite at {paths[i]}");
            }
        }

        [Test]
        public void PureEventChannelUiScripts_HaveZeroGameplayNamespaceReferences()
        {
            string[] uiScripts =
            {
                "Assets/_Project/Scripts/UI/SurvivalHudController.cs",
                "Assets/_Project/Scripts/UI/CraftingInventoryPanel.cs",
                "Assets/_Project/Scripts/UI/CharacterPreviewStageController.cs"
            };

            for (int i = 0; i < uiScripts.Length; i++)
            {
                string src = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(uiScripts[i]));
                Assert.IsFalse(src.Contains("EmberIsle.Gameplay"), $"{uiScripts[i]} must not reference EmberIsle.Gameplay.");
            }
        }

        [Test]
        public void CharacterMasterFbx_HasValidHumanoidAvatar_AndExpectedVariantMeshes()
        {
            const string masterPath = "Assets/_Project/Art/Meshes/Character/CHAR_Survivor_Master.fbx";
            const string fpPath = "Assets/_Project/Art/Meshes/Character/CHAR_Survivor_FPArms.fbx";
            const string prefab3pPath = "Assets/_Project/Prefabs/Character/Prefab_Survivor_3P.prefab";

            GameObject master = AssetDatabase.LoadAssetAtPath<GameObject>(masterPath);
            GameObject fp = AssetDatabase.LoadAssetAtPath<GameObject>(fpPath);
            GameObject prefab3p = AssetDatabase.LoadAssetAtPath<GameObject>(prefab3pPath);
            Assert.IsNotNull(master, $"Missing {masterPath}");
            Assert.IsNotNull(fp, $"Missing {fpPath}");
            Assert.IsNotNull(prefab3p, $"Missing {prefab3pPath}");

            Avatar avatar = null;
            Object[] subs = AssetDatabase.LoadAllAssetsAtPath(masterPath);
            for (int i = 0; i < subs.Length; i++)
            {
                if (subs[i] is Avatar av)
                {
                    avatar = av;
                    break;
                }
            }

            Assert.IsNotNull(avatar, "Humanoid Avatar sub-asset missing on CHAR_Survivor_Master.fbx.");
            Assert.IsTrue(avatar.isValid, "CHAR_Survivor_Master Avatar is not valid.");
            Assert.IsTrue(avatar.isHuman, "CHAR_Survivor_Master Avatar must be Humanoid.");

            static Transform FindDeep(Transform root, string exactName)
            {
                if (root == null) return null;
                if (root.name == exactName) return root;
                for (int i = 0; i < root.childCount; i++)
                {
                    Transform found = FindDeep(root.GetChild(i), exactName);
                    if (found != null) return found;
                }
                return null;
            }

            for (int i = 0; i < 4; i++) Assert.IsNotNull(FindDeep(master.transform, $"Body_{i}"), $"Missing Body_{i}");
            for (int i = 0; i < 8; i++) Assert.IsNotNull(FindDeep(master.transform, $"Hair_{i}"), $"Missing Hair_{i}");
            for (int i = 1; i <= 3; i++) Assert.IsNotNull(FindDeep(master.transform, $"FacialHair_{i}"), $"Missing FacialHair_{i}");
            for (int i = 1; i <= 3; i++) Assert.IsNotNull(FindDeep(master.transform, $"Accessory_{i}"), $"Missing Accessory_{i}");
            for (int i = 0; i < 3; i++) Assert.IsNotNull(FindDeep(master.transform, $"OutfitDetail_{i}"), $"Missing OutfitDetail_{i}");
            Assert.IsNotNull(FindDeep(master.transform, "RightHand_GripSocket"), "Missing RightHand_GripSocket bone on master FBX.");

            Assert.IsNotNull(FindDeep(fp.transform, "ArmsMesh"), "Missing ArmsMesh on FP Arms FBX.");
            Assert.IsNotNull(FindDeep(fp.transform, "ViewmodelHandSocket"), "Missing ViewmodelHandSocket bone on FP Arms FBX.");
        }
    }
}
