using UnityEngine;

namespace SonKandil.AI.Agents
{
    /// <summary>
    /// Flipbook for an elite's billboard sprite (same shader and atlas layout as the swarm).
    /// Walk speed scales the frame rate, so the animation follows the NavMeshAgent's speed.
    /// </summary>
    public sealed class BillboardSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private Renderer spriteRenderer;

        private static readonly int FrameId = Shader.PropertyToID("_Frame");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private MaterialPropertyBlock _block;
        private int[] _frames;
        private float _fps;
        private bool _loop;
        private float _time;
        private float _flashTimer;
        private float _lastFrame = -1f, _lastFlash = -1f;
        private Vector3 _restPosition, _restScale;

        /// <summary>Multiplier on fps for looping clips (set from movement speed).</summary>
        public float SpeedFactor { get; set; } = 1f;
        public bool Finished => !_loop && _frames != null && _time * _fps >= _frames.Length;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (spriteRenderer != null)
            {
                _restPosition = spriteRenderer.transform.localPosition;
                _restScale = spriteRenderer.transform.localScale;
            }
        }

        /// <summary>
        /// Body language without new frames: lift the sprite (jump arc) and squash it (crouch &lt; 1,
        /// stretch &gt; 1). Call with (0, 1) to reset.
        /// </summary>
        public void SetPose(float height, float squash)
        {
            if (spriteRenderer == null) return;
            Transform t = spriteRenderer.transform;
            // The quad is centred on its pivot: shift it so the feet stay on the ground when squashed.
            t.localPosition = _restPosition + Vector3.up * (height - _restPosition.y * (1f - squash));
            t.localScale = new Vector3(_restScale.x / Mathf.Sqrt(squash), _restScale.y * squash, _restScale.z);
        }

        public void Play(int[] frames, float fps, bool loop, bool restart = true)
        {
            if (!restart && frames == _frames) return;
            _frames = frames;
            _fps = fps;
            _loop = loop;
            _time = 0f;
        }

        public void Flash(float seconds = 0.08f) => _flashTimer = seconds;

        public void SetVisible(bool visible)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = visible;
        }

        // Resolve after the brains advance, including the frame a projectile launches.
        private void LateUpdate()
        {
            if (spriteRenderer == null || _frames == null || _frames.Length == 0) return;
            _time += Time.deltaTime * (_loop ? SpeedFactor : 1f);
            int i = Mathf.FloorToInt(_time * _fps);
            i = _loop ? i % _frames.Length : Mathf.Min(i, _frames.Length - 1);
            float frame = _frames[i];
            _flashTimer = Mathf.Max(0f, _flashTimer - Time.deltaTime);
            float flash = _flashTimer > 0f ? 1f : 0f;
            if (frame == _lastFrame && flash == _lastFlash) return;
            _lastFrame = frame;
            _lastFlash = flash;
            spriteRenderer.GetPropertyBlock(_block);
            _block.SetFloat(FrameId, frame);
            _block.SetFloat(FlashId, flash);
            spriteRenderer.SetPropertyBlock(_block);
        }
    }
}
