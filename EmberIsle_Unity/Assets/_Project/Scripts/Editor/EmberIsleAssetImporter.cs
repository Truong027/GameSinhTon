using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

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
        public const string PropsFolder = "Assets/_Project/Art/Meshes/Items";
        public const string Survivor3PControllerPath = "Assets/_Project/Art/Meshes/Character/EmberIsle_Survivor3P.controller";
        public const string FpArmsControllerPath = "Assets/_Project/Art/Meshes/Character/EmberIsle_FPArms.controller";

        private static readonly string[] RequiredMasterBones =
        {
            "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head",
            "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
            "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
            "LeftUpperLeg", "LeftLowerLeg", "LeftFoot",
            "RightUpperLeg", "RightLowerLeg", "RightFoot"
        };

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

            var loopClips = new HashSet<string>(StringComparer.Ordinal) { "Anim_Idle", "Anim_Walk", "Anim_Sprint" };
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

            var loopClips = new HashSet<string>(StringComparer.Ordinal) { "FP_Grip_Open", "FP_Grip_Tool", "FP_Grip_Bow" };
            if (ConfigureLoopClips(importer, loopClips)) changed = true;

            if (changed)
            {
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(FpArmsFbxPath);
        }

        public static void BuildOrUpdateAnimatorControllers(
            GameObject masterFbx,
            GameObject fpFbx,
            out RuntimeAnimatorController survivor3PCtrl,
            out RuntimeAnimatorController fpArmsCtrl)
        {
            survivor3PCtrl = BuildSurvivor3PController(masterFbx != null ? MasterCharFbxPath : null);
            fpArmsCtrl = BuildFpArmsController(fpFbx != null ? FpArmsFbxPath : null);
        }

        private static RuntimeAnimatorController BuildSurvivor3PController(string fbxPath)
        {
            if (string.IsNullOrEmpty(fbxPath)) return null;

            Dictionary<string, AnimationClip> clips = LoadClipsByName(fbxPath);
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Survivor3PControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(Survivor3PControllerPath);
            }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(Survivor3PControllerPath);
            ctrl.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState locoState = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            locoState.name = "Locomotion";
            sm.defaultState = locoState;

            tree.name = "LocomotionTree";
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "MoveSpeed";
            tree.useAutomaticThresholds = false;

            AnimationClip idle = FindClip(clips, "Anim_Idle");
            AnimationClip walk = FindClip(clips, "Anim_Walk") ?? idle;
            AnimationClip sprint = FindClip(clips, "Anim_Sprint") ?? walk;
            if (idle != null) tree.AddChild(idle, 0.0f);
            if (walk != null) tree.AddChild(walk, 0.5f);
            if (sprint != null) tree.AddChild(sprint, 1.0f);

            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(ctrl);
            return ctrl;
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

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState openState = sm.AddState("Open");
            AnimatorState toolState = sm.AddState("Tool");
            AnimatorState bowState = sm.AddState("Bow");

            openState.motion = FindClip(clips, "FP_Grip_Open");
            toolState.motion = FindClip(clips, "FP_Grip_Tool") ?? openState.motion;
            bowState.motion = FindClip(clips, "FP_Grip_Bow") ?? toolState.motion;
            sm.defaultState = openState;

            AddGripTransition(sm, openState, 0);
            AddGripTransition(sm, toolState, 1);
            AddGripTransition(sm, bowState, 2);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void AddGripTransition(AnimatorStateMachine sm, AnimatorState target, int gripValue)
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(target);
            t.hasExitTime = false;
            t.duration = 0.08f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.Equals, gripValue, "GripPose");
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
            foreach (KeyValuePair<string, AnimationClip> kv in clips)
            {
                return kv.Value;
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

            string fbxPath = $"{PropsFolder}/PROP_{itemId}.fbx";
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
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            bool usingDefaults = clips == null || clips.Length == 0;
            if (usingDefaults)
            {
                clips = importer.defaultClipAnimations;
            }
            if (clips == null || clips.Length == 0) return false;

            bool modified = usingDefaults;
            for (int i = 0; i < clips.Length; i++)
            {
                ModelImporterClipAnimation clip = clips[i];
                bool shouldLoop = false;
                foreach (string target in loopingNames)
                {
                    if (clip.name == target || clip.name.EndsWith(target, StringComparison.Ordinal))
                    {
                        shouldLoop = true;
                        break;
                    }
                }
                if (shouldLoop && !clip.loopTime)
                {
                    clip.loopTime = true;
                    modified = true;
                }
            }

            if (modified)
            {
                importer.clipAnimations = clips;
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
}
