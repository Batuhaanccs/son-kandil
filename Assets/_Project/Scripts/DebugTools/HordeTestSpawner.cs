using SonKandil.AI.Horde;
using UnityEngine;

namespace SonKandil.DebugTools
{
    /// <summary>Temporary swarm source for testing until the wave system exists (G4).</summary>
    public sealed class HordeTestSpawner : MonoBehaviour
    {
        [SerializeField] private HordeManager horde;
        [SerializeField] private HordeAgent prefab;
        [SerializeField] private EnemyData data;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField, Min(0)] private float spawnRadius = 4f;
        [SerializeField, Min(0.01f)] private float spawnsPerSecond = 6f;
        [SerializeField, Min(0)] private int maxAlive = 120;
        [SerializeField] private bool spawnOnStart = true;

        private float _accumulator;
        public bool Spawning { get; set; }

        private void Start() => Spawning = spawnOnStart;

        private void Update()
        {
            if (!Spawning || spawnPoints.Length == 0) return;
            _accumulator += Time.deltaTime * spawnsPerSecond;
            while (_accumulator >= 1f && horde.AliveCount < maxAlive)
            {
                _accumulator -= 1f;
                Transform p = spawnPoints[Random.Range(0, spawnPoints.Length)];
                Vector2 offset = Random.insideUnitCircle * spawnRadius;
                horde.Spawn(prefab, data, p.position + new Vector3(offset.x, 0f, offset.y));
            }
            if (horde.AliveCount >= maxAlive) _accumulator = 0f;
        }

        /// <summary>Spawn a burst instantly (used by tests / profiling).</summary>
        public void Burst(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Transform p = spawnPoints[i % spawnPoints.Length];
                Vector2 offset = Random.insideUnitCircle * spawnRadius;
                horde.Spawn(prefab, data, p.position + new Vector3(offset.x, 0f, offset.y));
            }
        }
    }
}
