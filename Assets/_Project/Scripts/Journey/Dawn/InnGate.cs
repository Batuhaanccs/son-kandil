using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The gate of the caravanserai. This morning it opens by itself. Behind the vaulted passage lies the court,
    /// a painting that grows brighter with every step until nothing but light is left.
    /// </summary>
    public sealed class InnGate : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private Transform left, right;
        [SerializeField] private Collider shut, exit;
        [SerializeField] private Renderer court;
        [SerializeField] private Light[] lights = System.Array.Empty<Light>();
        [Tooltip("Brightness of the court seen from afar and from the end of the passage, and the metres between which it rises.")]
        [SerializeField] private Vector2 bright = new(1.1f, 6f), approach = new(16f, 2f);
        [SerializeField] private float angle = 105f;
        [SerializeField, Min(.1f)] private float seconds = 5f;
        [SerializeField] private SoundCue openCue;

        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private Quaternion _left, _right;
        private float[] _power;
        private MaterialPropertyBlock _block;
        private float _open;
        private bool _opening;

        private void Awake()
        {
            _left = left.localRotation;
            _right = right.localRotation;
            _power = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) _power[i] = lights[i].intensity;
            _block = new MaterialPropertyBlock();
            exit.enabled = false;
            Shine(0f);
        }

        // It is always there, only as dark as the night in front of it.
        private void Shine(float day)
        {
            float near = Mathf.InverseLerp(approach.x, approach.y, Vector3.Distance(context.Player.position, exit.transform.position));
            float k = day * Mathf.Lerp(bright.x, bright.y, near * near);
            court.GetPropertyBlock(_block);
            _block.SetColor(ColorId, new Color(k, k * Mathf.Lerp(1f, .93f, near), k * Mathf.Lerp(1f, .8f, near)));
            court.SetPropertyBlock(_block);
            for (int i = 0; i < lights.Length; i++) lights[i].intensity = _power[i] * day * (1f + near);
        }

        public void Open()
        {
            if (_opening) return;
            _opening = true;
            shut.enabled = false;
            exit.enabled = true;
            context.Play(openCue, transform.position);
        }

        private void Update()
        {
            if (!_opening) return;
            Shine(Mathf.SmoothStep(0f, 1f, _open));
            if (_open >= 1f) return;
            _open = Mathf.MoveTowards(_open, 1f, Time.deltaTime / seconds);
            float a = angle * Mathf.SmoothStep(0f, 1f, _open);
            left.rotation = Quaternion.AngleAxis(-a, Vector3.up) * (left.parent.rotation * _left);
            right.rotation = Quaternion.AngleAxis(a, Vector3.up) * (right.parent.rotation * _right);
        }
    }
}
