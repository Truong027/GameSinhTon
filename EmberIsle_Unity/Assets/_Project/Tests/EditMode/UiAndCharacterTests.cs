using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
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
            string[] pureScripts =
            {
                "Assets/_Project/Scripts/UI/SurvivalHudController.cs",
                "Assets/_Project/Scripts/UI/CraftingInventoryPanel.cs",
                "Assets/_Project/Scripts/UI/CookingPotPanel.cs",
                "Assets/_Project/Scripts/UI/RadialQuickWheelPanel.cs",
                "Assets/_Project/Scripts/UI/DiegeticWorldBadgeController.cs",
                "Assets/_Project/Scripts/UI/BuildModeHud.cs",
                "Assets/_Project/Scripts/UI/CharacterPreviewStageController.cs",
                "Assets/_Project/Scripts/Core/Animation/HairSpringBone.cs"
            };

            for (int i = 0; i < pureScripts.Length; i++)
            {
                string src = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(pureScripts[i]));
                Assert.IsFalse(src.Contains("EmberIsle.Gameplay"), $"{pureScripts[i]} must not reference EmberIsle.Gameplay.");
            }
        }

        [Test]
        public void RadialMenuConfig_AndWorldBadgeCookSlot_SupportBurnWarnings()
        {
            RadialMenuConfigSO cfg = ScriptableObject.CreateInstance<RadialMenuConfigSO>();
            try
            {
                Assert.Greater(cfg.wheelRadius, 100f);
                Assert.Greater(cfg.hoverScale, 1.0f);
                Assert.Greater(cfg.centerDeadzone, 10f);

                var snap = new WorldBadgeSnapshot
                {
                    visible = true,
                    showCookingSlots = true,
                    fuelRatio = 0.62f,
                    slot0 = new WorldBadgeCookSlot { occupied = true, progress = 0.65f, isReady = false, isBurningWarning = false },
                    slot1 = new WorldBadgeCookSlot { occupied = true, progress = 0.25f, isReady = true, isBurningWarning = false },
                    slot2 = new WorldBadgeCookSlot { occupied = true, progress = 0.80f, isReady = true, isBurningWarning = true }
                };
                Assert.IsTrue(snap.showCookingSlots);
                Assert.IsFalse(snap.slot0.isBurningWarning);
                Assert.IsTrue(snap.slot1.isReady);
                Assert.IsTrue(snap.slot2.isBurningWarning);
            }
            finally
            {
                Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void ItemGripResolver_MapsToolsWeaponsBowsAndSpearsCorrectly()
        {
            ItemDataSO axe = ScriptableObject.CreateInstance<ItemDataSO>();
            axe.category = ItemCategory.Tool;
            axe.meshShape = ItemMeshShape.StoneAxe;

            ItemDataSO knife = ScriptableObject.CreateInstance<ItemDataSO>();
            knife.category = ItemCategory.Tool;
            knife.meshShape = ItemMeshShape.FlintKnife;

            ItemDataSO berry = ScriptableObject.CreateInstance<ItemDataSO>();
            berry.category = ItemCategory.Consumable;
            berry.isFood = true;

            ItemDataSO bow = ScriptableObject.CreateInstance<ItemDataSO>();
            bow.category = ItemCategory.Weapon;
            bow.isRangedWeapon = true;

            ItemDataSO spear = ScriptableObject.CreateInstance<ItemDataSO>();
            spear.category = ItemCategory.Weapon;
            spear.meshShape = ItemMeshShape.WoodSpear;

            ItemDataSO rod = ScriptableObject.CreateInstance<ItemDataSO>();
            rod.category = ItemCategory.Tool;
            rod.isFishingRod = true;

            try
            {
                Assert.AreEqual(ItemGripPose.Open, ItemGripResolver.Resolve(null));
                Assert.AreEqual(ItemGripPose.Grip, ItemGripResolver.Resolve(axe));
                Assert.IsFalse(ItemGripResolver.UsesLeftHandSocket(ItemGripResolver.Resolve(axe)));
                Assert.AreEqual(ItemGripPose.Grip, ItemGripResolver.Resolve(knife));
                Assert.IsFalse(ItemGripResolver.UsesPalmSocket(ItemGripResolver.Resolve(knife)));
                Assert.AreEqual(ItemGripPose.Pinch, ItemGripResolver.Resolve(berry));
                Assert.IsTrue(ItemGripResolver.UsesPalmSocket(ItemGripResolver.Resolve(berry)));
                ItemDataSO ingot = ScriptableObject.CreateInstance<ItemDataSO>();
                ingot.category = ItemCategory.Resource;
                ingot.meshShape = ItemMeshShape.GoldIngot;
                Assert.AreEqual(ItemGripPose.PalmCarry, ItemGripResolver.Resolve(ingot));
                Assert.IsTrue(ItemGripResolver.UsesPalmSocket(ItemGripResolver.Resolve(ingot)));
                Object.DestroyImmediate(ingot);
                Assert.AreEqual(ItemGripPose.BowHold, ItemGripResolver.Resolve(bow));
                Assert.IsTrue(ItemGripResolver.UsesLeftHandSocket(ItemGripResolver.Resolve(bow)));
                Assert.AreEqual(ItemGripPose.TwoHanded, ItemGripResolver.Resolve(spear));
                Assert.AreEqual(ItemGripPose.TwoHanded, ItemGripResolver.Resolve(rod));
                Assert.IsFalse(ItemGripResolver.UsesLeftHandSocket(ItemGripResolver.Resolve(spear)));
            }
            finally
            {
                Object.DestroyImmediate(axe);
                Object.DestroyImmediate(knife);
                Object.DestroyImmediate(berry);
                Object.DestroyImmediate(bow);
                Object.DestroyImmediate(spear);
                Object.DestroyImmediate(rod);
            }
        }

        [Test]
        public void CharacterMasterFbx_HasValidHumanoidAvatar_AndExpectedVariantMeshes()
        {
            const string masterPath = "Assets/_Project/Art/Meshes/Character/CHAR_Survivor_Master.fbx";
            const string fpPath = "Assets/_Project/Art/Meshes/Character/CHAR_Survivor_FPArms.fbx";
            const string prefab3pPath = "Assets/_Project/Prefabs/Character/Prefab_Survivor_3P.prefab";
            const string ctrl3pPath = "Assets/_Project/Art/Meshes/Character/EmberIsle_Survivor3P.controller";
            const string ctrlFpPath = "Assets/_Project/Art/Meshes/Character/EmberIsle_FPArms.controller";

            GameObject master = AssetDatabase.LoadAssetAtPath<GameObject>(masterPath);
            GameObject fp = AssetDatabase.LoadAssetAtPath<GameObject>(fpPath);
            GameObject prefab3p = AssetDatabase.LoadAssetAtPath<GameObject>(prefab3pPath);
            Assert.IsNotNull(master, $"Missing {masterPath}");
            Assert.IsNotNull(fp, $"Missing {fpPath}");
            Assert.IsNotNull(prefab3p, $"Missing {prefab3pPath}");

            Assert.IsFalse(System.IO.File.Exists(System.IO.Path.GetFullPath("Assets/_Project/Scripts/Editor/ProceduralCharacterMeshBuilder.cs")),
                "Obsolete ProceduralCharacterMeshBuilder.cs should be deleted.");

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

            float minCrownY = float.MaxValue;
            float maxCrownY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Transform bTr = FindDeep(master.transform, $"Body_{i}");
                Assert.IsNotNull(bTr, $"Missing Body_{i}");
                SkinnedMeshRenderer smr = bTr.GetComponent<SkinnedMeshRenderer>();
                Assert.IsNotNull(smr?.sharedMesh, $"Body_{i} missing SkinnedMeshRenderer/mesh.");
                float topY = smr.sharedMesh.bounds.max.y;
                if (topY < minCrownY) minCrownY = topY;
                if (topY > maxCrownY) maxCrownY = topY;
            }
            Assert.Less(maxCrownY - minCrownY, 0.015f, $"Body_0..3 crown Y mismatch too large: {maxCrownY - minCrownY:F4}");

            for (int i = 0; i < 8; i++) Assert.IsNotNull(FindDeep(master.transform, $"Hair_{i}"), $"Missing Hair_{i}");
            for (int i = 1; i <= 3; i++) Assert.IsNotNull(FindDeep(master.transform, $"FacialHair_{i}"), $"Missing FacialHair_{i}");
            for (int i = 1; i <= 3; i++) Assert.IsNotNull(FindDeep(master.transform, $"Accessory_{i}"), $"Missing Accessory_{i}");
            for (int i = 0; i < 3; i++) Assert.IsNotNull(FindDeep(master.transform, $"OutfitDetail_{i}"), $"Missing OutfitDetail_{i}");

            Assert.IsNotNull(FindDeep(master.transform, "RightHand_GripSocket"), "Missing RightHand_GripSocket bone on master FBX.");
            Assert.IsNotNull(FindDeep(master.transform, "LeftHand_GripSocket"), "Missing LeftHand_GripSocket bone on master FBX.");
            Assert.IsNotNull(FindDeep(master.transform, "RightHand_PalmSocket"), "Missing RightHand_PalmSocket bone on master FBX.");
            Assert.IsNotNull(FindDeep(fp.transform, "ArmsMesh"), "Missing ArmsMesh on FP Arms FBX.");
            Assert.IsNotNull(FindDeep(fp.transform, "ViewmodelHandSocket"), "Missing ViewmodelHandSocket bone on FP Arms FBX.");
            Assert.IsNotNull(FindDeep(fp.transform, "ViewmodelLeftHandSocket"), "Missing ViewmodelLeftHandSocket bone on FP Arms FBX.");
            Assert.IsNotNull(FindDeep(fp.transform, "ViewmodelPalmSocket"), "Missing ViewmodelPalmSocket bone on FP Arms FBX.");

            // Verify all 30 finger bones exist on both 3P master and FP arms rigs
            string[] sides = { "Left", "Right" };
            string[] digits = { "Thumb", "Index", "Middle", "Ring", "Little" };
            string[] segs = { "Proximal", "Intermediate", "Distal" };
            for (int s = 0; s < sides.Length; s++)
            {
                for (int d = 0; d < digits.Length; d++)
                {
                    for (int g = 0; g < segs.Length; g++)
                    {
                        string boneName = $"{sides[s]}{digits[d]}{segs[g]}";
                        Assert.IsNotNull(FindDeep(master.transform, boneName), $"Missing 3P finger bone {boneName}");
                        Assert.IsNotNull(FindDeep(fp.transform, boneName), $"Missing FP finger bone {boneName}");
                    }
                }
            }

            // Verify 14 secondary hair physics bones exist on 3P master rig
            string[] hairPrefixes = { "Hair_Back", "Hair_Left", "Hair_Right", "Hair_Bangs", "Hair_Tail" };
            int[] hairCounts = { 3, 3, 3, 2, 3 };
            for (int h = 0; h < hairPrefixes.Length; h++)
            {
                for (int k = 1; k <= hairCounts[h]; k++)
                {
                    string hBone = $"{hairPrefixes[h]}_{k:00}";
                    Assert.IsNotNull(FindDeep(master.transform, hBone), $"Missing hair physics bone {hBone}");
                }
            }

            // Verify runtime components wired onto Prefab_Survivor_3P and Animator Controllers
            HairSpringBone prefabSpring = prefab3p.GetComponent<HairSpringBone>();
            Assert.IsNotNull(prefabSpring, "HairSpringBone missing on Prefab_Survivor_3P.");
            Assert.GreaterOrEqual(prefabSpring.CapsuleColliderCount, 5, "HairSpringBone must include head/neck/torso/arm capsule colliders.");
            Assert.GreaterOrEqual(prefabSpring.SphereColliderCount, 2, "HairSpringBone must include shoulder/skull sphere colliders.");
            Assert.IsNotNull(prefab3p.GetComponent("HumanoidFootIkDriver"), "HumanoidFootIkDriver missing on Prefab_Survivor_3P.");

            // Verify corrected Lô 1 tool orientations (+Z forward blade/axe edge, -Z bowstring toward player)
            GameObject stoneAxeFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Items/PROP_StoneAxe.fbx");
            GameObject bowFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Items/PROP_HuntingBow.fbx");
            Assert.IsNotNull(stoneAxeFbx, "Missing PROP_StoneAxe.fbx");
            Assert.IsNotNull(bowFbx, "Missing PROP_HuntingBow.fbx");

            static float SubmeshCentroidZ(GameObject fbx, string matContains)
            {
                MeshFilter mf = fbx.GetComponentInChildren<MeshFilter>(true);
                MeshRenderer mr = fbx.GetComponentInChildren<MeshRenderer>(true);
                Assert.IsNotNull(mf?.sharedMesh, $"Missing mesh on {fbx.name}");
                Assert.IsNotNull(mr, $"Missing renderer on {fbx.name}");
                Vector3[] verts = mf.sharedMesh.vertices;
                for (int sm = 0; sm < mr.sharedMaterials.Length && sm < mf.sharedMesh.subMeshCount; sm++)
                {
                    if (mr.sharedMaterials[sm] != null && mr.sharedMaterials[sm].name.Contains(matContains))
                    {
                        int[] tris = mf.sharedMesh.GetTriangles(sm);
                        double sumZ = 0;
                        for (int i = 0; i < tris.Length; i++) sumZ += verts[tris[i]].z;
                        return (float)(sumZ / System.Math.Max(1, tris.Length));
                    }
                }
                Assert.Fail($"Submesh containing '{matContains}' not found in {fbx.name}");
                return 0f;
            }

            float axeBladeZ = SubmeshCentroidZ(stoneAxeFbx, "StoneFlint");
            float bowStringZ = SubmeshCentroidZ(bowFbx, "PaperParchment");
            Assert.Greater(axeBladeZ, 0.02f, $"PROP_StoneAxe blade must face forward (+Z), got centroid Z={axeBladeZ:F4}");
            Assert.Less(bowStringZ, -0.05f, $"PROP_HuntingBow string must face player (-Z), got centroid Z={bowStringZ:F4}");

            AnimatorController ctrl3p = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrl3pPath);
            Assert.IsNotNull(ctrl3p, $"Missing {ctrl3pPath}");
            Assert.IsTrue(ctrl3p.layers[0].iKPass, "EmberIsle_Survivor3P Base Layer must have iKPass enabled.");
            Assert.AreEqual(4, ctrl3p.layers.Length, "EmberIsle_Survivor3P must have Base + RightHandGrip + LeftHandGrip + UpperBodyAttack layers.");

            ChildAnimatorState[] baseStates = ctrl3p.layers[0].stateMachine.states;
            bool has2DStanding = false, hasCrouch = false, hasJump = false, hasFall = false, hasLand = false;
            for (int i = 0; i < baseStates.Length; i++)
            {
                string sn = baseStates[i].state.name;
                if (sn == "StandingLocomotion" && baseStates[i].state.motion is BlendTree bt && bt.blendType == BlendTreeType.FreeformDirectional2D) has2DStanding = true;
                if (sn == "CrouchLocomotion") hasCrouch = true;
                if (sn == "Jump") hasJump = true;
                if (sn == "Fall") hasFall = true;
                if (sn == "Land" && baseStates[i].state.motion is AnimationClip) hasLand = true;
            }
            Assert.IsTrue(has2DStanding, "StandingLocomotion must use a 2D Freeform Directional BlendTree.");
            Assert.IsTrue(hasCrouch && hasJump && hasFall && hasLand, "EmberIsle_Survivor3P must contain CrouchLocomotion, Jump, Fall, and Land states.");

            bool hasAttackSwing = false;
            ChildAnimatorState[] atkStates = ctrl3p.layers[3].stateMachine.states;
            for (int i = 0; i < atkStates.Length; i++)
            {
                if (atkStates[i].state.name == "AttackSwing" && atkStates[i].state.motion is AnimationClip) hasAttackSwing = true;
            }
            Assert.IsTrue(hasAttackSwing, "UpperBodyAttack layer must contain AttackSwing state with AnimationClip.");
            Assert.AreEqual(0f, ctrl3p.layers[3].defaultWeight, 0.0001f, "UpperBodyAttack layer defaultWeight must be 0 so locomotion spine stays unlocked.");

            // Verify Land -> StandingLocomotion supports instant movement interrupt (zero hitch)
            bool hasInterruptibleLandToLoco = false;
            for (int i = 0; i < baseStates.Length; i++)
            {
                if (baseStates[i].state.name != "Land") continue;
                AnimatorStateTransition[] trs = baseStates[i].state.transitions;
                for (int t = 0; t < trs.Length; t++)
                {
                    if (trs[t].destinationState != null && trs[t].destinationState.name == "StandingLocomotion" && !trs[t].hasExitTime)
                    {
                        hasInterruptibleLandToLoco = true;
                        break;
                    }
                }
            }
            Assert.IsTrue(hasInterruptibleLandToLoco, "Land -> StandingLocomotion must include a non-exit-time interrupt transition.");

            GameFeelConfigSO feelCfg = AssetDatabase.LoadAssetAtPath<GameFeelConfigSO>("Assets/_Project/Config/GameFeelConfig.asset");
            Assert.IsNotNull(feelCfg, "Missing GameFeelConfig.asset");
            Assert.AreEqual(0.12f, feelCfg.coyoteTime, 0.001f, "Expected coyoteTime = 0.12s.");
            Assert.AreEqual(0.12f, feelCfg.jumpBufferTime, 0.001f, "Expected jumpBufferTime = 0.12s.");
            Assert.AreEqual(0.12f, feelCfg.accelDuration, 0.001f, "Expected accelDuration = 0.12s.");
            Assert.AreEqual(0.10f, feelCfg.decelDuration, 0.001f, "Expected decelDuration = 0.10s.");

            var distinct3pClips = new System.Collections.Generic.HashSet<AnimationClip>();
            ChildAnimatorState[] gripStates3p = ctrl3p.layers[1].stateMachine.states;
            Assert.AreEqual(5, gripStates3p.Length, "EmberIsle_Survivor3P RightHandGrip must have 5 states.");
            for (int i = 0; i < gripStates3p.Length; i++)
            {
                AnimationClip clip = gripStates3p[i].state.motion as AnimationClip;
                Assert.IsNotNull(clip, $"3P state {gripStates3p[i].state.name} has null AnimationClip.");
                distinct3pClips.Add(clip);
            }
            Assert.AreEqual(5, distinct3pClips.Count, "EmberIsle_Survivor3P RightHandGrip states must use 5 distinct AnimationClips.");

            AnimatorController ctrlFp = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlFpPath);
            Assert.IsNotNull(ctrlFp, $"Missing {ctrlFpPath}");
            ChildAnimatorState[] fpStates = ctrlFp.layers[0].stateMachine.states;
            Assert.AreEqual(5, fpStates.Length, "EmberIsle_FPArms must have 5 GripPose states.");
            var distinctFpClips = new System.Collections.Generic.HashSet<AnimationClip>();
            for (int i = 0; i < fpStates.Length; i++)
            {
                AnimationClip clip = fpStates[i].state.motion as AnimationClip;
                Assert.IsNotNull(clip, $"FP state {fpStates[i].state.name} has null AnimationClip.");
                distinctFpClips.Add(clip);
            }
            Assert.AreEqual(5, distinctFpClips.Count, "EmberIsle_FPArms states must use 5 distinct AnimationClips.");

            // v19 Torch lighting, VFX & Fire-Repels-Stalkers invariant assertions
            ItemDataSO torchItem = AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_Torch.asset");
            Assert.IsNotNull(torchItem, "Missing Item_Torch.asset");
            Assert.IsTrue(torchItem.repelsShadowStalkers, "Item_Torch must repel ShadowStalkers.");
            Assert.AreEqual(12f, torchItem.warmthAura, 0.01f, "Item_Torch warmthAura invariant changed.");

            GameObject vmTorch = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Items_Viewmodel/Viewmodel_Torch.prefab");
            GameObject wTorch = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Items_World/World_Torch.prefab");
            Assert.IsNotNull(vmTorch, "Missing Viewmodel_Torch.prefab");
            Assert.IsNotNull(wTorch, "Missing World_Torch.prefab");
            Assert.IsNotNull(FindDeep(vmTorch.transform, "TorchCoreVfx"), "Viewmodel_Torch missing TorchCoreVfx.");
            Assert.IsNotNull(FindDeep(vmTorch.transform, "TorchFlameVfx"), "Viewmodel_Torch missing TorchFlameVfx.");
            Assert.IsNotNull(FindDeep(vmTorch.transform, "TorchSparksVfx"), "Viewmodel_Torch missing TorchSparksVfx.");
            Assert.IsNotNull(FindDeep(vmTorch.transform, "TorchSmokeVfx"), "Viewmodel_Torch missing TorchSmokeVfx.");

            Light worldTorchLight = wTorch.GetComponentInChildren<Light>(true);
            Assert.IsNotNull(worldTorchLight, "World_Torch must carry a PointLight.");
            Assert.AreEqual(LightShadows.None, worldTorchLight.shadows, "World_Torch must disable shadows to avoid URP shadow atlas exhaustion.");
            Assert.IsNotNull(wTorch.GetComponent("TorchLightFlicker"), "World_Torch missing TorchLightFlicker.");
        }
    }
}
