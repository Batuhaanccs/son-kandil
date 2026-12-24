using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The cold glow behind the lost ones. It goes out for good once the land under it lives.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class ColdLight : MonoBehaviour
    {
        [SerializeField] private LivingLand land;
        [SerializeField, Min(.1f)] private float seconds = 2.5f;
        [Tooltip("How alive its place must be before it gives up.")]
        [SerializeField, Range(0, 1)] private float yields = .4f;

        private Light _light;
        private float _power, _left = 1f;
        private bool _leaves;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _power = _light.intensity;
        }

        private void Update()
        {
            if (!_leaves)
            {
                _leaves = land.At(transform.position) > yields;
                return;
            }
            _left -= Time.deltaTime / seconds;
            _light.intensity = _power * Mathf.Max(0f, _left);
            if (_left <= 0f) gameObject.SetActive(false);
        }
    }
}
