using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>Chapter card, pause, death and end-of-chapter pages.</summary>
    public sealed class JourneyMenus : MonoBehaviour
    {
        [SerializeField] private JourneyDirector director;
        [SerializeField] private CanvasGroup hud, card, pausePage, deathPage, reportPage, curtain;
        [SerializeField] private TMP_Text cardNumeral, cardTitle, cardEpigraph, reportTitle, reportText, continueLabel;
        [SerializeField] private Button resume, leave, rise, leaveAfterDeath, next;

        private void OnEnable()
        {
            director.PhaseChanged += OnPhase;
            resume.onClick.AddListener(director.TogglePause);
            leave.onClick.AddListener(director.LeaveToMenu);
            rise.onClick.AddListener(director.Rise);
            leaveAfterDeath.onClick.AddListener(director.LeaveToMenu);
            next.onClick.AddListener(director.Continue);
        }

        private void OnDisable()
        {
            director.PhaseChanged -= OnPhase;
            resume.onClick.RemoveListener(director.TogglePause);
            leave.onClick.RemoveListener(director.LeaveToMenu);
            rise.onClick.RemoveListener(director.Rise);
            leaveAfterDeath.onClick.RemoveListener(director.LeaveToMenu);
            next.onClick.RemoveListener(director.Continue);
        }

        private void Awake()
        {
            foreach (CanvasGroup g in new[] { card, pausePage, deathPage, reportPage }) Show(g, false);
            curtain.alpha = 1f;
        }

        private void OnPhase(JourneyPhase phase)
        {
            Show(pausePage, phase == JourneyPhase.Paused);
            Show(deathPage, phase == JourneyPhase.Fallen);
            Show(reportPage, phase == JourneyPhase.Finished);
            hud.alpha = phase is JourneyPhase.Playing or JourneyPhase.Opening ? 1f : .25f;
            if (phase == JourneyPhase.Opening) StartCoroutine(Opening());
            if (phase == JourneyPhase.Finished) FillReport();
            if (phase == JourneyPhase.Playing) curtain.alpha = 0f;
        }

        private static void Show(CanvasGroup g, bool on)
        {
            g.alpha = on ? 1f : 0f;
            g.interactable = g.blocksRaycasts = on;
        }

        private IEnumerator Opening()
        {
            cardNumeral.text = director.Numeral;
            cardTitle.text = director.Title;
            cardEpigraph.text = director.Epigraph;
            card.alpha = 1f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.6f)
            {
                curtain.alpha = 1f - t * t;
                yield return null;
            }
            curtain.alpha = 0f;
            yield return new WaitForSecondsRealtime(2.6f);
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / .8f)
            {
                card.alpha = t;
                yield return null;
            }
            card.alpha = 0f;
        }

        private void FillReport()
        {
            ChapterReport r = director.Report;
            reportTitle.text = director.Title;
            int m = Mathf.FloorToInt(r.Seconds / 60f), s = Mathf.FloorToInt(r.Seconds % 60f);
            reportText.text = $"Düşen yaratık   <color=#FFC46B>{r.Kills} / {r.TotalKills}</color>\n" +
                              $"Gizli yer   <color=#FFC46B>{r.Secrets} / {r.TotalSecrets}</color>\n" +
                              $"Sönen can   <color=#FFC46B>{r.Deaths}</color>\n" +
                              $"Süre   <color=#FFC46B>{m}:{s:00}</color>";
            continueLabel.text = director.HasNext ? "Yola devam" : "Kervansaraya dön";
        }
    }
}
