using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A curtain of living dark across a passage. Only the kandil's burst tears it.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ShadowWard : MonoBehaviour, ILampReactive
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private Renderer curtain;
        [SerializeField] private SoundCue tearCue;
        [SerializeField, Min(.1f)] private float tearSeconds = .7f;

        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        private MaterialPropertyBlock _block;
        private float _torn = -1f;

        public void OnLampBurst(Vector3 from)
        {
            if (_torn >= 0f) return;
            _torn = 0f;
            GetComponent<Collider>().enabled = false;
            context.Play(tearCue, transform.position);
        }

        private void Update()
        {
            if (_torn < 0f) return;
            _torn += Time.deltaTime / tearSeconds;
            _block ??= new MaterialPropertyBlock();
            _block.SetFloat(DissolveId, Mathf.Clamp01(_torn));
            curtain.SetPropertyBlock(_block);
            if (_torn >= 1f) gameObject.SetActive(false);
        }
    }
}
