using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>All enemy hits share one bounded world-space particle system.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class HitEmbers : MonoBehaviour
    {
        [SerializeField] private DamageEventChannel reports;
        [SerializeField, Min(1)] private int hitCount = 5;
        [SerializeField, Min(1)] private int killCount = 18;
        [SerializeField, Min(0)] private int criticalBonus = 5;
        [SerializeField] private Color spark = new Color(1f, 0.37f, 0.08f);
        [SerializeField] private Color critical = new Color(1f, 0.88f, 0.44f);

        private ParticleSystem _particles;

        private void Awake() => _particles = GetComponent<ParticleSystem>();

        private void OnEnable()
        {
            if (reports != null) reports.Raised += OnHit;
        }

        private void OnDisable()
        {
            if (reports != null) reports.Raised -= OnHit;
        }

        private void OnHit(DamageReport report)
        {
            var burst = new ParticleSystem.EmitParams
            {
                position = report.Point,
                applyShapeToPosition = true,
                startColor = report.IsCritical ? critical : spark
            };
            int count = report.Killed ? killCount : hitCount;
            _particles.Emit(burst, count + (report.IsCritical ? criticalBonus : 0));
        }
    }
}
