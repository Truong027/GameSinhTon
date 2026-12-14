using UnityEngine;

namespace EmberIsle.Gameplay
{
    public sealed class ProceduralCreatureAnimator : MonoBehaviour
    {
        [SerializeField] private Transform _torso;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _legFL;
        [SerializeField] private Transform _legFR;
        [SerializeField] private Transform _legBL;
        [SerializeField] private Transform _legBR;
        [SerializeField] private bool _isBipedStalker;

        private Vector3 _torsoBasePos;
        private Quaternion _torsoBaseRot;
        private Quaternion _headBaseRot;
        private float _gaitPhase;
        private float _attackTimer;
        private float _staggerTimer;
        private float _currentSpeed;

        public void Configure(
            Transform torso,
            Transform head,
            Transform legFL,
            Transform legFR,
            Transform legBL,
            Transform legBR,
            bool isBipedStalker)
        {
            _torso = torso;
            _head = head;
            _legFL = legFL;
            _legFR = legFR;
            _legBL = legBL;
            _legBR = legBR;
            _isBipedStalker = isBipedStalker;
        }

        private void Awake()
        {
            if (_torso != null)
            {
                _torsoBasePos = _torso.localPosition;
                _torsoBaseRot = _torso.localRotation;
            }
            if (_head != null)
            {
                _headBaseRot = _head.localRotation;
            }
            _gaitPhase = Random.Range(0f, 6.28f);
        }

        public void SetMoveSpeed(float speed) => _currentSpeed = Mathf.Max(0f, speed);
        public void TriggerAttackLunge() => _attackTimer = 0.42f;
        public void TriggerHitStagger() => _staggerTimer = 0.28f;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_attackTimer > 0f) _attackTimer = Mathf.Max(0f, _attackTimer - dt);
            if (_staggerTimer > 0f) _staggerTimer = Mathf.Max(0f, _staggerTimer - dt);

            float speedNorm = Mathf.Clamp01(_currentSpeed / 4.2f);
            float strideFreq = Mathf.Lerp(2.2f, 10.5f, speedNorm);
            _gaitPhase += dt * strideFreq;

            float swingAmp = Mathf.Lerp(2f, _isBipedStalker ? 38f : 34f, speedNorm);
            float legA = Mathf.Sin(_gaitPhase) * swingAmp;
            float legB = Mathf.Sin(_gaitPhase + Mathf.PI) * swingAmp;

            if (_isBipedStalker)
            {
                // Biped Shadow Stalker: legs stride opposite arms claw forward
                if (_legBL != null) _legBL.localRotation = Quaternion.Euler(legA, 0f, 0f);
                if (_legBR != null) _legBR.localRotation = Quaternion.Euler(legB, 0f, 0f);

                float attackReach = _attackTimer > 0f ? Mathf.Sin((_attackTimer / 0.42f) * Mathf.PI) * -68f : 0f;
                if (_legFL != null) _legFL.localRotation = Quaternion.Euler(legB * 0.7f - 18f + attackReach, 0f, 10f);
                if (_legFR != null) _legFR.localRotation = Quaternion.Euler(legA * 0.7f - 18f + attackReach, 0f, -10f);
            }
            else
            {
                // Quadruped Wild Boar diagonal trot/gallop
                if (_legFL != null) _legFL.localRotation = Quaternion.Euler(legA, 0f, 0f);
                if (_legBR != null) _legBR.localRotation = Quaternion.Euler(legA, 0f, 0f);
                if (_legFR != null) _legFR.localRotation = Quaternion.Euler(legB, 0f, 0f);
                if (_legBL != null) _legBL.localRotation = Quaternion.Euler(legB, 0f, 0f);
            }

            // Torso bob + breathing + attack lunge + hit recoil
            if (_torso != null)
            {
                float breath = Mathf.Sin(Time.time * 2.6f) * 0.025f;
                float bounce = Mathf.Abs(Mathf.Sin(_gaitPhase)) * 0.06f * speedNorm;
                float lungeZ = _attackTimer > 0f ? Mathf.Sin((_attackTimer / 0.42f) * Mathf.PI) * 0.35f : 0f;
                float staggerPitch = _staggerTimer > 0f ? Mathf.Sin((_staggerTimer / 0.28f) * Mathf.PI) * -22f : 0f;
                float runPitch = speedNorm * (_isBipedStalker ? 14f : 5f);

                _torso.localPosition = _torsoBasePos + new Vector3(0f, breath + bounce, lungeZ);
                _torso.localRotation = _torsoBaseRot * Quaternion.Euler(runPitch + staggerPitch, 0f, Mathf.Cos(_gaitPhase) * 3.5f * speedNorm);
            }

            if (_head != null)
            {
                float headNod = Mathf.Sin(_gaitPhase * 2f) * 4f * speedNorm + Mathf.Sin(Time.time * 1.9f) * 3f;
                float goreUp = _attackTimer > 0f ? Mathf.Sin((_attackTimer / 0.42f) * Mathf.PI) * -26f : 0f;
                _head.localRotation = _headBaseRot * Quaternion.Euler(headNod + goreUp, 0f, 0f);
            }
        }
    }
}
