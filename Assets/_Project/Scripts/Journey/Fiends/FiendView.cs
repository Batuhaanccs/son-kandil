using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The 2D body: walk cycle tied to real ground speed, held poses, hit flash, reel glow, fire and dissolve.</summary>
    public sealed class FiendView : MonoBehaviour
    {
        [SerializeField] private Renderer sprite;
        [SerializeField] private ParticleSystem flames;
        [SerializeField] private ParticleSystem breath;
        [Tooltip("How much of the drawing a hit washes out. Low for big creatures that are hit without pause.")]
        [SerializeField, Range(0, 1)] private float flashStrength = .6f;

        private static readonly int FrameId = Shader.PropertyToID("_Frame"), FlashId = Shader.PropertyToID("_Flash"),
            DissolveId = Shader.PropertyToID("_Dissolve"), EyeId = Shader.PropertyToID("_EyeBoost");

        private MaterialPropertyBlock _block;
        private Fiend _me;
        private Transform _body;
        private Vector3 _rest;
        private float _phase, _flash, _dissolve, _burnUntil, _squash;
        private int _held = -1;
        private bool _glow;

        public void Initialise(Fiend me)
        {
            _me = me;
            _block = new MaterialPropertyBlock();
            _body = sprite.transform;
            _rest = _body.localPosition;
            _phase = Random.value * 4f;
            if (flames != null) flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public Renderer Drawing => sprite;

        /// <summary>The drawing is gone: torn to shards.</summary>
        public void Vanish()
        {
            sprite.enabled = false;
            if (flames != null) flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void Hold(int frame)
        {
            if (_held != frame) _squash = 1f;
            _held = frame;
        }

        public void Release() => _held = -1;
        public void Flash() => _flash = 1f;
        public void Glow(bool on) => _glow = on;
        public void Dissolve(float k) => _dissolve = Mathf.Clamp01(k);

        public void Burn(float seconds)
        {
            _burnUntil = Time.time + seconds;
            if (flames != null) flames.Play();
        }

        public void Breathe(Vector3 toward)
        {
            if (breath == null) return;
            breath.transform.rotation = Quaternion.LookRotation(toward - breath.transform.position);
            breath.Play();
        }

        private void LateUpdate()
        {
            if (_me == null) return;
            float dt = Time.deltaTime;
            FiendData data = _me.Data;
            float speed = _me.GroundVelocity.magnitude;
            _phase += speed * data.framesPerMetre * dt + (data.hover > 0f ? 5f * dt : 0f);
            int frame = _held >= 0 ? _held
                : speed > .15f || data.hover > 0f ? data.walkFrames[Mathf.FloorToInt(_phase) % data.walkFrames.Length]
                : data.walkFrames[0];

            // A small squash on every new pose gives the flat body weight.
            _squash = Mathf.MoveTowards(_squash, 0f, dt * 6f);
            float s = _squash * _squash * .09f;
            Vector3 size = Vector3.one;
            size.x += s;
            size.y -= s;
            float lift = 0f;
            if (data.hover > 0f) lift = _me.IsAlive ? data.hover + Mathf.Sin(Time.time * 2.3f + _rest.x + _phase * .1f) * .18f : Mathf.Max(0f, data.hover - _me.Machine.TimeInState * 7f);
            _body.parent.localScale = size;
            _body.parent.localPosition = new Vector3(0f, lift, 0f);

            _flash = Mathf.MoveTowards(_flash, 0f, dt * 9f);
            float pulse = _glow ? .22f + .2f * Mathf.Sin(Time.time * 14f) : 0f;
            if (flames != null && flames.isEmitting && (Time.time > _burnUntil || !_me.IsAlive)) flames.Stop();
            sprite.GetPropertyBlock(_block);
            _block.SetFloat(FrameId, frame);
            _block.SetFloat(FlashId, Mathf.Max(_flash * flashStrength, pulse));
            _block.SetFloat(DissolveId, _dissolve);
            _block.SetFloat(EyeId, _me.IsAlive ? _me.Fervor > 1f ? 2.2f : 1f : 0f);
            sprite.SetPropertyBlock(_block);
        }
    }
}
