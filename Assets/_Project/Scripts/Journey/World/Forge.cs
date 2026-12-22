using System.Collections;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// One of the cold smithies of Ergenekon. The kandil's burst lights it, that starts its fight, and the
    /// iron it melts runs down its channel toward the mountain. It burns as long as its fight is under way or won.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Forge : MonoBehaviour, ILampReactive
    {
        [SerializeField] private JourneyContext context;
        [Tooltip("Begins when the forge is lit.")]
        [SerializeField] private Encounter encounter;
        [SerializeField] private GameObject lit;
        [Tooltip("Pieces of the channel, from the forge to the gate.")]
        [SerializeField] private GameObject[] channel = System.Array.Empty<GameObject>();
        [SerializeField, Min(0)] private float secondsPerPiece = .16f;
        [Tooltip("Embers the won forge gives back to the kandil that lit it.")]
        [SerializeField, Min(0)] private int embers = 12;
        [SerializeField, Min(0)] private float flameEach = 5f;
        [SerializeField] private SoundCue lightCue, runCue;

        private Coroutine _run;

        public Encounter Encounter => encounter;

        private void Awake() => Show(false);

        private void OnEnable()
        {
            encounter.Prepared += OnPrepared;
            encounter.Began += OnBegan;
            encounter.Won += OnWon;
        }

        private void OnDisable()
        {
            encounter.Prepared -= OnPrepared;
            encounter.Began -= OnBegan;
            encounter.Won -= OnWon;
        }

        public void OnLampBurst(Vector3 from) => encounter.Begin();

        private void OnPrepared(Encounter e) => Show(e.Cleared);

        private void OnBegan(Encounter e)
        {
            lit.SetActive(true);
            context.Play(lightCue, lit.transform.position);
            context.Shake(transform.position, .8f, true);
        }

        private void OnWon(Encounter e)
        {
            context.Play(runCue, transform.position);
            context.DropEmbers(transform.position, embers, flameEach);
            if (_run != null) StopCoroutine(_run);
            _run = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            foreach (GameObject piece in channel)
            {
                piece.SetActive(true);
                yield return new WaitForSeconds(secondsPerPiece);
            }
            _run = null;
        }

        private void Show(bool burning)
        {
            if (_run != null) { StopCoroutine(_run); _run = null; }
            lit.SetActive(burning);
            foreach (GameObject piece in channel) piece.SetActive(burning);
        }
    }
}
