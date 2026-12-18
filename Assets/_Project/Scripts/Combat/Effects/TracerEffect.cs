using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>A short-lived bullet streak between muzzle and impact that fades out quickly.</summary>
    [RequireComponent(typeof(LineRenderer), typeof(PooledObject))]
    public sealed class TracerEffect : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float lifetime = 0.06f;
        [SerializeField] private Color color = new Color(1f, 0.85f, 0.55f, 0.9f);

        private LineRenderer _line;
        private PooledObject _pooled;
        private float _age;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _pooled = GetComponent<PooledObject>();
            _line.positionCount = 2;
            _line.useWorldSpace = true;
        }

        public void Play(Vector3 from, Vector3 to)
        {
            _line.SetPosition(0, from);
            _line.SetPosition(1, to);
            _age = 0f;
            Apply(0f);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = _age / lifetime;
            if (t >= 1f) { _pooled.Release(); return; }
            Apply(t);
        }

        private void Apply(float t)
        {
            var start = new Color(color.r, color.g, color.b, color.a * (1f - t));
            _line.startColor = start;
            _line.endColor = new Color(color.r, color.g, color.b, start.a * 0.25f);
        }
    }
}
