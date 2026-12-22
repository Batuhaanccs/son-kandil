using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The iron mountain's gate: glows a little more for every forge that is won, and melts away when its door is told to open.</summary>
    [RequireComponent(typeof(SlidingDoor))]
    public sealed class MoltenGate : MonoBehaviour
    {
        [SerializeField] private Encounter[] forges = Array.Empty<Encounter>();
        [SerializeField] private Renderer[] iron = Array.Empty<Renderer>();
        [SerializeField] private Collider body;
        [SerializeField] private Light glow;
        [SerializeField] private ParticleSystem drips;
        [Tooltip("Heat of the iron once every forge burns; melting takes it to 1.")]
        [SerializeField, Range(0, 1)] private float forgedHeat = .7f;
        [SerializeField, Min(.05f)] private float heatPerSecond = .22f;
        [Tooltip("The way is free once this share has melted.")]
        [SerializeField, Range(0, 1)] private float passable = .75f;
        [SerializeField, Min(0)] private float glowIntensity = 60f;

        private static readonly int HeatId = Shader.PropertyToID("_Heat"), MeltId = Shader.PropertyToID("_Melt");
        private SlidingDoor _door;
        private MaterialPropertyBlock _block;
        private float _heat;

        private void Awake()
        {
            _door = GetComponent<SlidingDoor>();
            _block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            int won = 0;
            foreach (Encounter e in forges) if (e.Cleared) won++;
            float target = _door.IsOpen ? 1f : forges.Length > 0 ? forgedHeat * won / forges.Length : 0f;
            _heat = Mathf.MoveTowards(_heat, target, heatPerSecond * Time.deltaTime);
            float melt = _door.Openness;
            _block.SetFloat(HeatId, _heat);
            _block.SetFloat(MeltId, melt);
            foreach (Renderer r in iron)
            {
                r.SetPropertyBlock(_block);
                r.enabled = melt < 1f;
            }
            body.enabled = melt < passable;
            glow.intensity = glowIntensity * _heat * _heat * (1f + .12f * Mathf.Sin(Time.time * 5.3f)) * (1f - .7f * melt);
            bool dripping = melt > 0f && melt < 1f;
            if (dripping != drips.isEmitting) { if (dripping) drips.Play(); else drips.Stop(); }
        }
    }
}
