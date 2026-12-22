using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// A creature torn apart: every shard shows its own piece of the drawing, flies off, bounces once or
    /// twice, lies still and burns away. The pieces are cut in the sprite shader, so any creature can break.
    /// </summary>
    [RequireComponent(typeof(PooledObject))]
    public sealed class FiendShards : MonoBehaviour
    {
        [SerializeField] private Renderer[] pieces = System.Array.Empty<Renderer>();
        [Tooltip("Middle of each piece on the drawing. Must match the cuts in the sprite shader.")]
        [SerializeField] private Vector2[] middles = System.Array.Empty<Vector2>();
        [SerializeField, Min(0)] private float outward = 4.2f, upward = 4.6f, along = 6.5f, gravity = 19f, spin = 9f;
        [SerializeField, Range(0, 1)] private float bounce = .32f;
        [SerializeField, Min(0)] private float restSeconds = 4f, burnSeconds = .9f;
        [Tooltip("How long the torn edges keep glowing like embers.")]
        [SerializeField, Min(.1f)] private float glowSeconds = 1.7f;
        [SerializeField] private LayerMask ground = 1 << 6;

        private static readonly int FrameId = Shader.PropertyToID("_Frame"), DissolveId = Shader.PropertyToID("_Dissolve"),
            ShardId = Shader.PropertyToID("_Shard"), EyeId = Shader.PropertyToID("_EyeBoost"), FlashId = Shader.PropertyToID("_Flash");

        private MaterialPropertyBlock _block;
        private Vector3[] _velocity;
        private float[] _roll, _turn, _floor, _half;
        private PooledObject _pooled;
        private float _age, _frame;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _velocity = new Vector3[pieces.Length];
            _roll = new float[pieces.Length];
            _turn = new float[pieces.Length];
            _floor = new float[pieces.Length];
            _half = new float[pieces.Length];
            _pooled = GetComponent<PooledObject>();
        }

        /// <summary>Takes over the creature's drawing at the moment of its death.</summary>
        public void Break(Renderer drawing, int frame, Vector3 blow, Vector3 eye)
        {
            _age = 0f;
            _frame = frame;
            Vector3 size = drawing.transform.lossyScale, middle = drawing.transform.position;
            Vector3 toEye = Vector3.ProjectOnPlane(eye - middle, Vector3.up).normalized;
            // The same axis the sprite shader uses to face the viewer.
            var right = new Vector3(toEye.z, 0f, -toEye.x);
            blow.y = 0f;
            blow = Vector3.ClampMagnitude(blow, 1f);
            for (int i = 0; i < pieces.Length; i++)
            {
                Vector2 from = middles[i] - Vector2.one * .5f;
                Vector3 at = middle + right * (from.x * size.x) + Vector3.up * (from.y * size.y);
                pieces[i].sharedMaterial = drawing.sharedMaterial;
                pieces[i].transform.SetPositionAndRotation(at, Quaternion.identity);
                pieces[i].transform.localScale = size;
                _velocity[i] = right * (from.x * 2f * outward + Random.Range(-1f, 1f)) + blow * (along * Random.Range(.5f, 1.2f)) +
                    toEye * Random.Range(-1.5f, 1.5f) + Vector3.up * (upward * Random.Range(.45f, 1.15f) + from.y * 3f);
                _roll[i] = 0f;
                _turn[i] = Random.Range(-spin, spin);
                _half[i] = size.y * .09f;
                _floor[i] = Physics.Raycast(at + Vector3.up * .3f, Vector3.down, out RaycastHit hit, 30f, ground, QueryTriggerInteraction.Ignore) ? hit.point.y : at.y - 30f;
                Show(i, 0f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            float burn = Mathf.Clamp01((_age - restSeconds) / burnSeconds);
            for (int i = 0; i < pieces.Length; i++)
            {
                if (_velocity[i] != Vector3.zero) Fly(i, dt);
                Show(i, burn);
            }
            if (burn >= 1f) _pooled.Release();
        }

        private void Fly(int i, float dt)
        {
            Transform piece = pieces[i].transform;
            Vector3 at = piece.position, step = _velocity[i] * dt;
            var flat = new Vector3(step.x, 0f, step.z);
            if (flat.sqrMagnitude > 1e-6f && Physics.Raycast(at, flat, out RaycastHit wall, flat.magnitude + _half[i], ground, QueryTriggerInteraction.Ignore))
            {
                Vector3 back = Vector3.Reflect(_velocity[i], wall.normal) * .4f;
                _velocity[i] = back;
                step = back * dt;
            }
            _velocity[i] += Vector3.down * (gravity * dt);
            at += step;
            _roll[i] += _turn[i] * dt;
            if (at.y <= _floor[i] + _half[i] && _velocity[i].y < 0f)
            {
                // The floor may have changed under it since it left.
                if (Physics.Raycast(at + Vector3.up, Vector3.down, out RaycastHit hit, 6f, ground, QueryTriggerInteraction.Ignore)) _floor[i] = hit.point.y;
                if (at.y <= _floor[i] + _half[i])
                {
                    at.y = _floor[i] + _half[i];
                    _velocity[i] = new Vector3(_velocity[i].x * .5f, -_velocity[i].y * bounce, _velocity[i].z * .5f);
                    _turn[i] *= .4f;
                    if (_velocity[i].sqrMagnitude < .8f) _velocity[i] = Vector3.zero;
                }
            }
            piece.position = at;
        }

        private void Show(int i, float burn)
        {
            _block.SetFloat(FrameId, _frame);
            _block.SetFloat(DissolveId, burn);
            _block.SetFloat(EyeId, 0f);
            _block.SetFloat(FlashId, Mathf.Clamp01(.6f - _age * 3f));
            _block.SetVector(ShardId, new Vector4(middles[i].x, middles[i].y, _roll[i], i + 1 + .98f * Mathf.Clamp01(1f - _age / glowSeconds)));
            pieces[i].SetPropertyBlock(_block);
        }
    }
}
