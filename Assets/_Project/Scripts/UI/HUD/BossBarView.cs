using SonKandil.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// The boss health bar across the top of the screen. Hidden until a boss announces its Health on
    /// the channel; follows it with a trailing "recent damage" bar and fades out when it dies.
    /// </summary>
    public sealed class BossBarView : MonoBehaviour
    {
        [SerializeField] private HealthEventChannel bossAnnounced;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image fill;
        [SerializeField] private Image trail;
        [SerializeField] private TMP_Text title;
        [SerializeField] private string bossName = "TEPEGÖZ";
        [SerializeField, Min(0.1f)] private float trailSpeed = 0.35f;
        [SerializeField, Min(0.1f)] private float fadeSeconds = 0.6f;

        private Health _boss;
        private float _shown;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
        }

        private void OnEnable()
        {
            if (bossAnnounced != null) bossAnnounced.Raised += Show;
            // Re-attach to a boss announced before the HUD was hidden.
            if (_boss != null) { _boss.Died -= OnDied; if (_boss.IsAlive) _boss.Died += OnDied; else _boss = null; }
        }

        private void OnDisable()
        {
            if (bossAnnounced != null) bossAnnounced.Raised -= Show;
            if (_boss != null) _boss.Died -= OnDied; // keep the reference; OnEnable re-subscribes
        }

        private void Show(Health boss)
        {
            Release();
            _boss = boss;
            if (_boss == null) return;
            _boss.Died += OnDied;
            if (title != null) title.text = bossName;
            if (fill != null) fill.fillAmount = 1f;
            if (trail != null) trail.fillAmount = 1f;
        }

        private void OnDied(DamageInfo _) => Release();

        private void OnDestroy() => Release();

        private void Release()
        {
            if (_boss != null) _boss.Died -= OnDied;
            _boss = null;
        }

        private void Update()
        {
            bool visible = _boss != null && _boss.IsAlive;
            _shown = Mathf.MoveTowards(_shown, visible ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
            if (group != null) group.alpha = _shown;
            if (!visible) { if (fill != null && _shown <= 0f) fill.fillAmount = 0f; return; }

            float k = _boss.Normalized;
            if (fill != null) fill.fillAmount = k;
            if (trail != null) trail.fillAmount = Mathf.Max(k, Mathf.MoveTowards(trail.fillAmount, k, Time.deltaTime * trailSpeed));
        }
    }
}
