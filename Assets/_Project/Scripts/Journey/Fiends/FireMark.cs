using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A sign burns on the floor, fills up, then bursts. Whoever still stands on it is hurt.</summary>
    [RequireComponent(typeof(PooledObject))]
    public sealed class FireMark : MonoBehaviour
    {
        [SerializeField] private Renderer drawing;
        [SerializeField] private PooledObject burst;
        [SerializeField] private SoundCue burstCue;

        private static readonly int RadiusId = Shader.PropertyToID("_Radius"), WidthId = Shader.PropertyToID("_Width"), FillId = Shader.PropertyToID("_Fill"), FadeId = Shader.PropertyToID("_Fade");
        private MaterialPropertyBlock _block;
        private PooledObject _pooled;
        private JourneyContext _context;
        private GameObject _owner;
        private int _attempt;
        private float _radius, _delay, _age, _damage;

        private void Awake()
        {
            _pooled = GetComponent<PooledObject>();
            _block = new MaterialPropertyBlock();
        }

        public void Launch(JourneyContext context, GameObject owner, float radius, float delay, float damage)
        {
            _context = context;
            _owner = owner;
            _attempt = context.Attempt;
            _radius = radius;
            _delay = delay;
            _damage = damage;
            _age = 0f;
            drawing.transform.localScale = new Vector3(radius * 2.3f, radius * 2.3f, 1f);
            Draw();
        }

        /// <summary>The blow it announced will not come. A mark that has burst or serves someone else by now is left alone.</summary>
        public void Cancel(GameObject owner)
        {
            if (isActiveAndEnabled && _owner == owner && _age < _delay) _pooled.Release();
        }

        private void Update()
        {
            if (_attempt != _context.Attempt) { _pooled.Release(); return; }
            _age += Time.deltaTime;
            if (_age < _delay) { Draw(); return; }
            _context.Effect(burst, transform.position + Vector3.up * .2f, Quaternion.identity);
            _context.Play(burstCue, transform.position, .6f);
            _context.Shake(transform.position, .6f);
            Vector3 d = _context.Player.position - transform.position;
            if (d.y < 3f && d.y > -2f && new Vector2(d.x, d.z).magnitude <= _radius && !_context.IsSheltered(transform.position))
                _context.HurtPlayer(new DamageInfo(_damage, DamageType.Fire, _context.PlayerChest, Vector3.up, _owner));
            _pooled.Release();
        }

        private void Draw()
        {
            _block.SetFloat(RadiusId, .87f);
            _block.SetFloat(WidthId, .07f);
            _block.SetFloat(FillId, Mathf.Clamp01(_age / _delay));
            _block.SetFloat(FadeId, 1f);
            drawing.SetPropertyBlock(_block);
        }
    }
}
