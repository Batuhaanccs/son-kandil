using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A light that flares and dies with a one-shot effect, then hands the effect back to its pool.</summary>
    [RequireComponent(typeof(PooledObject))]
    public sealed class TimedFlash : MonoBehaviour
    {
        [SerializeField] private Light flash;
        [SerializeField, Min(.05f)] private float seconds = .8f;
        private float _peak, _age;

        private void Awake() => _peak = flash != null ? flash.intensity : 0f;
        private void OnEnable() => _age = 0f;

        private void Update()
        {
            _age += Time.deltaTime;
            float k = Mathf.Clamp01(1f - _age / (seconds * .6f));
            if (flash != null) flash.intensity = _peak * k * k;
            if (_age >= seconds) GetComponent<PooledObject>().Release();
        }
    }
}
