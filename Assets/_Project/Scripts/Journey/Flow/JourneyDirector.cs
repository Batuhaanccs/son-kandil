using System;
using System.Collections;
using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Input;
using SonKandil.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SonKandil.Journey
{
    public enum JourneyPhase { Opening, Playing, Paused, Fallen, Finished }

    /// <summary>Runs a chapter: opening card, checkpoints, death and return, pause, and the way to the next chapter.</summary>
    [DefaultExecutionOrder(20)]
    public sealed class JourneyDirector : MonoBehaviour
    {
        private sealed class Memory
        {
            public Vector3 Position;
            public float Yaw, Health;
            public int Ward, Relics;
            public List<PickupKind> Keys;
            public (bool[], Dictionary<PickupKind, int>, int) Arms;
            public readonly HashSet<Encounter> Won = new();
            /// <summary>Set when the player wakes in the middle of this fight.</summary>
            public Encounter Fight;
        }

        [SerializeField] private JourneyContext context;
        [SerializeField] private InputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private Arsenal arsenal;
        [SerializeField] private Satchel satchel;
        [SerializeField] private Encounter[] encounters = Array.Empty<Encounter>();
        [SerializeField] private Hearth[] hearths = Array.Empty<Hearth>();
        [SerializeField] private SecretPlace[] secrets = Array.Empty<SecretPlace>();

        [Header("Chapter")]
        [SerializeField] private string numeral = "I";
        [SerializeField] private string title = "Kül Bozkırı";
        [SerializeField, TextArea] private string epigraph;
        [Tooltip("Scene to load after the report. Empty = the journey ends here.")]
        [SerializeField] private string nextScene;
        [SerializeField] private string menuScene = "Kervansaray";
        [SerializeField, Min(0)] private float openingSeconds = 3.2f;

        public string Numeral => numeral;
        public string Title => title;
        public string Epigraph => epigraph;
        public bool HasNext => !string.IsNullOrEmpty(nextScene);
        public JourneyPhase Phase { get; private set; }
        public ChapterReport Report { get; private set; }
        public event Action<JourneyPhase> PhaseChanged;
        public event Action<string> Told;

        private Coroutine _landing;
        private Memory _memory;
        private int _kills, _deaths;
        private float _seconds;

        private void OnEnable()
        {
            context.PlayerHealth.Died += OnPlayerDied;
            context.FiendDied += OnFiendDied;
            input.PausePressed += TogglePause;
            foreach (Hearth h in hearths) h.Lit += OnHearthLit;
            foreach (SecretPlace s in secrets) s.Discovered += OnSecret;
            foreach (Encounter e in encounters) { e.Won += OnEncounterWon; e.Began += OnEncounterBegan; }
        }

        private void OnDisable()
        {
            context.PlayerHealth.Died -= OnPlayerDied;
            context.FiendDied -= OnFiendDied;
            input.PausePressed -= TogglePause;
            foreach (Hearth h in hearths) h.Lit -= OnHearthLit;
            foreach (SecretPlace s in secrets) s.Discovered -= OnSecret;
            foreach (Encounter e in encounters) { e.Won -= OnEncounterWon; e.Began -= OnEncounterBegan; }
            Time.timeScale = 1f;
        }

        private IEnumerator Start()
        {
            if (JourneyCarryOver.HasLoad)
            {
                arsenal.Restore(JourneyCarryOver.Arms);
                satchel.Restore(JourneyCarryOver.Ward, JourneyCarryOver.Relics, Array.Empty<PickupKind>());
            }
            foreach (Encounter e in encounters) e.Prepare(false);
            Remember(motor.transform.position, motor.transform.eulerAngles.y);
            Enter(JourneyPhase.Opening);
            context.Lamp.Sheltered = true;
            yield return new WaitForSeconds(openingSeconds);
            context.Lamp.Sheltered = false;
            if (Phase == JourneyPhase.Opening) Enter(JourneyPhase.Playing);
        }

        private void Update()
        {
            if (Phase == JourneyPhase.Playing) _seconds += Time.deltaTime;
        }

        private void Enter(JourneyPhase phase)
        {
            Phase = phase;
            bool live = phase is JourneyPhase.Playing or JourneyPhase.Opening;
            Time.timeScale = phase is JourneyPhase.Paused or JourneyPhase.Finished ? 0f : 1f;
            if (live) input.EnableGameplay(); else input.EnableMenuOnly();
            Cursor.lockState = live ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !live;
            PhaseChanged?.Invoke(phase);
        }

        // ---- Checkpoints -----------------------------------------------------------------------

        private void Remember(Vector3 position, float yaw)
        {
            _memory = new Memory
            {
                Position = position,
                Yaw = yaw,
                Health = Mathf.Max(60f, context.PlayerHealth.Current),
                Ward = satchel.Ward,
                Relics = satchel.Relics,
                Keys = new List<PickupKind>(satchel.Keys),
                Arms = arsenal.Snapshot()
            };
            foreach (Encounter e in encounters) if (e.Cleared) _memory.Won.Add(e);
        }

        private void OnHearthLit(Hearth hearth)
        {
            Remember(hearth.WakePoint.position, hearth.WakePoint.eulerAngles.y);
            Told?.Invoke("Ocak uyandı");
        }

        private void OnEncounterBegan(Encounter e)
        {
            if (!e.IsMilestone || e == _memory?.Fight) return;
            if (_landing != null) StopCoroutine(_landing);
            _landing = StartCoroutine(RememberOnLanding(e));
        }

        // Someone who leaps into the sinkhole starts the fight in mid-air.
        private IEnumerator RememberOnLanding(Encounter fight)
        {
            while (!motor.IsGrounded) yield return null;
            _landing = null;
            if (Phase != JourneyPhase.Playing || fight.Cleared) yield break;
            Remember(motor.transform.position, motor.transform.eulerAngles.y);
            _memory.Fight = fight;
        }

        // A won fight is never repeated, but the player wakes where the last hearth burns.
        private void OnEncounterWon(Encounter e) => _memory.Won.Add(e);
        private void OnSecret(SecretPlace s) => Told?.Invoke("Gizli bir yer buldun");
        private void OnFiendDied(Fiend f) => _kills++;

        private void OnPlayerDied(DamageInfo info)
        {
            if (Phase == JourneyPhase.Fallen) return;
            _deaths++;
            Enter(JourneyPhase.Fallen);
        }

        /// <summary>Wakes the player at the last hearth.</summary>
        public void Rise()
        {
            if (Phase != JourneyPhase.Fallen) return;
            if (_landing != null) { StopCoroutine(_landing); _landing = null; }
            context.ClearFiends();
            foreach (Encounter e in encounters) e.Prepare(_memory.Won.Contains(e));
            arsenal.Restore(_memory.Arms);
            satchel.Restore(_memory.Ward, _memory.Relics, _memory.Keys);
            context.PlayerHealth.ResetHealth();
            context.Lamp.SetFlame(100f);
            motor.Warp(_memory.Position);
            look.SetYaw(_memory.Yaw);
            Enter(JourneyPhase.Playing);
            if (_memory.Fight != null) _memory.Fight.Begin();
        }

        public void TogglePause()
        {
            if (Phase is JourneyPhase.Playing or JourneyPhase.Opening) Enter(JourneyPhase.Paused);
            else if (Phase == JourneyPhase.Paused) Enter(JourneyPhase.Playing);
        }

        // ---- End of chapter ----------------------------------------------------------------------

        public void Finish()
        {
            if (Phase == JourneyPhase.Finished) return;
            int total = 0, found = 0;
            foreach (Encounter e in encounters) total += e.CreatureCount;
            foreach (SecretPlace s in secrets) if (s.Found) found++;
            Report = new ChapterReport(_kills, Mathf.Max(total, _kills), found, secrets.Length, satchel.Relics, _deaths, _seconds);
            JourneyCarryOver.Store(arsenal.Snapshot(), context.PlayerHealth.Current, satchel.Ward, satchel.Relics);
            Enter(JourneyPhase.Finished);
        }

        public void Continue()
        {
            Time.timeScale = 1f;
            if (HasNext) SceneManager.LoadScene(nextScene);
            else LeaveToMenu();
        }

        public void LeaveToMenu()
        {
            Time.timeScale = 1f;
            JourneyCarryOver.Clear();
            SceneManager.LoadScene(menuScene);
        }
    }
}
