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
    public sealed class TepegozRock : MonoBehaviour, IShotInterceptor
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
        private float _hitRadius;
        private GUIStyle _hint;
        private Camera _camera;
        private static int _hintFrame = -1;

        public void Launch(Vector3 from, Vector3 to, float flightTime, float damage, float radius, Transform player, GameObject owner, SoundEventChannel sounds, SoundCue impactCue, float hitRadius = 1.1f)
        {
            _from = from; _to = to; _flight = Mathf.Max(0.2f, flightTime);
            _damage = damage; _radius = radius; _player = player; _owner = owner;
            _sounds = sounds; _impactCue = impactCue;
            // Higher arc for longer throws so it always reads as a lob.
            _arcHeight = Mathf.Clamp(Vector3.Distance(from, to) * 0.35f, 4f, 16f);
            transform.position = from;
            _hitRadius = hitRadius;
            _camera = Camera.main;
            HitscanResolver.Register(this);
        }

        private void OnDisable() => HitscanResolver.Unregister(this);

        public bool TryGetSphere(Transform shooter, out Vector3 center, out float radius)
        {
            center = transform.position;
            radius = _hitRadius;
            return !_done && _player != null && shooter == _player.root;
        }

        public void Intercept()
        {
            if (_done) return;
            _done = true;
            HitscanResolver.Unregister(this);
            Burst(transform.position, true);
        }

        // Resolve fire against the last rendered position before advancing the arc.
        private void LateUpdate()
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
            HitscanResolver.Unregister(this);
            if (_player != null && (_player.position - _to).sqrMagnitude <= _radius * _radius && _player.TryGetComponent(out IDamageable target) && target.CanTakeDamage)
                target.TakeDamage(new DamageInfo(_damage, DamageType.Explosion, _player.position + Vector3.up, (_player.position - _from).normalized, _owner));
            Burst(_to + Vector3.up * 0.3f, false);
        }

        private void Burst(Vector3 point, bool shattered)
        {
            if (_sounds != null) _sounds.Play(_impactCue, point);
            if (debris != null)
            {
                debris.transform.SetParent(null, true);
                debris.transform.position = point;
                debris.Play();
                if (shattered)
                {
                    var spark = new ParticleSystem.EmitParams
                    {
                        startColor = new Color32(255, 194, 67, 255),
                        startSize = 0.14f,
                        startLifetime = 0.55f
                    };
                    for (int i = 0; i < 30; i++)
                    {
                        spark.velocity = Random.onUnitSphere * Random.Range(3f, 9f);
                        debris.Emit(spark, 1);
                    }
                }
                Destroy(debris.gameObject, 3f);
            }
            Destroy(gameObject);
        }

        private void OnGUI()
        {
            if (_done || _camera == null || Time.timeScale <= 0f || Event.current.type != EventType.Repaint) return;
            Vector3 p = _camera.WorldToScreenPoint(transform.position);
            if (p.z <= 0f || p.x < 0f || p.x > Screen.width || p.y < 0f || p.y > Screen.height) return;
            float scale = Mathf.Clamp(Screen.height / 900f, 0.75f, 2f);
            float radius = Mathf.Clamp(_camera.WorldToScreenPoint(transform.position + _camera.transform.up * _hitRadius).y - p.y,
                17f * scale, 96f * scale);
            float y = Screen.height - p.y;
            Color saved = GUI.color;
            GUI.color = new Color(1f, 0.76f, 0.29f);
            for (int i = -1; i <= 1; i += 2)
            {
                GUI.DrawTexture(new Rect(p.x + i * radius - scale, y - 7 * scale, 2 * scale, 14 * scale), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(p.x - 7 * scale, y + i * radius - scale, 14 * scale, 2 * scale), Texture2D.whiteTexture);
            }
            GUI.color = saved;
            if (_hintFrame == Time.frameCount) return;
            _hintFrame = Time.frameCount;
            _hint ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _hint.fontSize = Mathf.RoundToInt(16 * scale);
            _hint.normal.textColor = new Color(1f, 0.85f, 0.52f);
            var rect = new Rect(Mathf.Clamp(p.x - 70 * scale, 0, Screen.width - 140 * scale),
                y + radius + 7 * scale, 140 * scale, 28 * scale);
            if (rect.yMax > Screen.height) rect.y = y - radius - 35 * scale;
            GUI.color = new Color(0.08f, 0.04f, 0.02f, 0.88f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(rect, "KAYAYI VUR", _hint);
            GUI.color = saved;
        }
    }
}
