using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Waves
{
    public sealed class WallGun : MonoBehaviour
    {
        [SerializeField] private Transform carriage, muzzle, ball;
        [SerializeField] private GunCrew crew;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip shot, impact, loaded;
        [SerializeField] private PrefabPool pool;
        [SerializeField] private PooledObject smoke, blast;
        [SerializeField] private float arc = 6;
        [SerializeField, Range(5, 75)] private float traverse = 52;
        [SerializeField] private LayerMask fortifications = (1 << 6) | (1 << 12);
        [SerializeField, Min(.01f)] private float shellRadius = .16f;
        private Vector3 _from, _to;
        private Quaternion _firingRotation;
        private Vector3 Path(Vector3 start, Vector3 end, float t) =>
            Vector3.Lerp(start, end, t) + Vector3.up * (4 * arc * t * (1 - t));

        // Use the same muzzle and trajectory for orders and flight. Reject a blind shot
        // before spending powder, including shots across the adjacent gate tower.
        public bool CanReach(Vector3 target)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude < .01f || Vector3.Angle(direction, transform.forward) > traverse) return false;
            Vector3 origin = transform.position + Quaternion.LookRotation(direction) * muzzle.localPosition;
            Vector3 aim = target + Vector3.up * .3f;
            Vector3 previous = origin;
            for (int i = 1; i <= 16; i++)
            {
                Vector3 p = Path(origin, aim, i / 16f);
                Vector3 step = p - previous;
                if (Physics.SphereCast(previous, shellRadius, step.normalized, out _, step.magnitude,
                    fortifications, QueryTriggerInteraction.Ignore)) return false;
                previous = p;
            }
            return true;
        }

        public bool BlastReaches(Vector3 impactPoint, Vector3 target) =>
            !Physics.Linecast(impactPoint + Vector3.up * .6f, target + Vector3.up,
                fortifications, QueryTriggerInteraction.Ignore);

        public void Launch(Vector3 target)
        {
            Vector3 aim = target - transform.position;
            aim.y = 0;
            _firingRotation = Quaternion.LookRotation(aim);
            carriage.rotation = _firingRotation;
            _from = muzzle.position;
            _to = target + Vector3.up * .3f;
            ball.position = _from;
            ball.gameObject.SetActive(true);
            if (ball.TryGetComponent<TrailRenderer>(out var trail)) trail.Clear();
            pool.Spawn(smoke, _from, muzzle.rotation);
            source.PlayOneShot(shot, .72f);
            crew.Fire();
        }

        public void Fly(float t)
        {
            ball.position = Path(_from, _to, t);
            // Clear the recoil first, then bring the breech back to the loader's station.
            float recoil = .21f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t));
            float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, 1f, t));
            carriage.SetPositionAndRotation(transform.position - _firingRotation * Vector3.forward * recoil,
                Quaternion.Slerp(_firingRotation, transform.rotation, settle));
        }

        public void Burst()
        {
            ball.gameObject.SetActive(false);
            pool.Spawn(blast, _to, Quaternion.identity);
            source.PlayOneShot(impact, .52f);
        }

        public void Reload(float progress) => crew.Reload(progress);

        public void Ready()
        {
            source.PlayOneShot(loaded, .32f);
            ResetGun();
        }

        public void ResetGun()
        {
            crew.Rest();
            ball.gameObject.SetActive(false);
            carriage.SetPositionAndRotation(transform.position, transform.rotation);
        }
    }
}
