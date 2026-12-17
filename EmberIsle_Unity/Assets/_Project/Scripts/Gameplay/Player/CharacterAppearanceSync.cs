using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class CharacterAppearanceSync : MonoBehaviour
    {
        [SerializeField] private CharacterProfileSO _profile;
        [SerializeField] private CharacterProfileEventChannelSO _profileEvent;
        [SerializeField] private Renderer _armsRenderer;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private int _skinSubmeshIndex = -1;
        private int _sleeveSubmeshIndex = -1;
        private MaterialPropertyBlock _mpb;

        public void Configure(CharacterProfileSO profile, CharacterProfileEventChannelSO profileEvent, Renderer armsRenderer)
        {
            _profile = profile;
            _profileEvent = profileEvent;
            _armsRenderer = armsRenderer;
            DetectSubmeshIndices();
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            DetectSubmeshIndices();
        }

        private void OnEnable()
        {
            if (_profileEvent != null) _profileEvent.Raised += ApplyAppearance;
        }

        private void OnDisable()
        {
            if (_profileEvent != null) _profileEvent.Raised -= ApplyAppearance;
        }

        private void Start()
        {
            if (_profile != null)
            {
                ApplyAppearance(_profile.activeAppearance);
            }
        }

        private void DetectSubmeshIndices()
        {
            _skinSubmeshIndex = -1;
            _sleeveSubmeshIndex = -1;
            if (_armsRenderer == null) return;

            Material[] mats = _armsRenderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string mName = mats[i].name;
                if (mName.Contains("SkinHuman") && _skinSubmeshIndex < 0)
                {
                    _skinSubmeshIndex = i;
                }
                else if ((mName.Contains("LeatherFabric") || mName.Contains("ClothTunic")) && _sleeveSubmeshIndex < 0)
                {
                    _sleeveSubmeshIndex = i;
                }
            }
        }

        public void ApplyAppearance(CharacterAppearanceData data)
        {
            if (_armsRenderer == null || _profile == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (_skinSubmeshIndex >= 0)
            {
                Color skin = Color.Lerp(Color.white, _profile.GetSkinColor(data.skinToneIndex), 0.78f);
                _armsRenderer.GetPropertyBlock(_mpb, _skinSubmeshIndex);
                _mpb.SetColor(BaseColorId, skin);
                _armsRenderer.SetPropertyBlock(_mpb, _skinSubmeshIndex);
            }

            if (_sleeveSubmeshIndex >= 0)
            {
                CharacterOutfitPalette outfit = _profile.GetOutfit(data.outfitIndex);
                Color sleeve = Color.Lerp(Color.white, outfit.tunicColor, 0.80f);
                _armsRenderer.GetPropertyBlock(_mpb, _sleeveSubmeshIndex);
                _mpb.SetColor(BaseColorId, sleeve);
                _armsRenderer.SetPropertyBlock(_mpb, _sleeveSubmeshIndex);
            }
        }
    }
}
