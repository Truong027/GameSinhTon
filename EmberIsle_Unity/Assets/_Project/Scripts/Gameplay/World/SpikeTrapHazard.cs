using UnityEngine;

namespace EmberIsle.Gameplay
{
    public sealed class SpikeTrapHazard : MonoBehaviour
    {
        [SerializeField] private float _damagePerTrigger = 28f;
        private float _cooldown;

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
        }

        private void OnTriggerStay(Collider other)
        {
            if (_cooldown > 0f) return;
            NightCreatureAI creature = other.GetComponentInParent<NightCreatureAI>();
            if (creature != null && creature.IsAlive)
            {
                creature.ApplyDamage(_damagePerTrigger, other.transform.position, Vector3.up, null);
                _cooldown = 1.1f;
            }
        }
    }
}
