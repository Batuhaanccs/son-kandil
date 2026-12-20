using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Waves
{
    public sealed class WallGun : MonoBehaviour
    {
        [SerializeField] private Transform carriage, muzzle, ball;
        [SerializeField] private Renderer gunner;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip shot, impact, loaded;
        [SerializeField] private PrefabPool pool;
        [SerializeField] private PooledObject smoke, blast;
        [SerializeField] private float arc = 6;
        private MaterialPropertyBlock _pose;
        private Camera _viewer;
        private void Awake() => _pose = new MaterialPropertyBlock();
        private Vector3 _from, _to;
        private bool _loading;

        public void Launch(Vector3 target)
        {
            Vector3 aim = target - transform.position;
            aim.y = 0;
            carriage.rotation = Quaternion.LookRotation(aim);
            _from = muzzle.position;
            _to = target + Vector3.up * .3f;
            ball.position = _from;
            ball.gameObject.SetActive(true);
            if (ball.TryGetComponent<TrailRenderer>(out var trail)) trail.Clear();
            pool.Spawn(smoke, _from, muzzle.rotation);
            source.PlayOneShot(shot, .72f);
            _loading = true;
        }

        public void Fly(float t)
        {
            ball.position = Vector3.Lerp(_from, _to, t) + Vector3.up * (4 * arc * t * (1 - t));
            carriage.position = transform.position - carriage.forward * (.21f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t)));
        }

        public void Burst()
        {
            ball.gameObject.SetActive(false);
            pool.Spawn(blast, _to, Quaternion.identity);
            source.PlayOneShot(impact, .52f);
        }

        private void LateUpdate()
        {
            if (!_viewer) _viewer = Camera.main;
            int frame = _loading ? 5 + (int)(Time.time * 3) % 2 : 0;
            _pose.SetFloat("_Frame", frame + (_viewer && Vector3.Dot(transform.forward,
                _viewer.transform.position - transform.position) < 0 ? 8 : 0));
            gunner.SetPropertyBlock(_pose);
        }

        public void Ready()
        {
            source.PlayOneShot(loaded, .32f);
            ResetGun();
        }

        public void ResetGun()
        {
            _loading = false;
            ball.gameObject.SetActive(false);
            carriage.SetPositionAndRotation(transform.position, transform.rotation);
        }
    }
}
