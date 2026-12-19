using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Audio
{
    /// <summary>
    /// Player footsteps from the CharacterController: one step every <c>stride</c> metres walked on
    /// the ground, stone inside the caravanserai walls and dirt on the steppe outside.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private SoundEventChannel channel;
        [SerializeField] private SoundCue stoneCue;
        [SerializeField] private SoundCue dirtCue;
        [Tooltip("World-space area that counts as paved (the courtyard and wall walks).")]
        [SerializeField] private Bounds stoneArea = new Bounds(Vector3.zero, new Vector3(42f, 20f, 42f));
        [SerializeField, Min(0.2f)] private float stride = 2.1f;
        [SerializeField, Min(0f)] private float minSpeed = 1f;

        private CharacterController _cc;
        private float _distance;

        private void Awake() => _cc = GetComponent<CharacterController>();

        private void Update()
        {
            if (!_cc.enabled || !_cc.isGrounded) return;
            Vector3 v = _cc.velocity; v.y = 0f;
            float speed = v.magnitude;
            if (speed < minSpeed) { _distance = stride * 0.6f; return; }
            _distance += speed * Time.deltaTime;
            if (_distance < stride) return;
            _distance = 0f;
            Vector3 feet = transform.position;
            channel.Play(stoneArea.Contains(feet) ? stoneCue : dirtCue, feet);
        }
    }
}
