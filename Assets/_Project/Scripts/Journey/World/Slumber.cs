using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A sleeping lord drawn in the level until it rises; the living creature takes its place.</summary>
    public sealed class Slumber : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private Encounter encounter;
        [SerializeField] private GameObject sleeper;
        [Tooltip("How much the sleeper swells with each breath, and how long a breath takes.")]
        [SerializeField, Range(0, .2f)] private float breath = .035f;
        [SerializeField, Min(.5f)] private float breathSeconds = 4.5f;

        private Vector3 _size;

        private void Awake() => _size = sleeper.transform.localScale;

        private void OnEnable()
        {
            encounter.Prepared += OnPrepared;
            context.LordRose += OnRose;
        }

        private void OnDisable()
        {
            encounter.Prepared -= OnPrepared;
            context.LordRose -= OnRose;
        }

        private void OnPrepared(Encounter e) => sleeper.SetActive(!e.Started);
        private void OnRose(LordMind lord) => sleeper.SetActive(false);

        private void Update()
        {
            if (!sleeper.activeSelf) return;
            float k = Mathf.Sin(Time.time * Mathf.PI * 2f / breathSeconds) * breath;
            sleeper.transform.localScale = new Vector3(_size.x * (1f - k * .4f), _size.y * (1f + k), _size.z);
        }
    }
}
