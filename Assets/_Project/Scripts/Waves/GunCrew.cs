using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>Eight directions, each with a separate idle, recoil, and loading sequence.</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class GunCrew : MonoBehaviour
    {
        [SerializeField, Min(.05f)] private float recoilSeconds = .5f;
        [SerializeField, Range(1, 12)] private int strokes = 5;
        private static readonly int Frame = Shader.PropertyToID("_Frame");
        private Renderer _sprite;
        private MaterialPropertyBlock _block;
        private Camera _viewer;
        private float _progress, _firedAt;
        private bool _working;
        private int _last = -1;

        private void Awake()
        {
            _sprite = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        public void Fire()
        {
            _working = true;
            _progress = 0;
            _firedAt = Time.time;
        }

        public void Reload(float normalized) => _progress = Mathf.Clamp01(normalized);
        public void Rest() => _working = false;

        private void LateUpdate()
        {
            if (!_viewer) _viewer = Camera.main;
            if (!_viewer) return;
            Vector3 view = transform.InverseTransformDirection(_viewer.transform.position - transform.position);
            int side = (Mathf.RoundToInt(Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg / 45f) + 8) % 8;
            int pose = 0;
            if (_working)
            {
                if (Time.time - _firedAt < recoilSeconds) pose = 1;
                else if (_progress < .08f || _progress > .94f) pose = 2;
                else pose = 3 + Mathf.RoundToInt(4 * Mathf.PingPong(
                    Mathf.InverseLerp(.08f, .94f, _progress) * strokes * 2, 1));
            }
            int frame = side * 8 + pose;
            if (_last == frame) return;
            _last = frame;
            _block.SetFloat(Frame, frame);
            _sprite.SetPropertyBlock(_block);
        }
    }
}
