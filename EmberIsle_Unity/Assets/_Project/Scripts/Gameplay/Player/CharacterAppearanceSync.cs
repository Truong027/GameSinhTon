using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class CharacterAppearanceSync : MonoBehaviour
    {
        [SerializeField] private CharacterProfileSO _profile;
        [SerializeField] private CharacterProfileEventChannelSO _profileEvent;
        [SerializeField] private GameObject _firstPersonArmsRoot;
        [SerializeField] private Transform _armsMeshTransform;
        [SerializeField] private Renderer _armsRenderer;
        [SerializeField] private GameObject _thirdPersonAvatarRoot;
        [SerializeField] private GameObject[] _bodyRoots;
        [SerializeField] private GameObject[] _hairRoots;
        [SerializeField] private GameObject[] _facialHairRoots;
        [SerializeField] private GameObject[] _accessoryRoots;
        [SerializeField] private GameObject[] _outfitDetailRoots;
        [SerializeField] private Animator _thirdPersonAnimator;
        [SerializeField] private Transform _thirdPersonHandSocket;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private int _skinSubmeshIndex = -1;
        private int _sleeveSubmeshIndex = -1;
        private int _leatherSubmeshIndex = -1;
        private MaterialPropertyBlock _mpb;

        private readonly List<Renderer> _thirdPersonRenderers = new List<Renderer>(24);
        private readonly List<Renderer> _bodyRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _hairRenderers = new List<Renderer>(8);
        private readonly List<Renderer> _facialRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _accessoryRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _outfitDetailRenderers = new List<Renderer>(4);

        private CameraViewMode _currentMode = CameraViewMode.FirstPerson;
        private ItemDataSO _equippedItem;
        private GameObject _thirdPersonHeldVisual;
        private Vector3 _baseAvatarLocalPos;
        private float _strideTimer;
        private GameSessionManager _session;

        public void Configure(
            CharacterProfileSO profile,
            CharacterProfileEventChannelSO profileEvent,
            GameObject firstPersonArmsRoot,
            Transform armsMeshTransform,
            Renderer armsRenderer,
            GameObject thirdPersonAvatarRoot,
            GameObject[] bodyRoots,
            GameObject[] hairRoots,
            GameObject[] facialHairRoots,
            GameObject[] accessoryRoots,
            Transform thirdPersonHandSocket,
            GameObject[] outfitDetailRoots = null,
            Animator thirdPersonAnimator = null)
        {
            _profile = profile;
            _profileEvent = profileEvent;
            _firstPersonArmsRoot = firstPersonArmsRoot;
            _armsMeshTransform = armsMeshTransform;
            _armsRenderer = armsRenderer;
            _thirdPersonAvatarRoot = thirdPersonAvatarRoot;
            _bodyRoots = bodyRoots;
            _hairRoots = hairRoots;
            _facialHairRoots = facialHairRoots;
            _accessoryRoots = accessoryRoots;
            _thirdPersonHandSocket = thirdPersonHandSocket;
            _outfitDetailRoots = outfitDetailRoots;
            _thirdPersonAnimator = thirdPersonAnimator;
            CacheAllRenderers();
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _session = FindAnyObjectByType<GameSessionManager>();
            if (_thirdPersonAvatarRoot != null)
            {
                _baseAvatarLocalPos = _thirdPersonAvatarRoot.transform.localPosition;
            }
            CacheAllRenderers();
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
            if (_session != null)
            {
                ApplyAppearance(_session.ActiveAppearance);
            }
            else if (_profile != null)
            {
                ApplyAppearance(_profile.activeAppearance);
            }
            SetCameraPerspective(_currentMode);
        }

        private void CacheAllRenderers()
        {
            _skinSubmeshIndex = -1;
            _sleeveSubmeshIndex = -1;
            _leatherSubmeshIndex = -1;
            if (_armsRenderer != null)
            {
                Material[] mats = _armsRenderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string mName = mats[i].name;
                    if (mName.Contains("SkinHuman") && _skinSubmeshIndex < 0) _skinSubmeshIndex = i;
                    else if (mName.Contains("ClothTunic") && _sleeveSubmeshIndex < 0) _sleeveSubmeshIndex = i;
                    else if (mName.Contains("LeatherFabric") && _leatherSubmeshIndex < 0) _leatherSubmeshIndex = i;
                }
            }

            _thirdPersonRenderers.Clear();
            CacheGroup(_bodyRoots, _bodyRenderers);
            CacheGroup(_hairRoots, _hairRenderers);
            CacheGroup(_facialHairRoots, _facialRenderers);
            CacheGroup(_accessoryRoots, _accessoryRenderers);
            CacheGroup(_outfitDetailRoots, _outfitDetailRenderers);
        }

        private void CacheGroup(GameObject[] roots, List<Renderer> dest)
        {
            dest.Clear();
            if (roots == null) return;
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                Renderer[] rs = roots[i].GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rs.Length; r++)
                {
                    if (rs[r] == null) continue;
                    dest.Add(rs[r]);
                    _thirdPersonRenderers.Add(rs[r]);
                }
            }
        }

        public void SetCameraPerspective(CameraViewMode mode)
        {
            _currentMode = mode;
            bool isFp = mode == CameraViewMode.FirstPerson;
            if (_firstPersonArmsRoot != null) _firstPersonArmsRoot.SetActive(isFp);

            ShadowCastingMode modeShadow = isFp ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            for (int i = 0; i < _thirdPersonRenderers.Count; i++)
            {
                if (_thirdPersonRenderers[i] != null)
                {
                    _thirdPersonRenderers[i].shadowCastingMode = modeShadow;
                }
            }

            if (_thirdPersonHeldVisual != null)
            {
                _thirdPersonHeldVisual.SetActive(!isFp);
            }
        }

        public void SetThirdPersonEquippedItem(ItemDataSO item)
        {
            if (_equippedItem == item && _thirdPersonHeldVisual != null)
            {
                _thirdPersonHeldVisual.SetActive(_currentMode != CameraViewMode.FirstPerson);
                return;
            }

            _equippedItem = item;
            if (_thirdPersonHeldVisual != null)
            {
                Destroy(_thirdPersonHeldVisual);
                _thirdPersonHeldVisual = null;
            }

            if (item != null && item.viewmodelPrefab != null && _thirdPersonHandSocket != null)
            {
                _thirdPersonHeldVisual = Instantiate(item.viewmodelPrefab, _thirdPersonHandSocket, false);
                _thirdPersonHeldVisual.transform.localPosition = Vector3.zero;
                _thirdPersonHeldVisual.transform.localRotation = Quaternion.identity;
                if (item.useVisualTint)
                {
                    ApplyTintToHierarchy(_thirdPersonHeldVisual, item.visualTint);
                }
                _thirdPersonHeldVisual.SetActive(_currentMode != CameraViewMode.FirstPerson);
            }
        }

        public void TickThirdPersonMotion(float dt, float moveSpeedRatio, bool isSprinting)
        {
            if (_thirdPersonAvatarRoot == null) return;

            if (_thirdPersonAnimator != null && _thirdPersonAnimator.runtimeAnimatorController != null)
            {
                float clampedSpeed = isSprinting ? Mathf.Max(0.85f, moveSpeedRatio) : Mathf.Clamp(moveSpeedRatio * 0.6f, 0f, 0.65f);
                _thirdPersonAnimator.SetFloat(MoveSpeedHash, clampedSpeed, 0.10f, dt);
                _thirdPersonAvatarRoot.transform.localPosition = _baseAvatarLocalPos;
                _thirdPersonAvatarRoot.transform.localRotation = Quaternion.identity;
                return;
            }

            if (_currentMode == CameraViewMode.FirstPerson) return;

            if (moveSpeedRatio > 0.05f)
            {
                _strideTimer += dt * (isSprinting ? 12.5f : 8.5f);
                float bob = Mathf.Abs(Mathf.Sin(_strideTimer)) * 0.045f * moveSpeedRatio;
                float tilt = Mathf.Sin(_strideTimer * 0.5f) * 2.2f * moveSpeedRatio;
                _thirdPersonAvatarRoot.transform.localPosition = _baseAvatarLocalPos + new Vector3(0f, bob, 0f);
                _thirdPersonAvatarRoot.transform.localRotation = Quaternion.Euler(moveSpeedRatio * (isSprinting ? 7f : 3.5f), 0f, tilt);
            }
            else
            {
                _thirdPersonAvatarRoot.transform.localPosition = Vector3.Lerp(_thirdPersonAvatarRoot.transform.localPosition, _baseAvatarLocalPos, 1f - Mathf.Exp(-10f * dt));
                _thirdPersonAvatarRoot.transform.localRotation = Quaternion.Slerp(_thirdPersonAvatarRoot.transform.localRotation, Quaternion.identity, 1f - Mathf.Exp(-10f * dt));
            }
        }

        public void ApplyAppearance(CharacterAppearanceData data)
        {
            if (_profile == null) return;
            data = _profile.Sanitize(data);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color skin = _profile.GetTintedSkin(data.skinToneIndex);
            Color tunic = _profile.GetTintedTunic(data.outfitIndex);
            Color trousers = _profile.GetTintedTrousers(data.outfitIndex);
            Color leather = _profile.GetTintedLeather(data.outfitIndex);
            Color hairCol = _profile.GetTintedHair(data.hairColorIndex);
            Color eyeCol = _profile.GetTintedEye(data.eyeColorIndex);

            // 1. First-person arms sync (color + sleeve + strap + Nam/Nu arm scale)
            if (_armsMeshTransform != null)
            {
                _armsMeshTransform.localScale = _profile.GetFpArmsScale(data.bodyPreset);
            }
            if (_armsRenderer != null)
            {
                if (_skinSubmeshIndex >= 0) SetSubmeshTint(_armsRenderer, _skinSubmeshIndex, skin);
                if (_sleeveSubmeshIndex >= 0) SetSubmeshTint(_armsRenderer, _sleeveSubmeshIndex, tunic);
                if (_leatherSubmeshIndex >= 0) SetSubmeshTint(_armsRenderer, _leatherSubmeshIndex, leather);
            }

            // 2. Third-person avatar visibility & unified tint sync
            if (_thirdPersonAvatarRoot != null)
            {
                _thirdPersonAvatarRoot.transform.localScale = _profile.GetBodyScale(data.bodyPreset);
            }
            ToggleArray(_bodyRoots, data.bodyPreset);
            ToggleArray(_hairRoots, data.hairStyle);
            ToggleArray(_facialHairRoots, data.facialHairIndex - 1);
            ToggleArray(_accessoryRoots, data.accessoryIndex - 1);
            int detailIdx = (data.outfitIndex == 0 || data.outfitIndex == 3) ? 0
                : (data.outfitIndex == 1 || data.outfitIndex == 5) ? 1 : 2;
            ToggleArray(_outfitDetailRoots, detailIdx);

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

                    SetSubmeshTint(rend, m, tint);
                }
            }
        }

        private void SetSubmeshTint(Renderer rend, int submeshIndex, Color color)
        {
            rend.GetPropertyBlock(_mpb, submeshIndex);
            _mpb.SetColor(BaseColorId, color);
            rend.SetPropertyBlock(_mpb, submeshIndex);
        }

        private static void ToggleArray(GameObject[] roots, int activeIndex)
        {
            if (roots == null) return;
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null) roots[i].SetActive(i == activeIndex);
            }
        }

        private static void ApplyTintToHierarchy(GameObject root, Color tint)
        {
            var mpb = new MaterialPropertyBlock();
            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i] is ParticleSystemRenderer) continue;
                int subCount = rends[i].sharedMaterials != null ? rends[i].sharedMaterials.Length : 1;
                for (int m = 0; m < subCount; m++)
                {
                    rends[i].GetPropertyBlock(mpb, m);
                    mpb.SetColor(BaseColorId, tint);
                    rends[i].SetPropertyBlock(mpb, m);
                }
            }
        }
    }
}
