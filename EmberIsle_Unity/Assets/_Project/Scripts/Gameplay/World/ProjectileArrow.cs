using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class ProjectileArrow : MonoBehaviour
    {
        private float _damage;
        private ItemDataSO _ammoItem;
        private ComponentPool<ProjectileArrow> _pool;
        private float _lifeTimer;
        private Vector3 _velocity;
        private bool _active;

        public void Launch(Vector3 origin, Vector3 direction, float damage, ItemDataSO ammoItem, ComponentPool<ProjectileArrow> pool)
        {
            transform.position = origin;
            transform.rotation = Quaternion.LookRotation(direction);
            _velocity = direction.normalized * 34f;
            _damage = damage;
            _ammoItem = ammoItem;
            _pool = pool;
            _lifeTimer = 4.5f;
            _active = true;
        }

        private void Update()
        {
            if (!_active) return;

            float dt = Time.deltaTime;
            _lifeTimer -= dt;
            if (_lifeTimer <= 0f)
            {
                ReturnToPool();
                return;
            }

            Vector3 prev = transform.position;
            _velocity += Vector3.down * 9.8f * dt;
            Vector3 next = prev + _velocity * dt;
            Vector3 delta = next - prev;
            float dist = delta.magnitude;

            if (dist > 0.001f && Physics.Raycast(prev, delta / dist, out RaycastHit hit, dist))
            {
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    target.ApplyDamage(_damage, hit.point, hit.normal, _ammoItem);
                }
                ReturnToPool();
                return;
            }

            transform.position = next;
            if (_velocity.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(_velocity);
            }
        }

        private void ReturnToPool()
        {
            _active = false;
            if (_pool != null)
            {
                _pool.Return(this);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
