using System;
using SonKandil.Core.Audio;
using SonKandil.Core.GameFlow;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// Gatehouse boiling pitch cauldron mounted over the south machicolation grate. Press E to tip
    /// the iron vat and pour blazing pitch straight down onto enemies hammering the main gate,
    /// igniting <see cref="pitchPool"/> for several seconds before the coals reheat the next batch.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PitchCauldron : MonoBehaviour, IInteractable, IAnchoredInteractable
    {
        [Header("References")]
        [SerializeField] private PitchPool pitchPool;
        [SerializeField] private Transform tiltPivot;
        [SerializeField] private Light emberLight;
        [SerializeField] private ParticleSystem pourStream;
        [SerializeField] private ParticleSystem heatSmoke;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private SoundEventChannel soundChannel;
        [SerializeField] private SoundCue pourCue;

        [Header("Tuning")]
        [SerializeField, Min(5f)] private float cooldownSeconds = 28f;
        [SerializeField, Min(0.2f)] private float pourDuration = 1.6f;
        [SerializeField, Min(15f)] private float tiltAngle = 72f;
        [SerializeField] private float promptHeight = 1.15f;

        /// <summary>Raised when the player tips the boiling pitch cauldron.</summary>
        public static event Action<Vector3> AnyCauldronPoured;

        private float _cooldownRemaining;
        private float _pourTimer = -1f;
        private bool _poolIgnited;
        private Quaternion _restRot = Quaternion.identity;

        public bool IsReady => _cooldownRemaining <= 0f && _pourTimer < 0f;
        public bool CanInteract => IsReady;
        public float HoldDuration => 0f;
        public bool RepeatHold => false;
        public string Prompt => IsReady
            ? "Zift kazanını devir\nKapı önüne alevli zift döker"
            : $"Zift ısınıyor · {Mathf.CeilToInt(_cooldownRemaining)} sn";

        private void Awake()
        {
            if (tiltPivot != null) _restRot = tiltPivot.localRotation;
        }

        private void OnEnable()
        {
            if (stateChannel != null) stateChannel.Raised += OnStateChanged;
        }

        private void OnDisable()
        {
            if (stateChannel != null) stateChannel.Raised -= OnStateChanged;
        }

        private void OnStateChanged(GameStateChange c)
        {
            if (c.Paused || c.Previous == c.Current) return;
            if (c.Current == GameState.Night || c.Current == GameState.Prep)
            {
                _cooldownRemaining = 0f;
                _pourTimer = -1f;
                if (tiltPivot != null) tiltPivot.localRotation = _restRot;
                if (pitchPool != null && c.Current == GameState.Prep) pitchPool.Extinguish();
            }
        }

        public Vector3 PromptAnchor(Vector3 viewPoint) => transform.position + Vector3.up * promptHeight;

        public void Interact()
        {
            if (!IsReady) return;
            _pourTimer = 0f;
            _poolIgnited = false;
            _cooldownRemaining = cooldownSeconds;
            if (pourStream != null) pourStream.Play(true);
            if (soundChannel != null && pourCue != null)
                soundChannel.Play(pourCue, transform.position, 1f);
            AnyCauldronPoured?.Invoke(transform.position);
        }

        public void CompleteHold() { }

        private void Update()
        {
            if (_pourTimer >= 0f)
            {
                _pourTimer += Time.deltaTime;
                float u = Mathf.Clamp01(_pourTimer / Mathf.Max(0.2f, pourDuration));
                // Smooth forward tip toward south (-Z) then settle back.
                float angle = Mathf.Sin(u * Mathf.PI) * tiltAngle;
                if (tiltPivot != null)
                    tiltPivot.localRotation = _restRot * Quaternion.Euler(-angle, 0f, 0f);
                if (!_poolIgnited && u >= 0.32f)
                {
                    _poolIgnited = true;
                    if (pitchPool != null) pitchPool.Ignite();
                }
                if (u >= 1f)
                {
                    _pourTimer = -1f;
                    if (tiltPivot != null) tiltPivot.localRotation = _restRot;
                    if (pourStream != null) pourStream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
            else if (_cooldownRemaining > 0f)
            {
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - Time.deltaTime);
            }

            if (emberLight != null)
            {
                float heat = IsReady ? 1f : 1f - Mathf.Clamp01(_cooldownRemaining / Mathf.Max(1f, cooldownSeconds));
                float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * 7.5f);
                emberLight.intensity = Mathf.Lerp(0.8f, 4.2f, heat) * pulse;
            }
            if (heatSmoke != null)
            {
                var em = heatSmoke.emission;
                em.rateOverTime = IsReady ? 10f : 3f;
            }
        }
    }
}
