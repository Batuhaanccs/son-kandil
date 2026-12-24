using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A piece of the ceiling. A sign burns where it will land; whoever stands there is crushed, creatures too.</summary>
    [RequireComponent(typeof(PooledObject))]
    public sealed class FallingSlab : MonoBehaviour
    {
        [SerializeField] private Renderer sign;
        [SerializeField] private Transform body;
        [SerializeField] private PooledObject burst;
        [SerializeField] private SoundCue landCue;
        [Tooltip("Height it hangs at when the sign appears, if nothing is above.")]
        [SerializeField, Min(1)] private float drop = 24f;
        [SerializeField, Min(0)] private float restSeconds = 2.2f;
        [SerializeField] private LayerMask stone = 1 << 6;

        private static readonly int RadiusId = Shader.PropertyToID("_Radius"), WidthId = Shader.PropertyToID("_Width"), FillId = Shader.PropertyToID("_Fill"), FadeId = Shader.PropertyToID("_Fade");
        private MaterialPropertyBlock _block;
        private PooledObject _pooled;
        private JourneyContext _context;
        private Vector3 _spin;
        private int _attempt;
        private float _radius, _delay, _age, _damage, _from;
        private bool _down;

        private void Awake()
        {
            _pooled = GetComponent<PooledObject>();
            _block = new MaterialPropertyBlock();
        }

        public void Launch(JourneyContext context, float radius, float delay, float damage)
        {
            _context = context;
            _attempt = context.Attempt;
            _radius = radius;
            _delay = delay;
            _damage = damage;
            _age = 0f;
            _down = false;
            _spin = Random.onUnitSphere * Random.Range(60f, 190f);
            _from = Physics.Raycast(transform.position + Vector3.up, Vector3.up, out RaycastHit roof, drop, stone, QueryTriggerInteraction.Ignore) ? roof.distance : drop;
            body.localRotation = Random.rotation;
            sign.enabled = true;
            sign.transform.localScale = new Vector3(radius * 2.3f, radius * 2.3f, 1f);
            Pose();
        }

        private void Update()
        {
            if (_attempt != _context.Attempt) { _pooled.Release(); return; }
            _age += Time.deltaTime;
            if (!_down)
            {
                Pose();
                body.Rotate(_spin * Time.deltaTime, Space.World);
                if (_age >= _delay) Land();
            }
            else if (_age > _delay + restSeconds) _pooled.Release();
            else if (_age > _delay + restSeconds - .8f) body.localPosition += Vector3.down * (Time.deltaTime * 2.4f); // the floor takes it back
        }

        // Gravity: it covers most of the way in the last moments.
        private void Pose()
        {
            float k = Mathf.Clamp01(_age / _delay);
            body.localPosition = Vector3.up * Mathf.Lerp(_from, .5f, k * k);
            _block.SetFloat(RadiusId, .87f);
            _block.SetFloat(WidthId, .07f);
            _block.SetFloat(FillId, k);
            _block.SetFloat(FadeId, 1f);
            sign.SetPropertyBlock(_block);
        }

        private void Land()
        {
            _down = true;
            sign.enabled = false;
            Vector3 at = transform.position;
            _context.Effect(burst, at + Vector3.up * .2f, Quaternion.identity);
            _context.Play(landCue, at);
            _context.Shake(at, .9f);
            for (int i = _context.Fiends.Count - 1; i >= 0; i--)
            {
                Fiend f = _context.Fiends[i];
                Vector3 off = f.transform.position - at;
                if (off.y < 2f && off.y > -2f && new Vector2(off.x, off.z).magnitude < _radius)
                    f.Health.TakeDamage(new DamageInfo(f.Health.Max * .8f, DamageType.Melee, f.Muzzle, Vector3.down, gameObject));
            }
            Vector3 d = _context.Player.position - at;
            if (d.y < 2.5f && d.y > -2f && new Vector2(d.x, d.z).magnitude < _radius && !_context.IsSheltered(at))
                _context.HurtPlayer(new DamageInfo(_damage, DamageType.Melee, _context.PlayerChest, Vector3.down, gameObject));
        }
    }
}
