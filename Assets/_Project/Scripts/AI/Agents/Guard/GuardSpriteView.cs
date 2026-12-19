using SonKandil.Core.Runtime;
using UnityEngine;

namespace SonKandil.AI.Agents.Guard
{
    /// <summary>
    /// Billboard sprite for a guard, driven by the Animator: each clip animates <see cref="frame"/>
    /// (a pose index within one view) and <see cref="flash"/>, and this component turns that into the
    /// atlas frame. The guard is drawn from the front or from behind depending on which side the player
    /// sees it from (posted guards face the enemy, so the player mostly sees their backs).
    /// Atlas layout: the front view fills the first rows, the back view the next ones, same pose order.
    /// </summary>
    public sealed class GuardSpriteView : MonoBehaviour
    {
        [SerializeField] private Renderer spriteRenderer;
        [Tooltip("Where the viewer is (the player camera anchor).")]
        [SerializeField] private TransformAnchor viewer;
        [Tooltip("Frames per view in the atlas (front view first, then back view).")]
        [SerializeField, Min(1)] private int framesPerView = 8;

        [Header("Animated by the clips")]
        [Tooltip("Pose index within a view (0-3 walk, 4 aim, 5-6 work, 7 dead).")]
        [SerializeField] private float frame;
        [Tooltip("1 = white hit flash.")]
        [SerializeField] private float flash;

        private static readonly int FrameId = Shader.PropertyToID("_Frame");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private MaterialPropertyBlock _block;
        private float _lastFrame = -1f, _lastFlash = -1f;

        private void Awake() => _block = new MaterialPropertyBlock();

        private void LateUpdate()
        {
            if (spriteRenderer == null) return;
            bool back = false;
            if (viewer != null && viewer.Value != null)
            {
                Vector3 toViewer = viewer.Value.position - transform.position;
                toViewer.y = 0f;
                back = Vector3.Dot(transform.forward, toViewer) < 0f;
            }
            float atlasFrame = Mathf.Clamp(Mathf.FloorToInt(frame), 0, framesPerView - 1) + (back ? framesPerView : 0);
            float f = flash > 0.5f ? 1f : 0f;
            if (atlasFrame == _lastFrame && f == _lastFlash) return;
            _lastFrame = atlasFrame;
            _lastFlash = f;
            spriteRenderer.GetPropertyBlock(_block);
            _block.SetFloat(FrameId, atlasFrame);
            _block.SetFloat(FlashId, f);
            spriteRenderer.SetPropertyBlock(_block);
        }
    }
}
