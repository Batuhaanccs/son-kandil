using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SonKandil.Combat;
using SonKandil.Input;
using SonKandil.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SonKandil.Journey
{
    public enum JourneyPhase { Opening, Playing, Paused, Fallen, Finished, Epilogue, Gift, Tale }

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
        [Tooltip("Full-screen painting behind the chapter card.")]
        [SerializeField] private Texture painting;
        [Header("Last page (only the final chapter)")]
        [SerializeField] private Texture closingPainting;
        [Tooltip("Painted pages told before the chapter, and after the last fight of the journey.")]
        [SerializeField] private TalePanel[] prologue = Array.Empty<TalePanel>(), ending = Array.Empty<TalePanel>();
        [SerializeField, TextArea] private string closing;
        [Tooltip("Scene to load after the report. Empty = the journey ends here.")]
        [SerializeField] private string nextScene;
        [Tooltip("Off: the road goes on without choosing a boon.")]
        [SerializeField] private bool givesGift = true;
        [SerializeField] private string menuScene = "Kervansaray";
        [SerializeField, Min(0)] private float openingSeconds = 5f;
        [Tooltip("Each fall since the last checkpoint softens every blow by this share, up to the limit.")]
        [SerializeField, Range(0, 1)] private float mercyPerFall = .08f;
        [SerializeField, Range(0, 1)] private float mercyLimit = .4f;

        public string Numeral => numeral;
        public string Title => title;
        public string Epigraph => epigraph;
        public Texture Painting => painting;
        public Texture ClosingPainting => closingPainting;
        public string Closing => closing;
        public float OpeningSeconds => openingSeconds;
        public bool HasNext => !string.IsNullOrEmpty(nextScene);
        public JourneyPhase Phase { get; private set; }
        public ChapterReport Report { get; private set; }
        public event Action<JourneyPhase> PhaseChanged;
        /// <summary>The pages being told while the phase is <see cref="JourneyPhase.Tale"/>.</summary>
        public TalePanel[] Telling { get; private set; } = Array.Empty<TalePanel>();
        public event Action<string> Told;
        /// <summary>A question that stays on the screen until it is taken back with null.</summary>
        public event Action<string> Asked;
        /// <summary>A short remark that the next one replaces.</summary>
        public event Action<string> Noted;
        /// <summary>The player stands at the last checkpoint again; the world has not moved since.</summary>
        public event Action Risen;
        /// <summary>Boons laid out, and how many may still be taken.</summary>
        public event Action<Boon[], int> GiftsOffered;
        private int _giftsLeft;
        private bool _owed;

        private Coroutine _landing;
        private Memory _memory;
        private int _fallsHere;
        private int _deaths, _freed, _lost;
        private float _seconds;

        private void OnEnable()
        {
            context.PlayerHealth.Died += OnPlayerDied;
            input.PausePressed += TogglePause;
            context.LordFell += OnLordFell;
            satchel.Taken += OnTaken;
            foreach (Hearth h in hearths) h.Lit += OnHearthLit;
            foreach (SecretPlace s in secrets) s.Discovered += OnSecret;
            foreach (Encounter e in encounters) { e.Won += OnEncounterWon; e.Began += OnEncounterBegan; }
        }

        private void OnDisable()
        {
            context.PlayerHealth.Died -= OnPlayerDied;
            input.PausePressed -= TogglePause;
            context.LordFell -= OnLordFell;
            satchel.Taken -= OnTaken;
            foreach (Hearth h in hearths) h.Lit -= OnHearthLit;
            foreach (SecretPlace s in secrets) s.Discovered -= OnSecret;
            foreach (Encounter e in encounters) { e.Won -= OnEncounterWon; e.Began -= OnEncounterBegan; }
            Time.timeScale = 1f;
        }

        private IEnumerator Start()
        {
            if (JourneyCarryOver.HasLoad)
            {
                context.Boons.Restore(JourneyCarryOver.Boons);
                arsenal.Restore(JourneyCarryOver.Arms);
                satchel.Restore(JourneyCarryOver.Ward, JourneyCarryOver.Relics, Array.Empty<PickupKind>());
            }
            foreach (Encounter e in encounters) e.Prepare(false);
            // The last chapter was left before every boon was chosen: they are laid out again first.
            _giftsLeft = JourneyCarryOver.HasLoad ? JourneyCarryOver.Gifts : 0;
            _owed = _giftsLeft > 0 && context.Boons.AnyLeft;
            if (_owed)
            {
                Enter(JourneyPhase.Gift);
                GiftsOffered?.Invoke(context.Boons.Offer(3), _giftsLeft);
                while (_owed) yield return null;
            }
            Remember(motor.transform.position, motor.transform.eulerAngles.y);
            if (prologue.Length > 0)
            {
                Tell(prologue);
                while (Phase == JourneyPhase.Tale && Telling.Length > 0) yield return null;
            }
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
            Time.timeScale = phase is JourneyPhase.Paused or JourneyPhase.Finished or JourneyPhase.Epilogue or JourneyPhase.Gift or JourneyPhase.Tale ? 0f : 1f;
            if (phase == JourneyPhase.Playing) input.EnableGameplay(); else input.EnableMenuOnly();
            Cursor.lockState = live ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !live;
            PhaseChanged?.Invoke(phase);
        }

        // ---- Checkpoints -----------------------------------------------------------------------

        private void Remember(Vector3 position, float yaw)
        {
            _fallsHere = 0;
            satchel.SetMercy(0f);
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

        /// <summary>A place worth waking up at that is not a hearth.</summary>
        public void Mark(Vector3 position, float yaw)
        {
            if (Phase == JourneyPhase.Playing) Remember(position, yaw);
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

        // A key is the end of a stretch of road: nobody should walk it twice.
        private void OnTaken(Pickup item)
        {
            if (item.Kind is not (PickupKind.SunKey or PickupKind.SkullKey) || Phase != JourneyPhase.Playing) return;
            if (_landing == null) _landing = StartCoroutine(RememberOnLanding(_memory.Fight));
        }

        // Someone who leaps into the sinkhole starts the fight in mid-air.
        private IEnumerator RememberOnLanding(Encounter fight)
        {
            do yield return null; while (!motor.IsGrounded || Phase == JourneyPhase.Paused);
            _landing = null;
            if (Phase != JourneyPhase.Playing) yield break;
            Remember(motor.transform.position, motor.transform.eulerAngles.y);
            if (fight != null && !fight.Cleared) _memory.Fight = fight;
        }

        // A won fight is never repeated, but the player wakes where the last hearth burns.
        private void OnEncounterWon(Encounter e) => _memory.Won.Add(e);
        private void OnSecret(SecretPlace s) => Told?.Invoke("Gizli bir yer buldun");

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
            // Weapons and keys found since then are gone from the ground, so they stay in hand.
            var arms = _memory.Arms;
            arms.Item1 = arsenal.WithFound(arms.Item1);
            arsenal.Restore(arms);
            satchel.Restore(_memory.Ward, Mathf.Max(_memory.Relics, satchel.Relics), new HashSet<PickupKind>(_memory.Keys.Concat(satchel.Keys)));
            context.PlayerHealth.ResetHealth();
            context.Lamp.SetFlame(100f);
            motor.Warp(_memory.Position);
            look.SetYaw(_memory.Yaw);
            Risen?.Invoke();
            Enter(JourneyPhase.Playing);
            satchel.SetMercy(Mathf.Min(mercyLimit, ++_fallsHere * mercyPerFall));
            if (_memory.Fight != null) _memory.Fight.Begin();
        }

        public void TogglePause()
        {
            if (Phase == JourneyPhase.Playing) Enter(JourneyPhase.Paused);
            else if (Phase == JourneyPhase.Paused) Enter(JourneyPhase.Playing);
        }

        public void Tell(string words) => Told?.Invoke(words);
        public void Ask(string question) => Asked?.Invoke(question);
        public void Note(string words) => Noted?.Invoke(words);

        /// <summary>How many of the lost have found their way back (only the last chapter counts them).</summary>
        public void CountFreed(int freed, int lost) => (_freed, _lost) = (freed, lost);

        // The last blow deserves a long look.
        private void OnLordFell(Lord lord) => StartCoroutine(SlowMoment(.22f, 1.8f));

        private IEnumerator SlowMoment(float scale, float seconds)
        {
            for (float t = 0f; t < seconds && Phase == JourneyPhase.Playing; t += Time.unscaledDeltaTime)
            {
                Time.timeScale = Mathf.Lerp(scale, 1f, Mathf.InverseLerp(seconds * .6f, seconds, t));
                yield return null;
            }
            if (Phase == JourneyPhase.Playing) Time.timeScale = 1f;
        }

        // ---- End of chapter ----------------------------------------------------------------------

        public void Finish()
        {
            if (Phase != JourneyPhase.Playing || !context.PlayerHealth.IsAlive) return;
            int total = 0, found = 0;
            int slain = 0;
            foreach (Encounter e in encounters) { total += e.CreatureCount; slain += e.Slain; }
            foreach (SecretPlace s in secrets) if (s.Found) found++;
            Report = new ChapterReport(slain, total, found, secrets.Length, satchel.Relics, _deaths, _seconds,
                JourneyRecords.Offer(gameObject.scene.name, _seconds), context.Hardship.Current.title, _freed, _lost);
            _giftsLeft = !givesGift ? 0 : found == secrets.Length ? 2 : 1;
            WriteRoad(nextScene);
            Enter(JourneyPhase.Finished);
        }

        private void WriteRoad(string scene)
        {
            JourneyCarryOver.Store(arsenal.Snapshot(), context.PlayerHealth.Current, satchel.Ward, satchel.Relics, context.Boons.Write(), _giftsLeft);
            if (string.IsNullOrEmpty(scene)) JourneyCarryOver.Forget();
            else if (Application.CanStreamedLevelBeLoaded(scene)) JourneyCarryOver.Write(scene);
        }

        public void TakeGift(Boon boon)
        {
            if (Phase != JourneyPhase.Gift || _giftsLeft <= 0) return;
            context.Boons.Take(boon);
            _giftsLeft--;
            WriteRoad(_owed ? gameObject.scene.name : nextScene);
            if (_giftsLeft > 0 && context.Boons.AnyLeft) GiftsOffered?.Invoke(context.Boons.Offer(3), _giftsLeft);
            else if (_owed) _owed = false; // the chapter was waiting for this
            else GoOn();
        }

        public void Continue()
        {
            if (!HasNext && Phase == JourneyPhase.Finished && !string.IsNullOrEmpty(closing))
            {
                if (ending.Length > 0) Tell(ending); else Enter(JourneyPhase.Epilogue);
                return;
            }
            if (HasNext && givesGift && Phase == JourneyPhase.Finished && context.Boons.AnyLeft)
            {
                Enter(JourneyPhase.Gift);
                GiftsOffered?.Invoke(context.Boons.Offer(3), _giftsLeft);
                return;
            }
            GoOn();
        }

        private void Tell(TalePanel[] pages)
        {
            Telling = pages;
            Enter(JourneyPhase.Tale);
        }

        /// <summary>The last page has burnt away (or the reader skipped it).</summary>
        public void TaleTold()
        {
            if (Phase != JourneyPhase.Tale) return;
            bool wasEnding = ReferenceEquals(Telling, ending);
            Telling = Array.Empty<TalePanel>();   // the opening waits for this
            if (wasEnding) Enter(JourneyPhase.Epilogue);
        }

        private void GoOn()
        {
            Time.timeScale = 1f;
            if (HasNext && Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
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
