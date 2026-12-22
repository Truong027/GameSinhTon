using UnityEngine;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Drives a sweeping golden-hour coastal campfire orbit on the live 3D island while the Title Screen
    /// is open, temporarily hiding the player's first-person arms/axe so the vista is pure cinema,
    /// and cleanly restores camera &amp; viewmodel visibility the instant gameplay starts.
    /// Zero per-frame GC allocation.
    /// </summary>
    public sealed class TitleScreenCameraDirector : MonoBehaviour
    {
        [SerializeField] private Vector3 _orbitTarget = new Vector3(3.2f, 1.8f, -91.5f);
        [SerializeField] private float _orbitRadius = 9.2f;
        [SerializeField] private float _orbitHeight = 2.6f;
        [SerializeField] private float _orbitSpeedDeg = 4.5f;
        [SerializeField] private float _yawCenterDeg = 212f;
        [SerializeField] private float _yawSweepDeg = 26f;

        private GameSessionManager _session;
        private Camera _mainCam;
        private DayNightController _dayNight;
        private ViewmodelRigController _vmRig;
        private Transform _savedParent;
        private Vector3 _savedLocalPos;
        private Quaternion _savedLocalRot;
        private Renderer[] _hiddenVmRenderers;
        private bool _isCapturingCamera;
        private float _phase;
        private float _prevTime;
        private int _prevDay;

        private void Awake()
        {
            _session = FindAnyObjectByType<GameSessionManager>();
            _dayNight = FindAnyObjectByType<DayNightController>();
            _vmRig = FindAnyObjectByType<ViewmodelRigController>();
            _mainCam = Camera.main;
        }

        private void LateUpdate()
        {
            if (_session == null) return;
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;

            bool shouldRun = _session.IsTitleScreenActive;
            if (shouldRun)
            {
                if (!_isCapturingCamera)
                {
                    _savedParent = _mainCam.transform.parent;
                    _savedLocalPos = _mainCam.transform.localPosition;
                    _savedLocalRot = _mainCam.transform.localRotation;
                    _isCapturingCamera = true;
                    SetViewmodelVisible(false);
                    if (_dayNight != null)
                    {
                        _prevDay = _dayNight.CurrentDay;
                        _prevTime = _dayNight.NormalizedTime;
                        _dayNight.RestoreTime(1, 0.72f);
                    }
                    _mainCam.transform.SetParent(null, worldPositionStays: true);
                }

                _phase += Time.unscaledDeltaTime * (_orbitSpeedDeg * Mathf.Deg2Rad);
                float yawDeg = _yawCenterDeg + Mathf.Sin(_phase) * _yawSweepDeg;
                float rad = yawDeg * Mathf.Deg2Rad;
                float bob = Mathf.Sin(_phase * 1.4f) * 0.25f;
                Vector3 camPos = _orbitTarget + new Vector3(Mathf.Sin(rad) * _orbitRadius, _orbitHeight + bob, Mathf.Cos(rad) * _orbitRadius);
                _mainCam.transform.position = camPos;
                _mainCam.transform.LookAt(_orbitTarget + new Vector3(1.2f, 0.4f, 0.5f));
            }
            else if (_isCapturingCamera)
            {
                RestoreCameraImmediate();
            }
        }

        private void SetViewmodelVisible(bool visible)
        {
            if (_vmRig == null) _vmRig = FindAnyObjectByType<ViewmodelRigController>();
            if (_vmRig == null) return;
            if (!visible)
            {
                _hiddenVmRenderers = _vmRig.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < _hiddenVmRenderers.Length; i++)
                {
                    if (_hiddenVmRenderers[i] != null) _hiddenVmRenderers[i].enabled = false;
                }
            }
            else if (_hiddenVmRenderers != null)
            {
                for (int i = 0; i < _hiddenVmRenderers.Length; i++)
                {
                    if (_hiddenVmRenderers[i] != null) _hiddenVmRenderers[i].enabled = true;
                }
                _hiddenVmRenderers = null;
            }
        }

        public void RestoreCameraImmediate()
        {
            if (!_isCapturingCamera) return;
            _isCapturingCamera = false;
            SetViewmodelVisible(true);
            if (_mainCam != null && _savedParent != null)
            {
                _mainCam.transform.SetParent(_savedParent, worldPositionStays: false);
                _mainCam.transform.localPosition = _savedLocalPos;
                _mainCam.transform.localRotation = _savedLocalRot;
            }
            if (_dayNight != null)
            {
                _dayNight.RestoreTime(Mathf.Max(1, _prevDay), _prevTime);
            }
        }

        private void OnDisable()
        {
            if (_isCapturingCamera) RestoreCameraImmediate();
        }
    }
}
