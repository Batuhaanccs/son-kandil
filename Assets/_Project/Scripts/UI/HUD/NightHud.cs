using SonKandil.Core.GameFlow;
using SonKandil.Waves;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>Top-of-screen night status: phase, time to dawn, enemies. Event-driven, never per frame.</summary>
    public sealed class NightHud : MonoBehaviour
    {
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private NightProgressEventChannel progressChannel;
        [SerializeField] private RunData run;
        [SerializeField] private Kandil kandil;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Color urgentColor = new Color(1f, 0.55f, 0.35f);
        [SerializeField, Min(0)] private int urgentSeconds = 15;

        private void OnEnable()
        {
            stateChannel.Raised += OnState;
            progressChannel.Raised += OnProgress;
            if (stateChannel.HasValue) OnState(stateChannel.Last);
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnState;
            progressChannel.Raised -= OnProgress;
        }

        private void OnState(GameStateChange change)
        {
            bool show = change.Current is GameState.Prep or GameState.Night;
            root.SetActive(show);
            if (!show) return;
            int count = run != null ? run.nights.Length : 0;
            if (change.Endless)
            {
                int number = change.NightIndex + 1;
                bool boss = count > 0 && run.TemplateIndex(change.NightIndex, true) == count - 1;
                if (change.Current == GameState.Prep)
                {
                    int cycle = run != null ? run.RepeatCycle(change.NightIndex, true) : 0;
                    string danger = cycle > 0
                        ? $"Sürü ×{run.SwarmMultiplier(cycle):0.##}   ·   Düşman canı ×{run.HealthMultiplier(cycle):0.##}"
                        : "Hazır olunca kandili yak.";
                    titleText.text = $"Sonsuz   ·   {number}. geceye hazırlık";
                    detailText.text = (boss ? "Tepegöz geliyor!   " : "") + danger + $"   ·   Rekor {GameStateManager.EndlessRecord}";
                    detailText.color = Color.white;
                }
                else titleText.text = $"Sonsuz   ·   {number}. gece" + (boss ? "   ·   Tepegöz" : "");
                return;
            }
            string nightName = run != null && change.NightIndex < count ? run.nights[change.NightIndex].displayName : "";
            if (change.Current == GameState.Prep)
            {
                titleText.text = $"Hazırlık    ·    {change.NightIndex + 1} / {count}";
                detailText.text = "Çarşıdan alışveriş yap. Hazır olunca kandili kavra, fitili seç ve çakmakla yak.";
                detailText.color = Color.white;
            }
            else titleText.text = $"{nightName} · {change.NightIndex + 1}/{count}";
        }

        private void OnProgress(NightProgress p)
        {
            int m = p.SecondsLeft / 60, s = p.SecondsLeft % 60;
            string level = kandil != null && run != null ? run.GetLevel(kandil.SelectedLevel).displayName : "";
            string flame = p.KandilSnuffed ? "<color=#FF7458>Kandil söndü! Gidip yeniden çak.</color>" : $"Kandil  {level}";
            detailText.text = $"Şafağa {m}:{s:00}    ·    Saldıran {p.Alive}    ·    Yolda {p.StillToCome}\n{flame}    ·    +{p.GoldEarned} altın";
            detailText.color = p.SecondsLeft <= urgentSeconds ? urgentColor : Color.white;
        }
    }
}
