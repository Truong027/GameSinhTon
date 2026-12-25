using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Editor
{
    /// <summary>
    /// Configures Blender FBX imports (3P Humanoid character, 5-finger FP arms, Batch 1 props),
    /// remaps Mat_PBR_* material slots, builds AnimatorControllers, and collects variant hierarchies.
    /// </summary>
    public static class EmberIsleAssetImporter
    {
        public const string MasterCharFbxPath = "Assets/_Project/Art/Meshes/Character/CHAR_Survivor_Master.fbx";
        public const string FpArmsFbxPath = "Assets/_Project/Art/Meshes/Character/CHAR_Survivor_FPArms.fbx";
        public const string KimodoAnimFolder = "Assets/_Project/Art/Animations/Kimodo";
        public const string PropsFolder = "Assets/_Project/Art/Meshes/Items";
        public const string BuildPiecesFolder = "Assets/_Project/Art/Meshes/BuildPieces";
        public const string NodesFolder = "Assets/_Project/Art/Meshes/Nodes";
        public const string BoatsFolder = "Assets/_Project/Art/Meshes/Boats";
        public const string Survivor3PControllerPath = "Assets/_Project/Art/Meshes/Character/EmberIsle_Survivor3P.controller";
        public const string FpArmsControllerPath = "Assets/_Project/Art/Meshes/Character/EmberIsle_FPArms.controller";
        public const string RightHandMaskPath = "Assets/_Project/Art/Meshes/Character/Mask_Survivor_RightHand.mask";
        public const string LeftHandMaskPath = "Assets/_Project/Art/Meshes/Character/Mask_Survivor_LeftHand.mask";
        public const string UpperBodyAttackMaskPath = "Assets/_Project/Art/Meshes/Character/Mask_Survivor_UpperBody.mask";

        private static readonly string[] RequiredMasterBones =
        {
            "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head",
            "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
            "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
            "LeftUpperLeg", "LeftLowerLeg", "LeftFoot",
            "RightUpperLeg", "RightLowerLeg", "RightFoot"
        };

        public const string MusicFolder = "Assets/_Project/Art/Audio/Music";

        public static void ConfigureMusicImporters()
        {
            if (!AssetDatabase.IsValidFolder(MusicFolder)) return;
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { MusicFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.forceToMono) { importer.forceToMono = false; changed = true; }
                if (!importer.loadInBackground) { importer.loadInBackground = true; changed = true; }

                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                if (s.loadType != AudioClipLoadType.Streaming ||
                    s.compressionFormat != AudioCompressionFormat.Vorbis ||
                    Mathf.Abs(s.quality - 0.72f) > 0.02f ||
                    s.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate)
                {
                    s.loadType = AudioClipLoadType.Streaming;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.72f;
                    s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                    importer.defaultSampleSettings = s;
                    changed = true;
                }

                if (changed) importer.SaveAndReimport();
            }
        }

        public static void ConfigureCharacterImporters(
            Dictionary<PbrMatId, Material> pbrMats,
            out GameObject masterFbx,
            out GameObject fpFbx)
        {
            masterFbx = ConfigureMasterCharacterFbx(pbrMats);
            fpFbx = ConfigureFpArmsFbx(pbrMats);
        }

        private static GameObject ConfigureMasterCharacterFbx(Dictionary<PbrMatId, Material> pbrMats)
        {
            var importer = AssetImporter.GetAtPath(MasterCharFbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[EmberIsleAssetImporter] Missing master character FBX at '{MasterCharFbxPath}'.");
                return null;
            }

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                changed = true;
            }
            if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }
            if (!Mathf.Approximately(importer.globalScale, 1f))
            {
                importer.globalScale = 1f;
                changed = true;
            }
            if (importer.importCameras)
            {
                importer.importCameras = false;
                changed = true;
            }
            if (importer.importLights)
            {
                importer.importLights = false;
                changed = true;
            }
            if (importer.importNormals != ModelImporterNormals.Import)
            {
                importer.importNormals = ModelImporterNormals.Import;
                changed = true;
            }
            if (importer.importTangents != ModelImporterTangents.CalculateMikk)
            {
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                changed = true;
            }
            if (importer.isReadable)
            {
                importer.isReadable = false;
                changed = true;
            }
            if (importer.optimizeGameObjects)
            {
                importer.optimizeGameObjects = false;
                changed = true;
            }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                changed = true;
            }
            if (importer.materialLocation != ModelImporterMaterialLocation.InPrefab)
            {
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                changed = true;
            }

            if (RemapPbrMaterials(importer, pbrMats)) changed = true;

            var loopClips = new HashSet<string>(StringComparer.Ordinal)
            {
                "Anim_Idle", "Anim_Walk", "Anim_Sprint",
                "Anim_WalkBack", "Anim_StrafeLeft", "Anim_StrafeRight",
                "Anim_Fall", "Anim_CrouchIdle", "Anim_CrouchWalk",
                "Anim_SitIdle", "Anim_FishWait",
                "3P_Grip_Open", "3P_Grip_Grip", "3P_Grip_Pinch", "3P_Grip_BowHold", "3P_Grip_TwoHanded"
            };
            if (ConfigureLoopClips(importer, loopClips)) changed = true;

            if (changed)
            {
                importer.SaveAndReimport();
            }

            GameObject masterFbx = AssetDatabase.LoadAssetAtPath<GameObject>(MasterCharFbxPath);
            Avatar avatar = LoadHumanoidAvatar(MasterCharFbxPath);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                if (TryAssignExplicitHumanDescription(importer, masterFbx))
                {
                    importer.SaveAndReimport();
                    masterFbx = AssetDatabase.LoadAssetAtPath<GameObject>(MasterCharFbxPath);
                    avatar = LoadHumanoidAvatar(MasterCharFbxPath);
                }
            }

            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError($"[EmberIsleAssetImporter] Master character Avatar invalid or non-humanoid at '{MasterCharFbxPath}'.");
            }
            else
            {
                Debug.Log($"[EmberIsleAssetImporter] Configured CHAR_Survivor_Master Humanoid Avatar (valid={avatar.isValid}, human={avatar.isHuman}).");
            }

            return masterFbx;
        }

        private static Avatar LoadHumanoidAvatar(string fbxPath)
        {
            UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < subs.Length; i++)
            {
                if (subs[i] is Avatar av) return av;
            }
            return null;
        }

        private static bool TryAssignExplicitHumanDescription(ModelImporter importer, GameObject masterFbx)
        {
            if (importer == null || masterFbx == null) return false;

            var allTransforms = masterFbx.GetComponentsInChildren<Transform>(true);
            var nameLookup = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform t = allTransforms[i];
                if (t == null || string.IsNullOrEmpty(t.name)) continue;
                if (!nameLookup.ContainsKey(t.name)) nameLookup[t.name] = t;
            }

            var humanBones = new List<HumanBone>(32);
            string[] traitNames = HumanTrait.BoneName;
            for (int i = 0; i < traitNames.Length; i++)
            {
                string traitName = traitNames[i];
                string compact = traitName.Replace(" ", string.Empty);
                if (nameLookup.ContainsKey(compact))
                {
                    humanBones.Add(new HumanBone
                    {
                        humanName = traitName,
                        boneName = nameLookup[compact].name,
                        limit = new HumanLimit { useDefaultValues = true }
                    });
                }
            }

            if (humanBones.Count < RequiredMasterBones.Length) return false;

            HumanDescription desc = importer.humanDescription;
            if (desc.skeleton == null || desc.skeleton.Length == 0)
            {
                var skel = new List<SkeletonBone>(allTransforms.Length);
                for (int i = 0; i < allTransforms.Length; i++)
                {
                    Transform t = allTransforms[i];
                    skel.Add(new SkeletonBone
                    {
                        name = t.name,
                        position = t.localPosition,
                        rotation = t.localRotation,
                        scale = t.localScale
                    });
                }
                desc.skeleton = skel.ToArray();
            }

            desc.human = humanBones.ToArray();
            desc.upperArmTwist = 0.5f;
            desc.lowerArmTwist = 0.5f;
            desc.upperLegTwist = 0.5f;
            desc.lowerLegTwist = 0.5f;
            desc.armStretch = 0.05f;
            desc.legStretch = 0.05f;
            desc.feetSpacing = 0f;
            desc.hasTranslationDoF = false;
            importer.humanDescription = desc;
            return true;
        }

        private static GameObject ConfigureFpArmsFbx(Dictionary<PbrMatId, Material> pbrMats)
        {
            var importer = AssetImporter.GetAtPath(FpArmsFbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[EmberIsleAssetImporter] Missing FP arms FBX at '{FpArmsFbxPath}'.");
                return null;
            }

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                changed = true;
            }
            if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }
            if (!Mathf.Approximately(importer.globalScale, 1f))
            {
                importer.globalScale = 1f;
                changed = true;
            }
            if (importer.importCameras)
            {
                importer.importCameras = false;
                changed = true;
            }
            if (importer.importLights)
            {
                importer.importLights = false;
                changed = true;
            }
            if (importer.importNormals != ModelImporterNormals.Import)
            {
                importer.importNormals = ModelImporterNormals.Import;
                changed = true;
            }
            if (importer.importTangents != ModelImporterTangents.CalculateMikk)
            {
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                changed = true;
            }
            if (importer.optimizeGameObjects)
            {
                importer.optimizeGameObjects = false;
                changed = true;
            }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                changed = true;
            }
            if (importer.materialLocation != ModelImporterMaterialLocation.InPrefab)
            {
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                changed = true;
            }

            if (RemapPbrMaterials(importer, pbrMats)) changed = true;

            var loopClips = new HashSet<string>(StringComparer.Ordinal)
            {
                "FP_Grip_Open", "FP_Grip_Grip", "FP_Grip_Pinch", "FP_Grip_BowHold", "FP_Grip_TwoHanded"
            };
            if (ConfigureLoopClips(importer, loopClips)) changed = true;

            if (changed)
            {
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(FpArmsFbxPath);
        }

        public static Dictionary<string, AnimationClip> ConfigureKimodoAnimationImporters(Avatar masterAvatar)
        {
            var result = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            if (!AssetDatabase.IsValidFolder(KimodoAnimFolder)) return result;

            string[] csGuids = AssetDatabase.FindAssets("KimodoHumanoidImporter");
            if (csGuids.Length > 0)
            {
                Debug.LogWarning("[EmberIsleAssetImporter] Detected standalone KimodoHumanoidImporter script(s) — isolate or remove to avoid conflicts with EmberIsleAssetImporter.");
            }

            string fullKimodoDir = System.IO.Path.GetFullPath(KimodoAnimFolder);
            if (!System.IO.Directory.Exists(fullKimodoDir)) return result;

            string[] fullPaths = System.IO.Directory.GetFiles(fullKimodoDir, "*.fbx");
            Array.Sort(fullPaths, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < fullPaths.Length; i++)
            {
                string fileName = System.IO.Path.GetFileName(fullPaths[i]);
                string path = $"{KimodoAnimFolder}/{fileName}";
                string fileStem = System.IO.Path.GetFileNameWithoutExtension(fullPaths[i]);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                bool changed = ApplyKimodoImporterSettings(importer, masterAvatar, fileStem);
                if (changed)
                {
                    importer.SaveAndReimport();
                    // Re-read after preserveHierarchy/avatar reimport so defaultClipAnimations is populated & locked In-Place
                    if (ApplyKimodoImporterSettings(importer, masterAvatar, fileStem))
                    {
                        importer.SaveAndReimport();
                    }
                }

                Dictionary<string, AnimationClip> fileClips = LoadClipsByName(path);
                foreach (var kv in fileClips)
                {
                    if (!result.ContainsKey(kv.Key)) result[kv.Key] = kv.Value;
                    if (!result.ContainsKey(fileStem)) result[fileStem] = kv.Value;
                }
            }
            return result;
        }

        internal static bool ApplyKimodoImporterSettings(ModelImporter importer, Avatar masterAvatar, string clipNameFallback = null)
        {
            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                changed = true;
            }
            if (masterAvatar != null)
            {
                if (importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    changed = true;
                }
                if (importer.sourceAvatar != masterAvatar)
                {
                    importer.sourceAvatar = masterAvatar;
                    changed = true;
                }
            }
            if (!importer.importAnimation) { importer.importAnimation = true; changed = true; }
            if (!importer.preserveHierarchy) { importer.preserveHierarchy = true; changed = true; }
            if (importer.importBlendShapes) { importer.importBlendShapes = false; changed = true; }
            if (importer.importCameras) { importer.importCameras = false; changed = true; }
            if (importer.importLights) { importer.importLights = false; changed = true; }

            ModelImporterClipAnimation[] existingClips = importer.clipAnimations;
            bool hadCustomClips = existingClips != null && existingClips.Length > 0;
            ModelImporterClipAnimation[] clips = hadCustomClips ? existingClips : importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                bool clipChanged = !hadCustomClips;
                for (int c = 0; c < clips.Length; c++)
                {
                    if (clips.Length == 1 && !string.IsNullOrEmpty(clipNameFallback) && clips[c].name != clipNameFallback)
                    {
                        clips[c].name = clipNameFallback;
                        clipChanged = true;
                    }

                    string n = !string.IsNullOrEmpty(clips[c].name) ? clips[c].name : (clipNameFallback ?? string.Empty);
                    bool shouldLoop = n.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      n.IndexOf("Walk", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      n.IndexOf("Sprint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      n.IndexOf("Strafe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      n.IndexOf("Fall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      n.IndexOf("Sit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      n.IndexOf("Wait", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      n.IndexOf("Bite", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (clips[c].loopTime != shouldLoop) { clips[c].loopTime = shouldLoop; clipChanged = true; }
                    if (!clips[c].lockRootPositionXZ) { clips[c].lockRootPositionXZ = true; clipChanged = true; }
                    if (clips[c].keepOriginalPositionXZ) { clips[c].keepOriginalPositionXZ = false; clipChanged = true; }
                    if (!clips[c].lockRootRotation) { clips[c].lockRootRotation = true; clipChanged = true; }
                    if (!clips[c].keepOriginalOrientation) { clips[c].keepOriginalOrientation = true; clipChanged = true; }
                    if (clips[c].lockRootHeightY) { clips[c].lockRootHeightY = false; clipChanged = true; }
                    if (!clips[c].keepOriginalPositionY) { clips[c].keepOriginalPositionY = true; clipChanged = true; }
                }
                if (clipChanged)
                {
                    importer.clipAnimations = clips;
                    changed = true;
                }
            }
            return changed;
        }

        public static void BuildOrUpdateAnimatorControllers(
            GameObject masterFbx,
            GameObject fpFbx,
            out RuntimeAnimatorController survivor3PCtrl,
            out RuntimeAnimatorController fpArmsCtrl)
        {
            Avatar masterAvatar = null;
            if (masterFbx != null)
            {
                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(MasterCharFbxPath);
                for (int i = 0; i < assets.Length; i++)
                {
                    if (assets[i] is Avatar av) { masterAvatar = av; break; }
                }
            }
            Dictionary<string, AnimationClip> kimodoOverrides = ConfigureKimodoAnimationImporters(masterAvatar);
            survivor3PCtrl = BuildSurvivor3PController(masterFbx != null ? MasterCharFbxPath : null, kimodoOverrides);
            fpArmsCtrl = BuildFpArmsController(fpFbx != null ? FpArmsFbxPath : null);
        }

        private static RuntimeAnimatorController BuildSurvivor3PController(string fbxPath, Dictionary<string, AnimationClip> kimodoOverrides = null)
        {
            if (string.IsNullOrEmpty(fbxPath)) return null;

            Dictionary<string, AnimationClip> clips = LoadClipsByName(fbxPath);
            if (kimodoOverrides != null && kimodoOverrides.Count > 0)
            {
                foreach (var kv in kimodoOverrides)
                {
                    if (kv.Value != null) clips[kv.Key] = kv.Value;
                }
                Debug.Log($"[EmberIsleAssetImporter] Merged {kimodoOverrides.Count} external Kimodo-SOMA-RP animation override(s).");
            }
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Survivor3PControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(Survivor3PControllerPath);
            }

            AvatarMask rightMask = BuildHandAvatarMask(RightHandMaskPath, isRight: true);
            AvatarMask leftMask = BuildHandAvatarMask(LeftHandMaskPath, isRight: false);
            AvatarMask upperMask = BuildUpperBodyAvatarMask(UpperBodyAttackMaskPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(Survivor3PControllerPath);
            ctrl.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
            ctrl.AddParameter(new AnimatorControllerParameter
            {
                name = "IsGrounded",
                type = AnimatorControllerParameterType.Bool,
                defaultBool = true
            });
            ctrl.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("VerticalVel", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("RightGripPose", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("LeftGripPose", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("IsSitting", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Gather", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Chop", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Mine", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("AttackMelee", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("BowDraw", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("FishCast", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("IsFishingWait", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsFishingBiting", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("FishReel", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState locoState = ctrl.CreateBlendTreeInController("StandingLocomotion", out BlendTree tree, 0);
            locoState.name = "StandingLocomotion";
            sm.defaultState = locoState;

            tree.name = "StandingLocomotion2D";
            tree.blendType = BlendTreeType.FreeformDirectional2D;
            tree.blendParameter = "MoveX";
            tree.blendParameterY = "MoveZ";
            tree.useAutomaticThresholds = false;

            AnimationClip idle = FindClip(clips, "Anim_Idle");
            AnimationClip walk = FindClip(clips, "Anim_Walk") ?? idle;
            AnimationClip sprint = FindClip(clips, "Anim_Sprint") ?? walk;
            AnimationClip walkBack = FindClip(clips, "Anim_WalkBack") ?? walk;
            AnimationClip strafeLeft = FindClip(clips, "Anim_StrafeLeft") ?? walk;
            AnimationClip strafeRight = FindClip(clips, "Anim_StrafeRight") ?? walk;
            AnimationClip jump = FindClip(clips, "Anim_Jump") ?? idle;
            AnimationClip fall = FindClip(clips, "Anim_Fall") ?? jump;
            AnimationClip crouchIdle = FindClip(clips, "Anim_CrouchIdle") ?? idle;
            AnimationClip crouchWalk = FindClip(clips, "Anim_CrouchWalk") ?? crouchIdle;
            AnimationClip attackSwing = FindClip(clips, "Anim_AttackSwing") ?? idle;
            AnimationClip land = FindClip(clips, "Anim_Land") ?? idle;
            AnimationClip sitIdle = FindClip(clips, "Anim_SitIdle") ?? crouchIdle;
            AnimationClip gatherPickup = FindClip(clips, "Anim_GatherPickup") ?? crouchIdle;
            AnimationClip chopTree = FindClip(clips, "Anim_ChopTree") ?? attackSwing;
            AnimationClip mineOre = FindClip(clips, "Anim_MineOre") ?? attackSwing;
            AnimationClip attackMelee = FindClip(clips, "Anim_AttackMelee") ?? attackSwing;
            AnimationClip bowDraw = FindClip(clips, "Anim_BowDraw") ?? attackSwing;
            AnimationClip fishCast = FindClip(clips, "Anim_FishCast") ?? attackSwing;
            AnimationClip fishWait = FindClip(clips, "Anim_FishIdleWait") ?? FindClip(clips, "Anim_FishWait") ?? idle;
            AnimationClip fishPullBite = FindClip(clips, "Anim_FishPullBite") ?? FindClip(clips, "Anim_FishReel") ?? attackSwing;
            AnimationClip fishReel = FindClip(clips, "Anim_FishReel") ?? fishPullBite;

            if (idle != null) tree.AddChild(idle, new Vector2(0f, 0f));
            if (walk != null) tree.AddChild(walk, new Vector2(0f, 1.0f));
            if (sprint != null) tree.AddChild(sprint, new Vector2(0f, 1.60f));
            if (walkBack != null) tree.AddChild(walkBack, new Vector2(0f, -0.85f));
            if (strafeLeft != null) tree.AddChild(strafeLeft, new Vector2(-0.85f, 0f));
            if (strafeRight != null) tree.AddChild(strafeRight, new Vector2(0.85f, 0f));

            // Crouch 1D BlendTree
            AnimatorState crouchState = ctrl.CreateBlendTreeInController("CrouchLocomotion", out BlendTree crouchTree, 0);
            crouchState.name = "CrouchLocomotion";
            crouchTree.name = "CrouchLocomotion1D";
            crouchTree.blendType = BlendTreeType.Simple1D;
            crouchTree.blendParameter = "MoveSpeed";
            crouchTree.useAutomaticThresholds = false;
            if (crouchIdle != null) crouchTree.AddChild(crouchIdle, 0f);
            if (crouchWalk != null) crouchTree.AddChild(crouchWalk, 0.6f);

            AnimatorState jumpState = sm.AddState("Jump");
            jumpState.motion = jump;
            AnimatorState fallState = sm.AddState("Fall");
            fallState.motion = fall;
            AnimatorState landState = sm.AddState("Land");
            landState.motion = land;
            AnimatorState sitState = sm.AddState("SitIdle");
            sitState.motion = sitIdle;
            AnimatorState gatherState = sm.AddState("GatherPickup");
            gatherState.motion = gatherPickup;

            AddBoolTransition(locoState, crouchState, "IsCrouching", true, 0.16f);
            AddBoolTransition(crouchState, locoState, "IsCrouching", false, 0.16f);

            AddBoolTransition(locoState, sitState, "IsSitting", true, 0.22f);
            AddBoolTransition(crouchState, sitState, "IsSitting", true, 0.20f);
            AnimatorStateTransition sitToLoco = sitState.AddTransition(locoState);
            sitToLoco.hasExitTime = false;
            sitToLoco.duration = 0.18f;
            sitToLoco.interruptionSource = TransitionInterruptionSource.Source;
            sitToLoco.AddCondition(AnimatorConditionMode.IfNot, 0, "IsSitting");
            AnimatorStateTransition sitToJump = sitState.AddTransition(jumpState);
            sitToJump.hasExitTime = false;
            sitToJump.duration = 0.10f;
            sitToJump.interruptionSource = TransitionInterruptionSource.Source;
            sitToJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            sitToJump.AddCondition(AnimatorConditionMode.Greater, 0.5f, "VerticalVel");

            AnimatorStateTransition locoToGather = locoState.AddTransition(gatherState);
            locoToGather.hasExitTime = false;
            locoToGather.duration = 0.10f;
            locoToGather.AddCondition(AnimatorConditionMode.If, 0, "Gather");
            AnimatorStateTransition crouchToGather = crouchState.AddTransition(gatherState);
            crouchToGather.hasExitTime = false;
            crouchToGather.duration = 0.10f;
            crouchToGather.AddCondition(AnimatorConditionMode.If, 0, "Gather");
            AnimatorStateTransition gatherToLoco = gatherState.AddTransition(locoState);
            gatherToLoco.hasExitTime = true;
            gatherToLoco.exitTime = 0.88f;
            gatherToLoco.duration = 0.14f;
            AnimatorStateTransition gatherToMoveFast = gatherState.AddTransition(locoState);
            gatherToMoveFast.hasExitTime = false;
            gatherToMoveFast.duration = 0.12f;
            gatherToMoveFast.AddCondition(AnimatorConditionMode.Greater, 0.35f, "MoveSpeed");

            AnimatorStateTransition toJump = locoState.AddTransition(jumpState);
            toJump.hasExitTime = false;
            toJump.duration = 0.10f;
            toJump.interruptionSource = TransitionInterruptionSource.Source;
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            toJump.AddCondition(AnimatorConditionMode.Greater, 0.5f, "VerticalVel");

            AnimatorStateTransition crouchToJump = crouchState.AddTransition(jumpState);
            crouchToJump.hasExitTime = false;
            crouchToJump.duration = 0.10f;
            crouchToJump.interruptionSource = TransitionInterruptionSource.Source;
            crouchToJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            crouchToJump.AddCondition(AnimatorConditionMode.Greater, 0.5f, "VerticalVel");

            AnimatorStateTransition locoToFall = locoState.AddTransition(fallState);
            locoToFall.hasExitTime = false;
            locoToFall.duration = 0.15f;
            locoToFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            locoToFall.AddCondition(AnimatorConditionMode.Less, 0.5f, "VerticalVel");

            AnimatorStateTransition crouchToFall = crouchState.AddTransition(fallState);
            crouchToFall.hasExitTime = false;
            crouchToFall.duration = 0.15f;
            crouchToFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            crouchToFall.AddCondition(AnimatorConditionMode.Less, 0.5f, "VerticalVel");

            AnimatorStateTransition jumpToFall = jumpState.AddTransition(fallState);
            jumpToFall.hasExitTime = true;
            jumpToFall.exitTime = 0.78f;
            jumpToFall.duration = 0.14f;

            AnimatorStateTransition jumpToFallFast = jumpState.AddTransition(fallState);
            jumpToFallFast.hasExitTime = false;
            jumpToFallFast.duration = 0.14f;
            jumpToFallFast.AddCondition(AnimatorConditionMode.Less, -0.8f, "VerticalVel");

            AnimatorStateTransition jumpToLand = jumpState.AddTransition(landState);
            jumpToLand.hasExitTime = false;
            jumpToLand.duration = 0.10f;
            jumpToLand.interruptionSource = TransitionInterruptionSource.None;
            jumpToLand.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

            AnimatorStateTransition fallToLand = fallState.AddTransition(landState);
            fallToLand.hasExitTime = false;
            fallToLand.duration = 0.10f;
            fallToLand.interruptionSource = TransitionInterruptionSource.None;
            fallToLand.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

            AnimatorStateTransition landToLoco = landState.AddTransition(locoState);
            landToLoco.hasExitTime = true;
            landToLoco.exitTime = 0.82f;
            landToLoco.duration = 0.16f;

            AnimatorStateTransition landToMoveFast = landState.AddTransition(locoState);
            landToMoveFast.hasExitTime = false;
            landToMoveFast.duration = 0.12f;
            landToMoveFast.interruptionSource = TransitionInterruptionSource.None;
            landToMoveFast.AddCondition(AnimatorConditionMode.Greater, 0.15f, "MoveSpeed");

            AnimatorStateTransition landToCrouch = landState.AddTransition(crouchState);
            landToCrouch.hasExitTime = false;
            landToCrouch.duration = 0.14f;
            landToCrouch.interruptionSource = TransitionInterruptionSource.Source;
            landToCrouch.AddCondition(AnimatorConditionMode.If, 0, "IsCrouching");

            AnimatorStateTransition landToJump = landState.AddTransition(jumpState);
            landToJump.hasExitTime = false;
            landToJump.duration = 0.08f;
            landToJump.interruptionSource = TransitionInterruptionSource.Source;
            landToJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            landToJump.AddCondition(AnimatorConditionMode.Greater, 0.5f, "VerticalVel");

            ctrl.AddLayer("RightHandGrip");
            ctrl.AddLayer("LeftHandGrip");
            ctrl.AddLayer("UpperBodyAttack");

            AnimatorControllerLayer[] layers = ctrl.layers;
            layers[0].iKPass = true;

            layers[1].avatarMask = rightMask;
            layers[1].defaultWeight = 0f;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[1].iKPass = false;

            layers[2].avatarMask = leftMask;
            layers[2].defaultWeight = 0f;
            layers[2].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[2].iKPass = false;

            layers[3].avatarMask = upperMask;
            layers[3].defaultWeight = 0f;
            layers[3].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[3].iKPass = false;

            ctrl.layers = layers;

            PopulateGripLayer(ctrl.layers[1].stateMachine, clips, "3P_Grip_", "RightGripPose", idle);
            PopulateGripLayer(ctrl.layers[2].stateMachine, clips, "3P_Grip_", "LeftGripPose", idle);

            AnimatorStateMachine atkSm = ctrl.layers[3].stateMachine;
            AnimatorState emptyAtk = atkSm.AddState("Empty");
            AnimatorState swingAtk = atkSm.AddState("AttackSwing");
            swingAtk.motion = attackSwing;
            atkSm.defaultState = emptyAtk;

            AnimatorStateTransition enterAtk = atkSm.AddAnyStateTransition(swingAtk);
            enterAtk.hasExitTime = false;
            enterAtk.duration = 0.08f;
            enterAtk.canTransitionToSelf = false;
            enterAtk.AddCondition(AnimatorConditionMode.If, 0, "Attack");

            AnimatorStateTransition exitAtk = swingAtk.AddTransition(emptyAtk);
            exitAtk.hasExitTime = true;
            exitAtk.exitTime = 0.95f;
            exitAtk.duration = 0.12f;

            AddUpperOneShot(atkSm, emptyAtk, "ChopTree", chopTree, "Chop");
            AddUpperOneShot(atkSm, emptyAtk, "MineOre", mineOre, "Mine");
            AddUpperOneShot(atkSm, emptyAtk, "AttackMelee", attackMelee, "AttackMelee", 0.92f, 0.07f, 0.12f);
            AddUpperOneShot(atkSm, emptyAtk, "BowDraw", bowDraw, "BowDraw", 0.94f);
            AddUpperOneShot(atkSm, emptyAtk, "FishReel", fishReel, "FishReel");

            AnimatorState fishCastState = atkSm.AddState("FishCast");
            fishCastState.motion = fishCast;
            AnimatorState fishWaitState = atkSm.AddState("FishWait");
            fishWaitState.motion = fishWait;
            AnimatorState fishBiteState = atkSm.AddState("FishBite");
            fishBiteState.motion = fishPullBite;

            AnimatorStateTransition enterCast = atkSm.AddAnyStateTransition(fishCastState);
            enterCast.hasExitTime = false;
            enterCast.duration = 0.08f;
            enterCast.canTransitionToSelf = false;
            enterCast.AddCondition(AnimatorConditionMode.If, 0, "FishCast");

            AnimatorStateTransition castToWait = fishCastState.AddTransition(fishWaitState);
            castToWait.hasExitTime = true;
            castToWait.exitTime = 0.88f;
            castToWait.duration = 0.14f;
            castToWait.AddCondition(AnimatorConditionMode.If, 0, "IsFishingWait");

            AnimatorStateTransition castToEmpty = fishCastState.AddTransition(emptyAtk);
            castToEmpty.hasExitTime = true;
            castToEmpty.exitTime = 0.92f;
            castToEmpty.duration = 0.14f;
            castToEmpty.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFishingWait");

            AnimatorStateTransition emptyToWait = emptyAtk.AddTransition(fishWaitState);
            emptyToWait.hasExitTime = false;
            emptyToWait.duration = 0.16f;
            emptyToWait.AddCondition(AnimatorConditionMode.If, 0, "IsFishingWait");

            AnimatorStateTransition waitToBite = fishWaitState.AddTransition(fishBiteState);
            waitToBite.hasExitTime = false;
            waitToBite.duration = 0.08f;
            waitToBite.AddCondition(AnimatorConditionMode.If, 0, "IsFishingBiting");

            AnimatorStateTransition biteToWait = fishBiteState.AddTransition(fishWaitState);
            biteToWait.hasExitTime = false;
            biteToWait.duration = 0.12f;
            biteToWait.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFishingBiting");
            biteToWait.AddCondition(AnimatorConditionMode.If, 0, "IsFishingWait");

            AnimatorStateTransition biteToEmpty = fishBiteState.AddTransition(emptyAtk);
            biteToEmpty.hasExitTime = false;
            biteToEmpty.duration = 0.12f;
            biteToEmpty.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFishingBiting");
            biteToEmpty.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFishingWait");

            AnimatorStateTransition waitToEmpty = fishWaitState.AddTransition(emptyAtk);
            waitToEmpty.hasExitTime = false;
            waitToEmpty.duration = 0.14f;
            waitToEmpty.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFishingWait");
            waitToEmpty.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFishingBiting");

            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(crouchTree);
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void AddUpperOneShot(
            AnimatorStateMachine sm,
            AnimatorState emptyState,
            string stateName,
            AnimationClip clip,
            string triggerName,
            float exitTime = 0.92f,
            float enterDuration = 0.08f,
            float exitDuration = 0.14f)
        {
            AnimatorState state = sm.AddState(stateName);
            state.motion = clip;

            AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
            enter.hasExitTime = false;
            enter.duration = enterDuration;
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0, triggerName);

            AnimatorStateTransition exit = state.AddTransition(emptyState);
            exit.hasExitTime = true;
            exit.exitTime = exitTime;
            exit.duration = exitDuration;
        }

        private static void AddBoolTransition(AnimatorState from, AnimatorState to, string param, bool value, float duration)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, param);
        }

        private static AvatarMask BuildUpperBodyAvatarMask(string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<AvatarMask>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            var mask = new AvatarMask();
            int partCount = (int)AvatarMaskBodyPart.LastBodyPart;
            for (int i = 0; i < partCount; i++)
            {
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            }

            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            AssetDatabase.CreateAsset(mask, assetPath);
            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static AvatarMask BuildHandAvatarMask(string assetPath, bool isRight)
        {
            if (AssetDatabase.LoadAssetAtPath<AvatarMask>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            var mask = new AvatarMask();
            int partCount = (int)AvatarMaskBodyPart.LastBodyPart;
            for (int i = 0; i < partCount; i++)
            {
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            }

            mask.SetHumanoidBodyPartActive(isRight ? AvatarMaskBodyPart.RightArm : AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(isRight ? AvatarMaskBodyPart.RightFingers : AvatarMaskBodyPart.LeftFingers, true);
            AssetDatabase.CreateAsset(mask, assetPath);
            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static void PopulateGripLayer(
            AnimatorStateMachine sm,
            Dictionary<string, AnimationClip> clips,
            string clipPrefix,
            string paramName,
            AnimationClip fallbackClip)
        {
            AnimationClip openClip = FindClip(clips, clipPrefix + "Open") ?? fallbackClip;
            AnimationClip gripClip = FindClip(clips, clipPrefix + "Grip") ?? openClip;
            AnimationClip pinchClip = FindClip(clips, clipPrefix + "Pinch") ?? gripClip;
            AnimationClip bowClip = FindClip(clips, clipPrefix + "BowHold") ?? gripClip;
            AnimationClip twoHandClip = FindClip(clips, clipPrefix + "TwoHanded") ?? gripClip;

            AnimatorState openState = sm.AddState("Open");
            AnimatorState gripState = sm.AddState("Grip");
            AnimatorState pinchState = sm.AddState("Pinch");
            AnimatorState bowState = sm.AddState("BowHold");
            AnimatorState twoHandState = sm.AddState("TwoHanded");

            openState.motion = openClip;
            gripState.motion = gripClip;
            pinchState.motion = pinchClip;
            bowState.motion = bowClip;
            twoHandState.motion = twoHandClip;
            sm.defaultState = openState;

            AddGripTransition(sm, openState, 0, paramName);
            AddGripTransition(sm, gripState, 1, paramName);
            AddGripTransition(sm, pinchState, 2, paramName);
            AddGripTransition(sm, bowState, 3, paramName);
            AddGripTransition(sm, twoHandState, 4, paramName);
        }

        private static RuntimeAnimatorController BuildFpArmsController(string fbxPath)
        {
            if (string.IsNullOrEmpty(fbxPath)) return null;

            Dictionary<string, AnimationClip> clips = LoadClipsByName(fbxPath);
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(FpArmsControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(FpArmsControllerPath);
            }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(FpArmsControllerPath);
            ctrl.AddParameter("GripPose", AnimatorControllerParameterType.Int);

            PopulateGripLayer(ctrl.layers[0].stateMachine, clips, "FP_Grip_", "GripPose", null);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void AddGripTransition(AnimatorStateMachine sm, AnimatorState target, int gripValue, string paramName)
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(target);
            t.hasExitTime = false;
            t.duration = 0.10f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.Equals, gripValue, paramName);
        }

        public static HairSpringBone WireHairSpringBone(
            Transform rigRoot,
            GameFeelConfigSO feelConfig,
            Transform velocityRoot,
            bool isStudio)
        {
            if (rigRoot == null) return null;

            var chains = new List<HairChainDef>(5);
            TryAddChain(rigRoot, "Hair_Back", HairChainRole.Back, 3, 0.020f, chains);
            TryAddChain(rigRoot, "Hair_Left", HairChainRole.Side, 3, 0.018f, chains);
            TryAddChain(rigRoot, "Hair_Right", HairChainRole.Side, 3, 0.018f, chains);
            TryAddChain(rigRoot, "Hair_Bangs", HairChainRole.Bangs, 2, 0.014f, chains);
            TryAddChain(rigRoot, "Hair_Tail", HairChainRole.Tail, 3, 0.022f, chains);

            Transform head = FindDeepChild(rigRoot, "Head");
            Transform neck = FindDeepChild(rigRoot, "Neck");
            Transform chest = FindDeepChild(rigRoot, "UpperChest");
            Transform spine = FindDeepChild(rigRoot, "Spine");
            Transform lShoulder = FindDeepChild(rigRoot, "LeftShoulder");
            Transform rShoulder = FindDeepChild(rigRoot, "RightShoulder");
            Transform lUpper = FindDeepChild(rigRoot, "LeftUpperArm");
            Transform lLower = FindDeepChild(rigRoot, "LeftLowerArm");
            Transform rUpper = FindDeepChild(rigRoot, "RightUpperArm");
            Transform rLower = FindDeepChild(rigRoot, "RightLowerArm");

            var colliders = new List<HairColliderDef>(3);
            if (head != null) colliders.Add(new HairColliderDef { anchor = head, localOffset = new Vector3(0f, 0.07f, 0.025f), radius = 0.108f });
            if (lShoulder != null) colliders.Add(new HairColliderDef { anchor = lShoulder, localOffset = new Vector3(0.03f, 0f, 0f), radius = 0.088f });
            if (rShoulder != null) colliders.Add(new HairColliderDef { anchor = rShoulder, localOffset = new Vector3(-0.03f, 0f, 0f), radius = 0.088f });

            var capsules = new List<HairCapsuleColliderDef>(5);
            if (head != null) capsules.Add(new HairCapsuleColliderDef { anchorA = head, offsetA = new Vector3(0f, -0.02f, 0.01f), anchorB = head, offsetB = new Vector3(0f, 0.12f, 0.01f), radius = 0.112f });
            if (neck != null && head != null) capsules.Add(new HairCapsuleColliderDef { anchorA = neck, offsetA = Vector3.zero, anchorB = head, offsetB = Vector3.zero, radius = 0.068f });
            if (spine != null && chest != null) capsules.Add(new HairCapsuleColliderDef { anchorA = spine, offsetA = new Vector3(0f, 0.04f, 0f), anchorB = chest, offsetB = new Vector3(0f, 0.10f, 0f), radius = 0.152f });
            if (lUpper != null && lLower != null) capsules.Add(new HairCapsuleColliderDef { anchorA = lUpper, offsetA = Vector3.zero, anchorB = lLower, offsetB = Vector3.zero, radius = 0.068f });
            if (rUpper != null && rLower != null) capsules.Add(new HairCapsuleColliderDef { anchorA = rUpper, offsetA = Vector3.zero, anchorB = rLower, offsetB = Vector3.zero, radius = 0.068f });

            HairSpringBone spring = rigRoot.GetComponent<HairSpringBone>();
            if (spring == null) spring = rigRoot.gameObject.AddComponent<HairSpringBone>();
            spring.Configure(feelConfig, velocityRoot != null ? velocityRoot : rigRoot, isStudio, chains.ToArray(), colliders.ToArray(), isStudio, capsules.ToArray());
            EditorUtility.SetDirty(spring);
            return spring;
        }

        private static void TryAddChain(
            Transform rigRoot,
            string prefix,
            HairChainRole role,
            int boneCount,
            float tipRadius,
            List<HairChainDef> dest)
        {
            var list = new List<Transform>(boneCount);
            for (int i = 1; i <= boneCount; i++)
            {
                Transform b = FindDeepChild(rigRoot, $"{prefix}_{i:00}");
                if (b != null) list.Add(b);
            }
            if (list.Count > 0)
            {
                dest.Add(new HairChainDef
                {
                    chainName = prefix,
                    role = role,
                    bones = list.ToArray(),
                    tipRadius = tipRadius
                });
            }
        }

        private static Dictionary<string, AnimationClip> LoadClipsByName(string fbxPath)
        {
            var dict = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < subs.Length; i++)
            {
                if (!(subs[i] is AnimationClip clip)) continue;
                if (string.IsNullOrEmpty(clip.name) || clip.name.StartsWith("__preview__", StringComparison.Ordinal)) continue;
                dict[clip.name] = clip;
            }
            return dict;
        }

        private static AnimationClip FindClip(Dictionary<string, AnimationClip> clips, string expectedName)
        {
            if (clips.TryGetValue(expectedName, out AnimationClip exact)) return exact;
            foreach (KeyValuePair<string, AnimationClip> kv in clips)
            {
                if (kv.Key.EndsWith(expectedName, StringComparison.Ordinal)) return kv.Value;
            }
            return null;
        }

        public static bool TryLoadPropFbx(
            string itemId,
            Dictionary<PbrMatId, Material> pbrMats,
            out Mesh mesh,
            out Material[] mats)
        {
            mesh = null;
            mats = null;
            if (string.IsNullOrEmpty(itemId)) return false;
            return TryLoadStaticPbrFbx($"{PropsFolder}/PROP_{itemId}.fbx", pbrMats, out mesh, out mats);
        }

        public static bool TryLoadBuildPieceFbx(
            string pieceId,
            Dictionary<PbrMatId, Material> pbrMats,
            out Mesh mesh,
            out Material[] mats)
        {
            mesh = null;
            mats = null;
            if (string.IsNullOrEmpty(pieceId)) return false;
            return TryLoadStaticPbrFbx($"{BuildPiecesFolder}/BUILD_{pieceId}.fbx", pbrMats, out mesh, out mats);
        }

        public static bool TryLoadNodeFbx(
            string nodeName,
            Dictionary<PbrMatId, Material> pbrMats,
            out Mesh mesh,
            out Material[] mats)
        {
            mesh = null;
            mats = null;
            if (string.IsNullOrEmpty(nodeName)) return false;
            return TryLoadStaticPbrFbx($"{NodesFolder}/NODE_{nodeName}.fbx", pbrMats, out mesh, out mats);
        }

        private static bool TryLoadStaticPbrFbx(
            string fbxPath,
            Dictionary<PbrMatId, Material> pbrMats,
            out Mesh mesh,
            out Material[] mats)
        {
            mesh = null;
            mats = null;
            if (string.IsNullOrEmpty(fbxPath)) return false;

            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return false;

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.None)
            {
                importer.animationType = ModelImporterAnimationType.None;
                changed = true;
            }
            if (importer.importAnimation)
            {
                importer.importAnimation = false;
                changed = true;
            }
            if (importer.importCameras)
            {
                importer.importCameras = false;
                changed = true;
            }
            if (importer.importLights)
            {
                importer.importLights = false;
                changed = true;
            }
            if (!Mathf.Approximately(importer.globalScale, 1f))
            {
                importer.globalScale = 1f;
                changed = true;
            }
            if (!importer.bakeAxisConversion)
            {
                importer.bakeAxisConversion = true;
                changed = true;
            }
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                changed = true;
            }
            if (importer.importNormals != ModelImporterNormals.Import)
            {
                importer.importNormals = ModelImporterNormals.Import;
                changed = true;
            }
            if (importer.importTangents != ModelImporterTangents.CalculateMikk)
            {
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                changed = true;
            }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                changed = true;
            }
            if (importer.materialLocation != ModelImporterMaterialLocation.InPrefab)
            {
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                changed = true;
            }

            if (RemapPbrMaterials(importer, pbrMats)) changed = true;

            if (changed)
            {
                importer.SaveAndReimport();
            }

            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (go == null) return false;

            MeshFilter mf = go.GetComponentInChildren<MeshFilter>(true);
            MeshRenderer mr = go.GetComponentInChildren<MeshRenderer>(true);
            if (mf == null || mf.sharedMesh == null || mr == null) return false;

            mesh = mf.sharedMesh;
            Material[] rawMats = mr.sharedMaterials;
            if (rawMats == null || rawMats.Length == 0) return false;

            mats = new Material[rawMats.Length];
            for (int i = 0; i < rawMats.Length; i++)
            {
                Material srcMat = rawMats[i];
                if (srcMat != null && TryResolveMappedMaterial(srcMat.name, pbrMats, out Material mapped))
                {
                    mats[i] = mapped;
                }
                else
                {
                    mats[i] = srcMat;
                }
            }

            return true;
        }

        public static bool TryLoadBoatFbx(string boatName, Dictionary<PbrMatId, Material> pbrMats, out GameObject fbxPrefab)
        {
            fbxPrefab = null;
            string fbxPath = $"{BoatsFolder}/{boatName}.fbx";
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return false;

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.None) { importer.animationType = ModelImporterAnimationType.None; changed = true; }
            if (importer.importCameras) { importer.importCameras = false; changed = true; }
            if (importer.importLights) { importer.importLights = false; changed = true; }
            if (importer.importNormals != ModelImporterNormals.Import) { importer.importNormals = ModelImporterNormals.Import; changed = true; }
            if (importer.importTangents != ModelImporterTangents.CalculateMikk) { importer.importTangents = ModelImporterTangents.CalculateMikk; changed = true; }
            if (!importer.isReadable) { importer.isReadable = true; changed = true; }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription) { importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; changed = true; }
            if (importer.materialLocation != ModelImporterMaterialLocation.InPrefab) { importer.materialLocation = ModelImporterMaterialLocation.InPrefab; changed = true; }
            if (RemapPbrMaterials(importer, pbrMats)) changed = true;
            if (changed) importer.SaveAndReimport();

            fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            return fbxPrefab != null;
        }

        private static bool TryResolveMappedMaterial(string matName, Dictionary<PbrMatId, Material> pbrMats, out Material mat)
        {
            mat = null;
            if (string.IsNullOrEmpty(matName) || pbrMats == null) return false;
            const string prefix = "Mat_PBR_";
            if (!matName.StartsWith(prefix, StringComparison.Ordinal)) return false;

            string suffix = matName.Substring(prefix.Length);
            int parenIdx = suffix.IndexOf(' ');
            if (parenIdx > 0) suffix = suffix.Substring(0, parenIdx);
            if (Enum.TryParse(suffix, out PbrMatId id) && pbrMats.TryGetValue(id, out Material resolved) && resolved != null)
            {
                mat = resolved;
                return true;
            }
            return false;
        }

        private static bool RemapPbrMaterials(ModelImporter importer, Dictionary<PbrMatId, Material> pbrMats)
        {
            if (importer == null || pbrMats == null) return false;
            bool changed = false;
            Dictionary<AssetImporter.SourceAssetIdentifier, UnityEngine.Object> existing = importer.GetExternalObjectMap();

            foreach (KeyValuePair<PbrMatId, Material> kv in pbrMats)
            {
                if (kv.Value == null) continue;
                string key = $"Mat_PBR_{kv.Key}";
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), key);
                if (!existing.TryGetValue(id, out UnityEngine.Object cur) || cur != kv.Value)
                {
                    importer.AddRemap(id, kv.Value);
                    changed = true;
                }
            }

            return changed;
        }

        private static bool ConfigureLoopClips(ModelImporter importer, HashSet<string> loopingNames)
        {
            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0) return false;

            ModelImporterClipAnimation[] existing = importer.clipAnimations;
            var existingByTake = new Dictionary<string, ModelImporterClipAnimation>(StringComparer.Ordinal);
            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                {
                    if (existing[i] == null || string.IsNullOrEmpty(existing[i].takeName)) continue;
                    existingByTake[existing[i].takeName] = existing[i];
                }
            }

            var freshClips = new ModelImporterClipAnimation[defaults.Length];
            bool modified = existing == null || existing.Length != defaults.Length;

            for (int i = 0; i < defaults.Length; i++)
            {
                ModelImporterClipAnimation src = defaults[i];
                bool shouldLoop = false;
                foreach (string target in loopingNames)
                {
                    if (src.name == target || src.name.EndsWith(target, StringComparison.Ordinal)
                        || src.takeName == target || src.takeName.EndsWith(target, StringComparison.Ordinal))
                    {
                        shouldLoop = true;
                        break;
                    }
                }

                bool isSitClip = src.name == "Anim_SitIdle"
                    || src.name.EndsWith("Anim_SitIdle", StringComparison.Ordinal)
                    || src.takeName.EndsWith("Anim_SitIdle", StringComparison.Ordinal);

                var clip = new ModelImporterClipAnimation
                {
                    name = src.name,
                    takeName = src.takeName,
                    firstFrame = src.firstFrame,
                    lastFrame = src.lastFrame,
                    wrapMode = src.wrapMode,
                    loopTime = shouldLoop,
                    loopPose = src.loopPose,
                    keepOriginalPositionY = true,
                    keepOriginalPositionXZ = false,
                    keepOriginalOrientation = true,
                    lockRootPositionXZ = true,
                    lockRootHeightY = isSitClip,
                    lockRootRotation = true
                };

                if (!existingByTake.TryGetValue(clip.takeName, out ModelImporterClipAnimation prev)
                    || prev.name != clip.name
                    || prev.loopTime != clip.loopTime
                    || prev.keepOriginalPositionY != clip.keepOriginalPositionY
                    || prev.keepOriginalPositionXZ != clip.keepOriginalPositionXZ
                    || prev.keepOriginalOrientation != clip.keepOriginalOrientation
                    || prev.lockRootPositionXZ != clip.lockRootPositionXZ
                    || prev.lockRootHeightY != clip.lockRootHeightY
                    || prev.lockRootRotation != clip.lockRootRotation)
                {
                    modified = true;
                }

                freshClips[i] = clip;
            }

            if (modified)
            {
                importer.clipAnimations = freshClips;
            }
            return modified;
        }

        public static Transform FindDeepChild(Transform root, string exactName)
        {
            if (root == null || string.IsNullOrEmpty(exactName)) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeepChild(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        public static void CollectCharacterVariantGroups(
            Transform root,
            out GameObject[] bodies,
            out GameObject[] hairs,
            out GameObject[] facials,
            out GameObject[] accs,
            out GameObject[] outfitDetails)
        {
            bodies = CollectGroup(root, "Body_", 0, 4, 0);
            hairs = CollectGroup(root, "Hair_", 0, 8, 0);
            facials = CollectGroup(root, "FacialHair_", 1, 3, -1);
            accs = CollectGroup(root, "Accessory_", 1, 3, -1);
            outfitDetails = CollectGroup(root, "OutfitDetail_", 0, 3, 0);
        }

        private static GameObject[] CollectGroup(Transform root, string prefix, int startIndex, int count, int defaultActiveIndex)
        {
            var arr = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                Transform tr = FindDeepChild(root, $"{prefix}{startIndex + i}");
                if (tr != null)
                {
                    tr.gameObject.SetActive(i == defaultActiveIndex);
                    arr[i] = tr.gameObject;
                }
            }
            return arr;
        }
    }

    /// <summary>
    /// Isolated AssetPostprocessor scoped strictly to Assets/_Project/Art/Animations/Kimodo/ so
    /// ComfyUI-Kimodo-Bridge Humanoid FBXs auto-configure In-Place without affecting master or prop FBXs.
    /// </summary>
    public sealed class KimodoImportIsolationPostprocessor : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => 50;

        private void OnPreprocessModel()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string norm = assetPath.Replace('\\', '/');
            if (!norm.StartsWith(EmberIsleAssetImporter.KimodoAnimFolder + "/", StringComparison.OrdinalIgnoreCase)) return;
            if (!norm.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) return;

            var importer = assetImporter as ModelImporter;
            if (importer == null) return;

            Avatar masterAvatar = null;
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(EmberIsleAssetImporter.MasterCharFbxPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Avatar av) { masterAvatar = av; break; }
            }
            EmberIsleAssetImporter.ApplyKimodoImporterSettings(importer, masterAvatar, System.IO.Path.GetFileNameWithoutExtension(norm));
        }
    }
}
