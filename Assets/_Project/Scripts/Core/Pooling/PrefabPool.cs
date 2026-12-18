using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace SonKandil.Core.Pooling
{
    /// <summary>
    /// Scene-level pool registry keyed by prefab. Systems get a reference to it through the
    /// Inspector and call <see cref="Spawn"/>; one pool per prefab is created lazily.
    /// Used for impacts, tracers, damage numbers and (later) horde enemies.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrefabPool : MonoBehaviour
    {
        [SerializeField, Min(1)] private int defaultCapacity = 16;
        [SerializeField, Min(1)] private int maxSizePerPrefab = 256;

        private readonly Dictionary<PooledObject, ObjectPool<PooledObject>> _pools = new();

        public PooledObject Spawn(PooledObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            if (!_pools.TryGetValue(prefab, out var pool))
            {
                pool = CreatePool(prefab);
                _pools.Add(prefab, pool);
            }

            PooledObject instance = pool.Get();
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.gameObject.SetActive(true);
            return instance;
        }

        public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            if (prefab == null) return null;
            var pooled = prefab.GetComponent<PooledObject>();
            if (pooled == null)
            {
                Debug.LogError($"{prefab.name} has no {nameof(PooledObject)} component.", prefab);
                return null;
            }
            return Spawn(pooled, position, rotation).GetComponent<T>();
        }

        private ObjectPool<PooledObject> CreatePool(PooledObject prefab)
        {
            var parent = new GameObject($"Pool_{prefab.name}").transform;
            parent.SetParent(transform, false);

            ObjectPool<PooledObject> pool = null;
            pool = new ObjectPool<PooledObject>(
                createFunc: () =>
                {
                    var obj = Instantiate(prefab, parent);
                    obj.gameObject.SetActive(false);
                    obj.Pool = pool;
                    return obj;
                },
                actionOnGet: obj => obj.IsInPool = false,
                actionOnRelease: obj =>
                {
                    obj.IsInPool = true;
                    obj.gameObject.SetActive(false);
                },
                actionOnDestroy: obj => { if (obj != null) Destroy(obj.gameObject); },
                collectionCheck: false,
                defaultCapacity: defaultCapacity,
                maxSize: maxSizePerPrefab);
            return pool;
        }
    }
}
