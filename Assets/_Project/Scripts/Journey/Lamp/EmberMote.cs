using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A living ember: pops out of a fallen creature, hangs for a moment, then flies to the kandil.</summary>
    [RequireComponent(typeof(PooledObject))]
    public sealed class EmberMote : MonoBehaviour
    {
        [SerializeField, Min(0)] private float popSpeed = 4.5f;
        [SerializeField, Min(0)] private float hangSeconds = .35f;
        [SerializeField, Min(1)] private float pull = 38f;
        [SerializeField, Min(1)] private float reach = 16f;
        [SerializeField, Min(1)] private float lifetime = 14f;
        [SerializeField] private TrailRenderer trail;

        private JourneyContext _context;
        private HandLamp _lamp;
        private int _attempt;
        private PooledObject _pooled;
        private Vector3 _velocity;
        private float _age, _flame;

        private void Awake() => _pooled = GetComponent<PooledObject>();

        public void Launch(JourneyContext context, HandLamp lamp, float flame)
        {
            _context = context;
            _attempt = context.Attempt;
            _lamp = lamp;
            _flame = flame;
            _age = Random.Range(-.15f, 0f);
            Vector2 r = Random.insideUnitCircle;
            _velocity = new Vector3(r.x, 1.1f, r.y) * popSpeed;
            if (trail != null) trail.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > lifetime || _attempt != _context.Attempt) { _pooled.Release(); return; }
            Vector3 to = _lamp.transform.position - transform.position;
            if (_age > hangSeconds && to.sqrMagnitude < reach * reach)
            {
                _velocity = Vector3.MoveTowards(_velocity, to.normalized * (10f + _age * 9f), pull * 2f * dt);
                if (to.sqrMagnitude < .5f)
                {
                    _lamp.Feed(_flame);
                    _pooled.Release();
                    return;
                }
            }
            else _velocity = Vector3.Lerp(_velocity, Vector3.up * .15f, 1f - Mathf.Exp(-4f * dt));
            transform.position += _velocity * dt;
        }
    }
}
