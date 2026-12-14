using UnityEngine;

namespace EmberIsle.Gameplay
{
    public sealed class WindSwayAnimation : MonoBehaviour
    {
        [SerializeField] private float _swayAngle = 2.2f;
        [SerializeField] private float _swaySpeed = 1.15f;

        private Quaternion _baseRotation;
        private float _phase;
        private bool _paused;

        public void Configure(float swayAngle, float swaySpeed)
        {
            _swayAngle = swayAngle;
            _swaySpeed = swaySpeed;
        }

        public void SetPaused(bool paused) => _paused = paused;

        private void Awake()
        {
            _baseRotation = transform.localRotation;
            _phase = (transform.position.x * 0.37f + transform.position.z * 0.53f);
        }

        private void Update()
        {
            if (_paused) return;
            float t = Time.time * _swaySpeed + _phase;
            float rx = Mathf.Sin(t) * _swayAngle;
            float rz = Mathf.Cos(t * 0.82f + 0.7f) * (_swayAngle * 0.75f);
            transform.localRotation = _baseRotation * Quaternion.Euler(rx, 0f, rz);
        }
    }
}
