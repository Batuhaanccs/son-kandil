using SonKandil.Interaction;
using SonKandil.Core.GameFlow;
using SonKandil.Waves;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>Top-of-screen night status: phase, time to dawn, enemies. The alarm fades independently of the clock.</summary>
    public sealed class NightHud : MonoBehaviour
    {
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private NightProgressEventChannel progressChannel;
        [SerializeField] private RunData run;
        [SerializeField] private Kandil kandil;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Color urgentColor = new Color32(255, 121, 95, 255);
        [SerializeField, Min(0)] private int urgentSeconds = 15;

        [SerializeField] private TMP_Text clockText, wickText, prepTitle, objective, endlessStats;
        [SerializeField] private GameObject nightRoot, prepRoot, hourglass;
        [SerializeField] private CanvasGroup bandGroup, alarmGroup;
        [SerializeField] private InteractionPromptEventChannel promptChannel;
        [SerializeField] private FocusHudEventChannel focusChannel;
        [SerializeField] private Color clockColor = new Color32(255, 240, 207, 255);
        [SerializeField, Min(0)] private float alarmSeconds = .12f;

        private bool _near, _focused, _alarm;
        private string _level;

        private void OnEnable()
        {
            stateChannel.Raised += OnState;
            progressChannel.Raised += OnProgress;
            if (promptChannel != null) promptChannel.Raised += OnPrompt;
            if (focusChannel != null) focusChannel.Raised += OnFocus;
            if (kandil != null) kandil.SnuffedChanged += SetAlarm;
            if (stateChannel.HasValue) OnState(stateChannel.Last);
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnState;
            progressChannel.Raised -= OnProgress;
            if (promptChannel != null) promptChannel.Raised -= OnPrompt;
            if (focusChannel != null) focusChannel.Raised -= OnFocus;
            if (kandil != null) kandil.SnuffedChanged -= SetAlarm;
        }

        private void OnPrompt(InteractionPrompt p)
        {
            _near = p.Visible && kandil != null && p.Text == kandil.Prompt;
            objective.enabled = !_near && !_focused;
        }

        private void OnFocus(FocusHudState focus)
        {
            _focused = focus.Visible;
            objective.enabled = !_near && !_focused;
        }

        private void OnState(GameStateChange change)
        {
            bool prep = change.Current == GameState.Prep;
            bool show = prep || change.Current == GameState.Night;
            // Keep both listeners subscribed across transitions, regardless of event order.
            if (bandGroup != null) bandGroup.alpha = show && !change.Paused ? 1 : 0;
            else root.SetActive(show);
            if (!show || nightRoot == null) return;
            nightRoot.SetActive(!prep);
            prepRoot.SetActive(prep);
            int count = run != null ? run.nights.Length : 0;
            int index = change.NightIndex;
            string number = change.Endless ? $"{index + 1}" : $"{index + 1}/{count}";
            if (!prep)
            {
                titleText.text = $"Gece {number}";
                if (kandil != null) SetAlarm(kandil.IsSnuffed);
                return;
            }

            SetAlarm(false);
            alarmGroup.alpha = 0;
            prepTitle.text = $"Hazırlık {number}";
            objective.enabled = !_near && !_focused;
            endlessStats.enabled = change.Endless;
            if (!change.Endless || count == 0) return;
            int cycle = run.RepeatCycle(index, true);
            bool boss = run.TemplateIndex(index, true) == count - 1;
            if (run.HasTwinGiants(index, true)) prepTitle.text += " · 2 Tepegöz";
            else if (boss) prepTitle.text += " · Tepegöz";
            int columns = run.ColumnCount(index, true);
            if (columns > 0)
            {
                endlessStats.text = $"Kuşatma · {columns} ek kol · Sürü ×{run.SwarmMultiplier(cycle):0.##} · Can ×{run.HealthMultiplier(cycle):0.##}";
                return;
            }
            endlessStats.text = $"Sürü ×{run.SwarmMultiplier(cycle):0.##} · Düşman canı ×{run.HealthMultiplier(cycle):0.##} · Rekor {GameStateManager.EndlessRecord}";
        }

        private void OnProgress(NightProgress p)
        {
            if (clockText == null) return;
            bool urgent = p.SecondsLeft <= urgentSeconds;
            hourglass.SetActive(urgent);
            clockText.color = urgent ? urgentColor : clockColor;
            clockText.SetText("<mspace=0.57em>{0}:{1:00}</mspace>", p.SecondsLeft / 60, p.SecondsLeft % 60);
            detailText.SetText("Saldıran <mspace=0.65em>{0}</mspace>   ·   Gelecek düşman <mspace=0.65em>{1}</mspace>", p.Alive, p.StillToCome);
            if (kandil != null && run != null)
            {
                string level = run.GetLevel(kandil.SelectedLevel).displayName;
                if (_level != level)
                {
                    _level = level;
                    wickText.text = $"Fitil {level}";
                }
            }
            SetAlarm(p.KandilSnuffed);
        }

        private void SetAlarm(bool active)
        {
            _alarm = active;
            if (alarmGroup == null) return;
            detailText.enabled = !active;
            if (alarmSeconds <= 0 || !active) alarmGroup.alpha = active ? 1 : 0;
        }

        private void Update()
        {
            if (!_alarm || alarmGroup == null || alarmGroup.alpha >= 1) return;
            alarmGroup.alpha = Mathf.MoveTowards(alarmGroup.alpha, 1, Time.deltaTime / alarmSeconds);
        }
    }
}
