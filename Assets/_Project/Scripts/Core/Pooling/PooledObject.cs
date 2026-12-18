using UnityEngine;
using UnityEngine.Pool;

namespace SonKandil.Core.Pooling
{
    /// <summary>
    /// Marks a prefab as poolable. Call <see cref="Release"/> instead of Destroy; if the object
    /// was not spawned from a pool it is destroyed as a fallback.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PooledObject : MonoBehaviour
    {
        internal IObjectPool<PooledObject> Pool;
        internal bool IsInPool;

        public void Release()
        {
            if (IsInPool) return;
            if (Pool != null) Pool.Release(this);
            else Destroy(gameObject);
        }
    }
}
