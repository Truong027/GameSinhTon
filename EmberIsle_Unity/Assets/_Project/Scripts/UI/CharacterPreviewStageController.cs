using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class CharacterPreviewStageController : MonoBehaviour
    {
        [SerializeField] private CharacterProfileSO _profile;
        [SerializeField] private Transform _turntablePivot;
        [SerializeField] private Camera _previewCamera;
        [SerializeField] private GameObject[] _bodyRoots;
        [SerializeField] private GameObject[] _hairRoots;
        [SerializeField] private GameObject[] _facialHairRoots;
        [SerializeField] private GameObject[] _accessoryRoots;
        [SerializeField] private GameObject[] _outfitDetailRoots;
        [SerializeField] private HairSpringBone _hairSpringBone;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private readonly List<Renderer> _bodyRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _hairRenderers = new List<Renderer>(8);
        private readonly List<Renderer> _facialRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _accessoryRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _outfitDetailRenderers = new List<Renderer>(4);
        private MaterialPropertyBlock _mpb;
        private Animator _previewAnimator;

        public void Configure(
            CharacterProfileSO profile,
            Transform turntablePivot,
            Camera previewCamera,
            GameObject[] bodyRoots,
            GameObject[] hairRoots,
            GameObject[] facialHairRoots,
            GameObject[] accessoryRoots,
            GameObject[] outfitDetailRoots = null,
            HairSpringBone hairSpringBone = null)
        {
            _profile = profile;
            _turntablePivot = turntablePivot;
            _previewCamera = previewCamera;
            _bodyRoots = bodyRoots;
            _hairRoots = hairRoots;
            _facialHairRoots = facialHairRoots;
            _accessoryRoots = accessoryRoots;
            _outfitDetailRoots = outfitDetailRoots;
            _hairSpringBone = hairSpringBone;
            _previewAnimator = GetComponentInChildren<Animator>(true);
            ForceStudioIdlePose();
            CacheRenderers();
            if (_previewCamera != null) _previewCamera.enabled = false;
            if (_hairSpringBone != null)
            {
                _hairSpringBone.SetWind(new Vector3(1.6f, 0f, 0.7f));
                _hairSpringBone.SetSimulationEnabled(false);
            }
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _previewAnimator = GetComponentInChildren<Animator>(true);
            ForceStudioIdlePose();
            CacheRenderers();
        }

        private void ForceStudioIdlePose()
        {
            if (_previewAnimator == null) _previewAnimator = GetComponentInChildren<Animator>(true);
            if (_previewAnimator != null && _previewAnimator.runtimeAnimatorController != null)
            {
                _previewAnimator.SetBool(IsGroundedHash, true);
            }
        }

        private void CacheRenderers()
        {
            CacheGroup(_bodyRoots, _bodyRenderers);
            CacheGroup(_hairRoots, _hairRenderers);
            CacheGroup(_facialHairRoots, _facialRenderers);
            CacheGroup(_accessoryRoots, _accessoryRenderers);
            CacheGroup(_outfitDetailRoots, _outfitDetailRenderers);
        }

        private static void CacheGroup(GameObject[] roots, List<Renderer> dest)
        {
            dest.Clear();
            if (roots == null) return;
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                Renderer[] rs = roots[i].GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rs.Length; r++)
                {
                    if (rs[r] != null) dest.Add(rs[r]);
                }
            }
        }

        public void SetCameraEnabled(bool active)
        {
            if (_previewCamera != null) _previewCamera.enabled = active;
            if (_hairSpringBone != null) _hairSpringBone.SetSimulationEnabled(active);
            if (active) ForceStudioIdlePose();
        }

        public void RotateBy(float deltaYaw)
        {
            if (_turntablePivot != null)
            {
                _turntablePivot.Rotate(Vector3.up, deltaYaw, Space.World);
            }
        }

        public void ApplyAppearance(CharacterAppearanceData data)
        {
            if (_profile == null) return;
            ForceStudioIdlePose();
            data = _profile.Sanitize(data);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (_turntablePivot != null)
            {
                _turntablePivot.localScale = _profile.GetBodyScale(data.bodyPreset);
            }

            ToggleArray(_bodyRoots, data.bodyPreset);
            ToggleArray(_hairRoots, data.hairStyle);
            ToggleArray(_facialHairRoots, data.facialHairIndex - 1);
            ToggleArray(_accessoryRoots, data.accessoryIndex - 1);
            int detailIdx = (data.outfitIndex == 0 || data.outfitIndex == 3) ? 0
                : (data.outfitIndex == 1 || data.outfitIndex == 5) ? 1 : 2;
            ToggleArray(_outfitDetailRoots, detailIdx);

            Color skin = _profile.GetTintedSkin(data.skinToneIndex);
            Color tunic = _profile.GetTintedTunic(data.outfitIndex);
            Color trousers = _profile.GetTintedTrousers(data.outfitIndex);
            Color leather = _profile.GetTintedLeather(data.outfitIndex);
            Color hairCol = _profile.GetTintedHair(data.hairColorIndex);
            Color eyeCol = _profile.GetTintedEye(data.eyeColorIndex);

            ApplyGroupTints(_bodyRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
            ApplyGroupTints(_hairRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
            ApplyGroupTints(_facialRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
            ApplyGroupTints(_accessoryRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
            ApplyGroupTints(_outfitDetailRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
        }

        private void ApplyGroupTints(List<Renderer> renderers, Color skin, Color tunic, Color trousers, Color leather, Color hairCol, Color eyeCol)
        {
            for (int r = 0; r < renderers.Count; r++)
            {
                Renderer rend = renderers[r];
                if (rend == null) continue;
                Material[] mats = rend.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    string n = mats[m].name;
                    Color tint;
                    if (n.Contains("SkinHuman")) tint = skin;
                    else if (n.Contains("ClothTunic")) tint = tunic;
                    else if (n.Contains("ClothTrousers")) tint = trousers;
                    else if (n.Contains("LeatherFabric")) tint = leather;
                    else if (n.Contains("HairMat")) tint = hairCol;
                    else if (n.Contains("EyeIris")) tint = eyeCol;
                    else continue;

                    rend.GetPropertyBlock(_mpb, m);
                    _mpb.SetColor(BaseColorId, tint);
                    rend.SetPropertyBlock(_mpb, m);
                }
            }
        }

        private static void ToggleArray(GameObject[] roots, int activeIdx)
        {
            if (roots == null) return;
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null) roots[i].SetActive(i == activeIdx);
            }
        }
    }
}
