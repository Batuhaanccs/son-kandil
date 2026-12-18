using System;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Building
{
    /// <summary>
    /// Shows how hurt the gate is without looking at its bar: bars bend at the first threshold and
    /// break at the second, the wood darkens, and every hit throws dust or sparks. Repairing above a
    /// threshold straightens the bars again. Pure presentation: it only listens to the gate's Health.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class GateDamageVisuals : MonoBehaviour
    {
        [Serializable]
        public struct BarDamage
        {
            public Transform bar;
            [Tooltip("1 = changes at the first threshold, 2 = at the second.")]
            [Range(1, 2)] public int stage;
            public Vector3 rotation;
            public Vector3 offset;
        }

        [Tooltip("Health fractions where stage 1 and stage 2 begin (descending).")]
        [SerializeField] private Vector2 thresholds = new Vector2(0.66f, 0.33f);
        [SerializeField] private BarDamage[] bars = Array.Empty<BarDamage>();

        [Header("Wood")]
        [SerializeField] private Renderer woodRenderer;
        [SerializeField] private Color[] stageTints = { Color.white, new Color(0.7f, 0.65f, 0.6f), new Color(0.4f, 0.35f, 0.32f) };

        [Header("Hit effects")]
        [SerializeField] private PrefabPool effectPool;
        [SerializeField] private PooledObject hitEffect;
        [SerializeField] private PooledObject stageBreakEffect;
        [Tooltip("At most one hit effect per this many seconds (a swarm hits many times a second).")]
        [SerializeField, Min(0)] private float hitEffectInterval = 0.12f;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField, Min(0)] private float stageBreakShake = 0.5f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Health _health;
        private Vector3[] _restPos;
        private Quaternion[] _restRot;
        private MaterialPropertyBlock _block;
        private int _stage = -1;
        private float _nextHitEffect;
        private bool _started;

        public int Stage => _stage;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _restPos = new Vector3[bars.Length];
            _restRot = new Quaternion[bars.Length];
            for (int i = 0; i < bars.Length; i++)
            {
                if (bars[i].bar == null) continue;
                _restPos[i] = bars[i].bar.localPosition;
                _restRot[i] = bars[i].bar.localRotation;
            }
            _block = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            _health.Changed += OnChanged;
            _health.Damaged += OnDamaged;
            if (_started) ApplyStage(StageFor(_health.Normalized), silent: true);
        }

        // Health sets its value in its own Awake, which may run after ours: read it only in Start.
        private void Start()
        {
            _started = true;
            ApplyStage(StageFor(_health.Normalized), silent: true);
        }

        private void OnDisable()
        {
            _health.Changed -= OnChanged;
            _health.Damaged -= OnDamaged;
        }

        private int StageFor(float fraction) => fraction > thresholds.x ? 0 : fraction > thresholds.y ? 1 : 2;

        private void OnChanged(float current, float max)
        {
            int stage = StageFor(max > 0f ? current / max : 0f);
            if (stage != _stage) ApplyStage(stage, silent: stage < _stage);
        }

        private void ApplyStage(int stage, bool silent)
        {
            _stage = stage;
            for (int i = 0; i < bars.Length; i++)
            {
                Transform t = bars[i].bar;
                if (t == null) continue;
                bool damaged = bars[i].stage <= stage;
                t.localPosition = damaged ? _restPos[i] + bars[i].offset : _restPos[i];
                t.localRotation = damaged ? _restRot[i] * Quaternion.Euler(bars[i].rotation) : _restRot[i];
            }

            if (woodRenderer != null && stageTints.Length > 0)
            {
                woodRenderer.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, stageTints[Mathf.Min(stage, stageTints.Length - 1)]);
                woodRenderer.SetPropertyBlock(_block);
            }

            if (silent || stage == 0) return;
            Vector3 center = transform.position;
            if (effectPool != null && stageBreakEffect != null)
                for (int k = -1; k <= 1; k++)
                    effectPool.Spawn(stageBreakEffect, center + transform.right * (k * 1.8f), Quaternion.LookRotation(-transform.forward));
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(center, stageBreakShake, global: false));
        }

        private void OnDamaged(DamageInfo info)
        {
            if (effectPool == null || hitEffect == null || Time.time < _nextHitEffect) return;
            _nextHitEffect = Time.time + hitEffectInterval;
            Vector3 normal = info.Direction.sqrMagnitude > 0.001f ? -info.Direction.normalized : -transform.forward;
            effectPool.Spawn(hitEffect, info.Point, Quaternion.LookRotation(normal));
        }
    }
}
