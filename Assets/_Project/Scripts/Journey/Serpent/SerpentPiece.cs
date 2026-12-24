using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// One drawn piece of the serpent: the head, a stretch of neck or a coil. It turns its flat drawing to
    /// the player so that it lies along the body, and hands every blow to the serpent.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SerpentPiece : MonoBehaviour, IDamageable, ILampReactive
    {
        [SerializeField] private SerpentLord lord;
        [SerializeField] private Renderer drawing;
        [SerializeField] private Collider hide;
        [Tooltip("Metres across one cell of the sheet.")]
        [SerializeField, Min(.1f)] private float cell = 7f;
        [SerializeField] private int frame;
        [Tooltip("The head has a second row of drawings that look straight at the player.")]
        [SerializeField] private bool isHead;
        [Tooltip("Shortest the drawing gets when the body runs toward the player.")]
        [SerializeField, Range(.2f, 1)] private float leastStretch = .55f;
        [SerializeField, Range(0, 1)] private float flashStrength = .3f;

        private const float SeesFace = .68f, KeepsFace = .58f;
        private const int FaceRow = 4;
        private static readonly int FrameId = Shader.PropertyToID("_Frame"), FlashId = Shader.PropertyToID("_Flash"),
            DissolveId = Shader.PropertyToID("_Dissolve"), EyeId = Shader.PropertyToID("_EyeBoost"), FlipId = Shader.PropertyToID("_Flip");

        private MaterialPropertyBlock _block;
        private Vector3 _right = Vector3.right;
        private float _flash;
        private bool _mirrored, _face;
        private int _shown = -1;

        public bool IsHead => isHead;
        public float Cell => cell;
        /// <summary>The drawing on show; -1 brings back its own.</summary>
        public int Frame { get => _shown < 0 ? frame : _shown; set => _shown = value; }
        /// <summary>0 = dark eyes, 1 = as drawn, more = burning.</summary>
        public float Glow { get; set; } = 1f;
        public float Dissolve { get; set; }
        public bool Solid { set => hide.enabled = value; }
        public bool Visible { set => drawing.enabled = value; }

        public bool CanTakeDamage => lord.CanBeHurt;
        public int OwnerId => lord.OwnerId;
        public void TakeDamage(in DamageInfo info) => lord.Strike(this, info);
        public void OnLampBurst(Vector3 from) => lord.Dazzle(this);
        public void Flash() => _flash = 1f;

        /// <param name="along">Toward the head; for the head itself, where it looks.</param>
        public void Place(Vector3 at, Vector3 along, Vector3 eye)
        {
            transform.position = at;
            Vector3 view = (eye - at).normalized;
            along.Normalize();
            float toward = Vector3.Dot(along, view), stretch = 1f;
            _face = isHead && toward > (_face ? KeepsFace : SeesFace);
            Vector3 up;
            if (_face)
            {
                up = Vector3.ProjectOnPlane(Vector3.up, view).normalized;
                _mirrored = false;
            }
            else
            {
                Vector3 flat = along - view * toward;
                float length = flat.magnitude;
                if (length > .05f) _right = flat / length;
                up = Vector3.Cross(-view, _right);
                // The spines stay on top; near the vertical the last side is kept, so nothing flickers.
                if (Mathf.Abs(up.y) > .12f) _mirrored = up.y < 0f;
                if (_mirrored) up = -up;
                stretch = Mathf.Lerp(leastStretch, 1f, length);
            }
            Transform d = drawing.transform;
            d.rotation = Quaternion.LookRotation(-view, up);
            d.localScale = new Vector3(cell * stretch, cell, 1f);

            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 8f);
            _block ??= new MaterialPropertyBlock();
            drawing.GetPropertyBlock(_block);
            _block.SetFloat(FrameId, _face ? Frame + FaceRow : Frame);
            _block.SetFloat(FlashId, _flash * flashStrength);
            _block.SetFloat(DissolveId, Dissolve);
            _block.SetFloat(EyeId, Glow);
            _block.SetFloat(FlipId, _mirrored ? 1f : 0f);
            drawing.SetPropertyBlock(_block);
        }
    }
}
