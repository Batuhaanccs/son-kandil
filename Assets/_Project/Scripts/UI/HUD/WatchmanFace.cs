using SonKandil.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// The watchman's portrait on the watch HUD, the same drawing as in the journey: he glances around,
    /// winces when struck, grins at a kill and looks worse as his health falls.
    /// </summary>
    public sealed class WatchmanFace : MonoBehaviour
    {
        private const int Calm = 0, LookLeft = 1, LookRight = 2, Grin = 3, Scratched = 4, Hurt = 5, Broken = 6, Gone = 7;

        [SerializeField] private RawImage face;
        [SerializeField] private Health health;
        [Tooltip("Reports every blow dealt; his own kills make him grin.")]
        [SerializeField] private DamageEventChannel damageChannel;
        [SerializeField, Range(0, 1)] private float scratchedBelow = .65f, brokenBelow = .3f;
        [SerializeField, Min(0)] private float hurtSeconds = .8f, grinSeconds = 1f;

        private int _mood = Calm, _shown = -1;
        private float _moodUntil, _glanceAt;

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            if (damageChannel != null) damageChannel.Raised += OnDamage;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            if (damageChannel != null) damageChannel.Raised -= OnDamage;
        }

        private void OnDamaged(DamageInfo info) => Mood(Hurt, hurtSeconds);

        private void OnDamage(DamageReport report)
        {
            bool wincing = _mood == Hurt && Time.time < _moodUntil;
            if (report.Killed && report.Source == health.gameObject && !wincing) Mood(Grin, grinSeconds);
        }

        private void Mood(int frame, float seconds)
        {
            _mood = frame;
            _moodUntil = Time.time + seconds;
        }

        private void Update()
        {
            int frame = Frame(health.Normalized);
            if (frame == _shown) return;
            _shown = frame;
            face.uvRect = new Rect(frame % 4 * .25f, frame < 4 ? .5f : 0f, .25f, .5f);
        }

        private int Frame(float life)
        {
            if (life <= 0f) return Gone;
            if (Time.time < _moodUntil) return _mood;
            if (life < brokenBelow) return Broken;
            if (Time.time > _glanceAt) _glanceAt = Time.time + Random.Range(2.5f, 5f);
            float left = _glanceAt - Time.time;
            return left < .5f ? LookLeft : left is > 1f and < 1.5f ? LookRight : life < scratchedBelow ? Scratched : Calm;
        }
    }
}
