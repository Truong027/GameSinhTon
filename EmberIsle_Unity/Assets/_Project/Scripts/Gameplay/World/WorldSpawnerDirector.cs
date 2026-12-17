using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class WorldSpawnerDirector : MonoBehaviour
    {
        [SerializeField] private GameObject _stalkerPrefab;
        [SerializeField] private GameObject _boarPrefab;
        [SerializeField] private float _spawnInterval = 14f;

        private readonly List<GameObject> _activeStalkers = new List<GameObject>(8);
        private DayNightController _dayNight;
        private GameSessionManager _session;
        private PlayerSurvivalController _player;
        private WorldExplorationManager _exploration;
        private float _timer;

        public void Configure(GameObject stalkerPrefab, GameObject boarPrefab)
        {
            _stalkerPrefab = stalkerPrefab;
            _boarPrefab = boarPrefab;
        }

        private void Awake()
        {
            _dayNight = FindAnyObjectByType<DayNightController>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _exploration = FindAnyObjectByType<WorldExplorationManager>();
        }

        private void Update()
        {
            if (_session != null && _session.IsPaused) return;
            if (_session != null && _session.ActiveMode != null && !_session.ActiveMode.spawnNightStalkers) return;
            if (_dayNight == null || !_dayNight.IsNight || _stalkerPrefab == null || _player == null) return;

            for (int i = _activeStalkers.Count - 1; i >= 0; i--)
            {
                if (_activeStalkers[i] == null) _activeStalkers.RemoveAt(i);
            }

            int cap = _dayNight.IsBloodMoon ? 6 : 3;
            if (_exploration != null && _exploration.CurrentRegion == RegionId.AshenCaldera) cap += 2;
            if (_activeStalkers.Count >= cap) return;

            _timer += Time.deltaTime;
            if (_timer >= _spawnInterval)
            {
                _timer = 0f;
                SpawnStalkerNearPlayer();
            }
        }

        private void SpawnStalkerNearPlayer()
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(15f, 22f);
            Vector3 candidate = _player.transform.position + new Vector3(Mathf.Cos(angle) * radius, 12f, Mathf.Sin(angle) * radius);
            if (Physics.Raycast(candidate, Vector3.down, out RaycastHit hit, 30f))
            {
                GameObject go = Instantiate(_stalkerPrefab, hit.point + Vector3.up * 0.2f, Quaternion.identity);
                _activeStalkers.Add(go);
            }
        }
    }
}
