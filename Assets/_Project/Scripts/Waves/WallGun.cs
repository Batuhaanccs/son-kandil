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
        private LineRenderer _beaconRing;
        private Light _beaconLight;
        private float _beaconRadius = 6f;
        private static Material _beaconMaterial;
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

        public void Launch(Vector3 target, float blastRadius = 6f)
        {
            Vector3 aim = target - transform.position;
            aim.y = 0;
            _firingRotation = Quaternion.LookRotation(aim);
            carriage.rotation = _firingRotation;
            _from = muzzle.position;
            _to = target + Vector3.up * .3f;
            _beaconRadius = Mathf.Max(1f, blastRadius);
            ball.position = _from;
            ball.gameObject.SetActive(true);
            if (ball.TryGetComponent<TrailRenderer>(out var trail)) trail.Clear();
            ShowImpactBeacon(_to, 0f);
            pool.Spawn(smoke, _from, muzzle.rotation);
            source.PlayOneShot(shot, .72f);
            crew.Fire();
        }

        public void Fly(float t)
        {
            ball.position = Path(_from, _to, t);
            ShowImpactBeacon(_to, t);
            // Clear the recoil first, then bring the breech back to the loader's station.
            float recoil = .21f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t));
            float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, 1f, t));
            carriage.SetPositionAndRotation(transform.position - _firingRotation * Vector3.forward * recoil,
                Quaternion.Slerp(_firingRotation, transform.rotation, settle));
        }

        public void Burst()
        {
            HideImpactBeacon();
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
            HideImpactBeacon();
            crew.Rest();
            ball.gameObject.SetActive(false);
            carriage.SetPositionAndRotation(transform.position, transform.rotation);
        }

        private void OnDisable() => HideImpactBeacon();

        private void EnsureBeacon()
        {
            if (_beaconRing != null) return;
            var go = new GameObject("ImpactBeacon");
            go.transform.SetParent(transform, false);
            _beaconRing = go.AddComponent<LineRenderer>();
            _beaconRing.loop = true;
            _beaconRing.useWorldSpace = true;
            _beaconRing.positionCount = 28;
            _beaconRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _beaconRing.receiveShadows = false;
            if (_beaconMaterial == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                _beaconMaterial = new Material(sh) { color = new Color(1f, 0.42f, 0.14f, 0.85f) };
            }
            _beaconRing.sharedMaterial = _beaconMaterial;

            _beaconLight = go.AddComponent<Light>();
            _beaconLight.type = LightType.Point;
            _beaconLight.color = new Color(1f, 0.48f, 0.16f);
            _beaconLight.range = 8f;
            _beaconLight.intensity = 2.5f;
            _beaconLight.shadows = LightShadows.None;
            go.SetActive(false);
        }

        private void ShowImpactBeacon(Vector3 center, float flightProgress)
        {
            EnsureBeacon();
            _beaconRing.gameObject.SetActive(true);
            float pulse = 0.85f + 0.15f * Mathf.Sin(flightProgress * Mathf.PI * 6f);
            float ringRadius = Mathf.Lerp(_beaconRadius, _beaconRadius * 0.35f, flightProgress * flightProgress);
            float width = Mathf.Lerp(0.14f, 0.28f, flightProgress);
            _beaconRing.startWidth = width;
            _beaconRing.endWidth = width;
            Color c = Color.Lerp(new Color(1f, 0.62f, 0.2f, 0.7f), new Color(1f, 0.2f, 0.08f, 1f), flightProgress);
            _beaconRing.startColor = c;
            _beaconRing.endColor = c;

            int segs = _beaconRing.positionCount;
            float y = center.y + 0.12f;
            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f + flightProgress * 2.5f;
                _beaconRing.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * ringRadius, y, center.z + Mathf.Sin(a) * ringRadius));
            }
            _beaconLight.transform.position = center + Vector3.up * 0.9f;
            _beaconLight.intensity = Mathf.Lerp(1.6f, 5.2f, flightProgress) * pulse;
        }

        private void HideImpactBeacon()
        {
            if (_beaconRing != null) _beaconRing.gameObject.SetActive(false);
        }
    }
}
