using System;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A hearth of the old people. Lighting it feeds the kandil, heals, and becomes the place to wake up.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Hearth : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private JourneyContext context;
        [SerializeField] private Transform wakePoint;
        [SerializeField] private GameObject lit;
        [SerializeField, Min(0)] private float heal = 40f;
        [SerializeField] private SoundCue lightCue;

        public string Id => id;
        public Transform WakePoint => wakePoint != null ? wakePoint : transform;
        public bool IsLit { get; private set; }
        public event Action<Hearth> Lit;

        private void Awake() => lit.SetActive(IsLit);

        public void SetLit(bool value)
        {
            IsLit = value;
            lit.SetActive(value);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.transform != context.Player) return;
            context.Lamp.SetFlame(100f);
            if (IsLit) return;
            SetLit(true);
            context.PlayerHealth.Heal(heal);
            context.Play(lightCue, transform.position);
            Lit?.Invoke(this);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.transform == context.Player) context.Lamp.SetFlame(100f);
        }
    }
}
