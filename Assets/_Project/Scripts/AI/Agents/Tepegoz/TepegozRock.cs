using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.AI.Agents.Tepegoz
{
    /// <summary>
    /// A boulder thrown by the Tepegöz: flies along a fixed ballistic arc to a target point (so it can
    /// be read and dodged), spins, casts a growing shadow-free silhouette against the sky, and on
    /// landing hurts the player if they are inside the splash, bursts into debris and is gone.
    /// </summary>
    public sealed class TepegozRock : MonoBehaviour
    {
        [SerializeField] private ParticleSystem debris;
        [SerializeField] private Vector3 spin = new Vector3(240f, 90f, 0f);

        private Vector3 _from, _to;
        private float _flight, _t, _arcHeight, _damage, _radius;
        private Transform _player;
        private GameObject _owner;
        private SoundEventChannel _sounds;
        private SoundCue _impactCue;
        private bool _done;

        public void Launch(Vector3 from, Vector3 to, float flightTime, float damage, float radius, Transform player, GameObject owner, SoundEventChannel sounds, SoundCue impactCue)
        {
            _from = from; _to = to; _flight = Mathf.Max(0.2f, flightTime);
            _damage = damage; _radius = radius; _player = player; _owner = owner;
            _sounds = sounds; _impactCue = impactCue;
            // Higher arc for longer throws so it always reads as a lob.
            _arcHeight = Mathf.Clamp(Vector3.Distance(from, to) * 0.35f, 4f, 16f);
            transform.position = from;
        }

        private void Update()
        {
            if (_done) return;
            _t += Time.deltaTime / _flight;
            float k = Mathf.Min(_t, 1f);
            Vector3 p = Vector3.Lerp(_from, _to, k);
            p.y += 4f * _arcHeight * k * (1f - k);
            transform.position = p;
            transform.Rotate(spin * Time.deltaTime, Space.Self);
            if (_t >= 1f) Impact();
        }

        private void Impact()
        {
            _done = true;
            if (_player != null && (_player.position - _to).sqrMagnitude <= _radius * _radius && _player.TryGetComponent(out IDamageable target) && target.CanTakeDamage)
                target.TakeDamage(new DamageInfo(_damage, DamageType.Explosion, _player.position + Vector3.up, (_player.position - _from).normalized, _owner));
            if (_sounds != null) _sounds.Play(_impactCue, _to);
            if (debris != null)
            {
                debris.transform.SetParent(null, true);
                debris.transform.position = _to + Vector3.up * 0.3f;
                debris.Play();
                Destroy(debris.gameObject, 3f);
            }
            Destroy(gameObject);
        }
    }
}
