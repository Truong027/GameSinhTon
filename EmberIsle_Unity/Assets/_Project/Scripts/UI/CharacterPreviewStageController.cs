using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class CharacterPreviewStageController : MonoBehaviour
    {
        [SerializeField] private CharacterProfileSO _profile;
        [SerializeField] private Transform _turntablePivot;
        [SerializeField] private Camera _previewCamera;
        [SerializeField] private GameObject _maleBodyRoot;
        [SerializeField] private GameObject _femaleBodyRoot;
        [SerializeField] private GameObject[] _hairRoots;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private Renderer[] _bodyRenderers;
        private Renderer[] _hairRenderers;
        private MaterialPropertyBlock _mpb;

        public void Configure(
            CharacterProfileSO profile,
            Transform turntablePivot,
            Camera previewCamera,
            GameObject maleBodyRoot,
            GameObject femaleBodyRoot,
            GameObject[] hairRoots)
        {
            _profile = profile;
            _turntablePivot = turntablePivot;
            _previewCamera = previewCamera;
            _maleBodyRoot = maleBodyRoot;
            _femaleBodyRoot = femaleBodyRoot;
            _hairRoots = hairRoots;
            CacheRenderers();
            if (_previewCamera != null) _previewCamera.enabled = false;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            CacheRenderers();
        }

        private void CacheRenderers()
        {
            _bodyRenderers = new[]
            {
                _maleBodyRoot != null ? _maleBodyRoot.GetComponentInChildren<Renderer>() : null,
                _femaleBodyRoot != null ? _femaleBodyRoot.GetComponentInChildren<Renderer>() : null
            };
            if (_hairRoots != null)
            {
                _hairRenderers = new Renderer[_hairRoots.Length];
                for (int i = 0; i < _hairRoots.Length; i++)
                {
                    _hairRenderers[i] = _hairRoots[i] != null ? _hairRoots[i].GetComponentInChildren<Renderer>() : null;
                }
            }
        }

        public void SetCameraEnabled(bool active)
        {
            if (_previewCamera != null) _previewCamera.enabled = active;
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
            if (_maleBodyRoot != null) _maleBodyRoot.SetActive(data.bodyPreset == 0);
            if (_femaleBodyRoot != null) _femaleBodyRoot.SetActive(data.bodyPreset != 0);

            if (_hairRoots != null)
            {
                for (int i = 0; i < _hairRoots.Length; i++)
                {
                    if (_hairRoots[i] != null) _hairRoots[i].SetActive(i == data.hairStyle);
                }
            }

            if (_profile == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color skin = Color.Lerp(Color.white, _profile.GetSkinColor(data.skinToneIndex), 0.78f);
            CharacterOutfitPalette outfit = _profile.GetOutfit(data.outfitIndex);
            Color hairCol = Color.Lerp(Color.white, _profile.GetHairColor(data.hairStyle), 0.85f);

            if (_bodyRenderers != null)
            {
                for (int r = 0; r < _bodyRenderers.Length; r++)
                {
                    Renderer rend = _bodyRenderers[r];
                    if (rend == null) continue;
                    Material[] mats = rend.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] == null) continue;
                        string n = mats[m].name;
                        Color tint = Color.white;
                        if (n.Contains("SkinHuman")) tint = skin;
                        else if (n.Contains("ClothTunic")) tint = Color.Lerp(Color.white, outfit.tunicColor, 0.85f);
                        else if (n.Contains("ClothTrousers")) tint = Color.Lerp(Color.white, outfit.trousersColor, 0.85f);
                        else if (n.Contains("LeatherFabric")) tint = Color.Lerp(Color.white, outfit.bootsColor, 0.85f);
                        else continue;

                        rend.GetPropertyBlock(_mpb, m);
                        _mpb.SetColor(BaseColorId, tint);
                        rend.SetPropertyBlock(_mpb, m);
                    }
                }
            }

            if (_hairRenderers != null)
            {
                for (int h = 0; h < _hairRenderers.Length; h++)
                {
                    Renderer hr = _hairRenderers[h];
                    if (hr == null) continue;
                    hr.GetPropertyBlock(_mpb, 0);
                    _mpb.SetColor(BaseColorId, hairCol);
                    hr.SetPropertyBlock(_mpb, 0);
                }
            }
        }
    }
}
