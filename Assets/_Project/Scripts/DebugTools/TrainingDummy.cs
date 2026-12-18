using System.Collections;
using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.DebugTools
{
    /// <summary>Test target for weapons: flashes when hit, hides on death and respawns.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Collider[] colliders;
        [SerializeField] private Color hitColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField, Min(0)] private float flashTime = 0.08f;
        [SerializeField, Min(0)] private float respawnDelay = 2f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private Health _health;
        private MaterialPropertyBlock _block;
        private Color[] _baseColors;
        private float _flashUntil;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _block = new MaterialPropertyBlock();
            _baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                _baseColors[i] = renderers[i].sharedMaterial.GetColor(BaseColor);
        }

        private void OnEnable()
        {
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
        }

        private void OnDamaged(DamageInfo info)
        {
            _flashUntil = Time.time + flashTime;
            SetColor(true);
        }

        private void Update()
        {
            if (_flashUntil > 0f && Time.time >= _flashUntil)
            {
                _flashUntil = 0f;
                SetColor(false);
            }
        }

        private void OnDied(DamageInfo info) => StartCoroutine(Respawn());

        private IEnumerator Respawn()
        {
            SetVisible(false);
            yield return new WaitForSeconds(respawnDelay);
            _health.ResetHealth();
            SetVisible(true);
        }

        private void SetVisible(bool visible)
        {
            foreach (var r in renderers) r.enabled = visible;
            foreach (var c in colliders) c.enabled = visible;
        }

        private void SetColor(bool hit)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColor, hit ? hitColor : _baseColors[i]);
                renderers[i].SetPropertyBlock(_block);
            }
        }
    }
}
