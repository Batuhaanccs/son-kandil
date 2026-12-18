using UnityEngine;

namespace SonKandil.Core.Pooling
{
    /// <summary>Returns a pooled effect to its pool after a fixed lifetime.</summary>
    [RequireComponent(typeof(PooledObject))]
    public sealed class ReleaseAfterSeconds : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float lifetime = 1f;

        private PooledObject _pooled;
        private float _remaining;

        private void Awake() => _pooled = GetComponent<PooledObject>();
        private void OnEnable() => _remaining = lifetime;

        private void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) _pooled.Release();
        }
    }
}
