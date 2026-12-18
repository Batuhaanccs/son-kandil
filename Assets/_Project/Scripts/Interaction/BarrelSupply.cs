using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>Where bought powder kegs appear (next to the market stall), with the scene references they need.</summary>
    public sealed class BarrelSupply : MonoBehaviour
    {
        [SerializeField] private ExplosiveBarrel barrelPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private PrefabPool effectPool;

        public bool Spawn()
        {
            if (barrelPrefab == null || spawnPoint == null) return false;
            Vector3 jitter = new Vector3(Random.Range(-0.6f, 0.6f), 0.2f, Random.Range(-0.6f, 0.6f));
            ExplosiveBarrel b = Instantiate(barrelPrefab, spawnPoint.position + jitter, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            b.Initialise(effectPool);
            return true;
        }
    }
}
