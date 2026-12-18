using SonKandil.Combat;
using UnityEngine;
using UnityEngine.Pool;

namespace SonKandil.UI
{
    /// <summary>
    /// Listens to the global damage channel and shows pooled floating numbers.
    /// Critical hits are bigger and yellow, killing blows are red.
    /// </summary>
    public sealed class DamageNumberSpawner : MonoBehaviour
    {
        [SerializeField] private DamageEventChannel damageChannel;
        [SerializeField] private DamageNumber prefab;
        [SerializeField] private Camera worldCamera;
        [Tooltip("Only show numbers for damage dealt by this object (empty = all damage).")]
        [SerializeField] private GameObject trackedSource;
        [SerializeField] private Color normalColor = new Color(0.95f, 0.92f, 0.85f);
        [SerializeField] private Color criticalColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color killColor = new Color(1f, 0.3f, 0.25f);
        [SerializeField, Min(0.1f)] private float criticalScale = 1.4f;
        [SerializeField, Min(1)] private int maxNumbers = 64;

        private ObjectPool<DamageNumber> _pool;

        private void Awake()
        {
            _pool = new ObjectPool<DamageNumber>(
                createFunc: () => Instantiate(prefab, transform),
                actionOnGet: n => n.gameObject.SetActive(true),
                actionOnRelease: n => n.gameObject.SetActive(false),
                actionOnDestroy: n => { if (n != null) Destroy(n.gameObject); },
                collectionCheck: false, defaultCapacity: 16, maxSize: maxNumbers);
        }

        private void OnEnable() => damageChannel.Raised += OnDamage;
        private void OnDisable() => damageChannel.Raised -= OnDamage;

        private void OnDamage(DamageReport report)
        {
            if (trackedSource != null && report.Source != trackedSource) return;
            if (report.Amount < 0.5f) return;

            Color color = report.Killed ? killColor : report.IsCritical ? criticalColor : normalColor;
            float scale = report.IsCritical ? criticalScale : 1f;
            DamageNumber number = _pool.Get();
            number.Show(worldCamera, report.Point, Mathf.RoundToInt(report.Amount).ToString(), color, scale, Release);
        }

        private void Release(DamageNumber number) => _pool.Release(number);
    }
}
