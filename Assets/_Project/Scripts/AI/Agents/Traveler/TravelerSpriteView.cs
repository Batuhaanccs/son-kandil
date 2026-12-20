using SonKandil.Core.Runtime;
using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    [RequireComponent(typeof(TravelerBrain))]
    public sealed class TravelerSpriteView : MonoBehaviour
    {
        [SerializeField] private Renderer spriteRenderer;
        [SerializeField] private TransformAnchor viewer;
        [SerializeField, Min(1)] private int columns = 4;
        [SerializeField, Min(2)] private int rows = 4;
        [SerializeField] private int idle;
        [SerializeField] private int[] walk = { 1, 2, 3, 4 };
        [SerializeField] private int[] run = { 5, 6 };
        [SerializeField] private int cower = 7;
        [SerializeField, Min(0)] private float idleThreshold = 0.1f;
        [SerializeField, Min(0)] private float framesPerMetre = 3f;
        private static readonly int Frame = Shader.PropertyToID("_Frame");
        private static readonly int Grid = Shader.PropertyToID("_Frames");
        private MaterialPropertyBlock _block;
        private TravelerBrain _brain;
        private float _phase;
        private int _last = -1;

        // Morning guests borrow the same atlas and cadence without duplicating the rescue actor.
        internal Renderer Sprite => spriteRenderer;
        internal int WalkFrame(float distance, bool moving, bool back)
        {
            int pose = moving && walk != null && walk.Length > 0
                ? walk[Mathf.FloorToInt(distance * framesPerMetre) % walk.Length] : idle;
            return AtlasFrame(pose, back);
        }

        private int AtlasFrame(int pose, bool back)
        {
            int count = columns * rows / 2;
            return Mathf.Clamp(pose, 0, count - 1) + (back ? count : 0);
        }

        private void Awake()
        {
            TryGetComponent(out _brain);
            _block = new MaterialPropertyBlock();
        }

        private void Start()
        {
            if (spriteRenderer != null && _brain.Profile != null && _brain.Profile.spriteMaterial != null)
                spriteRenderer.sharedMaterial = _brain.Profile.spriteMaterial;
        }

        private void LateUpdate()
        {
            if (spriteRenderer == null || _brain.Context == null) return;
            // Carried: navigation is off, so the agent has no velocity to read.
            float speed = _brain.IsCarried ? 0f : _brain.Motor.Velocity.magnitude;
            int pose = idle;
            if (_brain.IsCowering) pose = cower;
            else if (speed > idleThreshold)
            {
                _phase += Time.deltaTime * speed * framesPerMetre;
                int[] sequence = speed > (_brain.Data.walkSpeed + _brain.Data.runSpeed) * 0.5f ? run : walk;
                if (sequence != null && sequence.Length > 0) pose = sequence[Mathf.FloorToInt(_phase) % sequence.Length];
            }
            bool back = viewer != null && viewer.Value != null &&
                Vector3.Dot(transform.forward, viewer.Value.position - transform.position) < 0f;
            int frame = AtlasFrame(pose, back);
            if (_last == frame) return;
            _last = frame;
            spriteRenderer.GetPropertyBlock(_block);
            _block.SetVector(Grid, new Vector4(columns, rows, 0f, 0f));
            _block.SetFloat(Frame, frame);
            spriteRenderer.SetPropertyBlock(_block);
        }
    }
}
