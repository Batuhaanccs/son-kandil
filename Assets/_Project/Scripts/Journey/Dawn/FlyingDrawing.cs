using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A drawing that flies along a line through the sky once: the cranes, and Umay herself.</summary>
    public sealed class FlyingDrawing : MonoBehaviour
    {
        [SerializeField] private Renderer drawing;
        [SerializeField] private Road road = new();
        [SerializeField, Min(.1f)] private float seconds = 12f;
        [Tooltip("How the way is covered over time: slow in the middle lets the eye follow.")]
        [SerializeField] private AnimationCurve pace = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        [SerializeField] private int[] frames = { 0, 1, 2, 3 };
        [SerializeField, Min(0)] private float framesPerSecond = 7f;
        [SerializeField, Min(0)] private float bob = .3f;
        [Tooltip("It appears and leaves as light.")]
        [SerializeField] private bool dissolves;

        private static readonly int FrameId = Shader.PropertyToID("_Frame"), DissolveId = Shader.PropertyToID("_Dissolve"), FlipId = Shader.PropertyToID("_Flip");
        private MaterialPropertyBlock _block;
        private float _t = -1f, _phase;
        private Camera _eye;

        public bool IsFlying => _t >= 0f && _t < 1f;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _phase = Random.value * 4f;
            drawing.enabled = false;
        }

        public void Fly()
        {
            _t = 0f;
            _eye = Camera.main;
            drawing.enabled = true;
            Pose();
        }

        private void Update()
        {
            if (!IsFlying) return;
            _t += Time.deltaTime / seconds;
            if (_t >= 1f) drawing.enabled = false;
            else Pose();
        }

        private void Pose()
        {
            Vector3 at = road.At(pace.Evaluate(_t) * road.Length, out Vector3 along);
            transform.position = at + Vector3.up * (Mathf.Sin(Time.time * 1.3f + _phase) * bob);
            drawing.GetPropertyBlock(_block);
            _block.SetFloat(FrameId, frames[Mathf.FloorToInt(Time.time * framesPerSecond + _phase) % frames.Length]);
            // Drawn flying to the right.
            if (!dissolves && _eye != null) _block.SetFloat(FlipId, Vector3.Dot(_eye.transform.right, along) < 0f ? 1f : 0f);
            _block.SetFloat(DissolveId, dissolves ? Mathf.Max(1f - _t * 9f, (_t - .9f) * 10f, 0f) : 0f);
            drawing.SetPropertyBlock(_block);
        }
    }
}
