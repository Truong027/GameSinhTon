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
    }
}
