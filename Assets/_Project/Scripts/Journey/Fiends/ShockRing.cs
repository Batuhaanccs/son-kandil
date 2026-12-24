using SonKandil.Combat;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A ring of fire that runs outward along the floor. Jumping over it is the answer.</summary>
    [RequireComponent(typeof(PooledObject))]
    public sealed class ShockRing : MonoBehaviour
    {
        [SerializeField] private Renderer drawing;
        [SerializeField, Min(.1f)] private float halfWidth = .75f;
        [Tooltip("Feet higher than this above the ring are safe.")]
        [SerializeField, Min(.1f)] private float height = .75f;

        private static readonly int RadiusId = Shader.PropertyToID("_Radius"), WidthId = Shader.PropertyToID("_Width"), FillId = Shader.PropertyToID("_Fill"), FadeId = Shader.PropertyToID("_Fade");
        private MaterialPropertyBlock _block;
        private PooledObject _pooled;
        private JourneyContext _context;
        private GameObject _owner;
        private int _attempt;
        private float _radius, _reach, _speed, _damage;
        private bool _hit;

        private void Awake()
        {
            _pooled = GetComponent<PooledObject>();
            _block = new MaterialPropertyBlock();
        }

        public void Launch(JourneyContext context, GameObject owner, float reach, float speed, float damage)
        {
            _context = context;
            _owner = owner;
            _attempt = context.Attempt;
            _reach = reach;
            _speed = speed;
            _damage = damage;
            _radius = .5f;
            _hit = false;
            drawing.transform.localScale = new Vector3(reach * 2f, reach * 2f, 1f);
            Draw();
        }

        private void Update()
        {
            if (_attempt != _context.Attempt) { _pooled.Release(); return; }
            float before = _radius;
            _radius += _speed * Time.deltaTime;
            if (!_hit) Burn(before);
            if (_radius >= _reach) { _pooled.Release(); return; }
            Draw();
        }

        // Checks the whole band crossed this frame, so a stutter cannot carry the ring past anyone.
        private void Burn(float before)
        {
            Vector3 d = _context.Player.position - transform.position;
            float far = new Vector2(d.x, d.z).magnitude;
            if (d.y > height || d.y < -2f || far < before - halfWidth || far > _radius + halfWidth) return;
            _hit = true; // it passes only once, whether or not stone took the heat
            if (_context.IsSheltered(transform.position)) return;
            _context.HurtPlayer(new DamageInfo(_damage, DamageType.Fire, _context.PlayerChest, d.normalized, _owner));
        }

        private void Draw()
        {
            _block.SetFloat(RadiusId, _radius / _reach);
            _block.SetFloat(WidthId, halfWidth / _reach);
            _block.SetFloat(FillId, 0f);
            _block.SetFloat(FadeId, Mathf.Clamp01((_reach - _radius) / (_reach * .2f)));
            drawing.SetPropertyBlock(_block);
        }
    }
}
