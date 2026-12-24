using System;
using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The sun, carried home in the kandil. The flame no longer burns down, and every creature its
    /// light touches burns: what the player had to protect from the dark now drives the dark away.
    /// </summary>
    public sealed class SunLamp : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private HandLamp lamp;
        [Tooltip("The chapter begins with the sun already in the lamp.")]
        [SerializeField] private bool fromTheStart;
        [Header("Reach of the light")]
        [SerializeField, Min(1)] private float radius = 9f;
        [SerializeField, Min(0)] private float damage = 24f;
        [SerializeField, Min(.05f)] private float every = .3f;
        [SerializeField] private LayerMask walls = 1 << 6;
        [Header("Look and sound")]
        [SerializeField] private Renderer halo;
        [SerializeField] private AudioSource hum;
        [SerializeField, Range(0, 1)] private float humVolume = .3f;
        [SerializeField] private SoundCue burnCue;

        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private readonly List<Fiend> _touched = new();
        private MaterialPropertyBlock _block;
        private float _next, _nextVoice, _share;

        public bool IsLit { get; private set; }
        public float Radius => radius;
        public event Action Kindled;

        private void Awake() => _block = new MaterialPropertyBlock();

        private void Start()
        {
            Fill(0f);
            if (fromTheStart) Kindle();
        }

        /// <summary>How much of the sun is in the lamp, 0 to 1.</summary>
        public void Fill(float k)
        {
            lamp.Sun = k;
            if (halo != null)
            {
                halo.enabled = k > 0f;
                halo.GetPropertyBlock(_block);
                _block.SetFloat(AlphaId, k);
                halo.SetPropertyBlock(_block);
            }
            _share = k;
        }

        /// <summary>It hums only while the world moves.</summary>
        private void Hum()
        {
            if (hum == null) return;
            hum.volume = Mathf.MoveTowards(hum.volume, Time.timeScale > 0f ? humVolume * _share : 0f, Time.unscaledDeltaTime * 1.5f);
            if (hum.volume > 0f && !hum.isPlaying) hum.Play();
            else if (hum.volume <= 0f && hum.isPlaying) hum.Stop();
        }

        public void Kindle()
        {
            Fill(1f);
            lamp.SetFlame(lamp.MaxFlame);
            lamp.Flare(1f);
            IsLit = true;
            Kindled?.Invoke();
        }

        public void PutOut()
        {
            IsLit = false;
            Fill(0f);
        }

        private void Update()
        {
            Hum();
            if (!IsLit || Time.time < _next || !context.PlayerHealth.IsAlive) return;
            _next = Time.time + every;
            Vector3 light = context.PlayerChest;
            _touched.Clear();
            for (int i = 0; i < context.Fiends.Count; i++)
            {
                Fiend f = context.Fiends[i];
                if (f.IsAlive && (f.Muzzle - light).sqrMagnitude < radius * radius && !Physics.Linecast(light, f.Muzzle, walls, QueryTriggerInteraction.Ignore)) _touched.Add(f);
            }
            foreach (Fiend f in _touched)
            {
                if (!f.IsBurning && Time.time > _nextVoice)
                {
                    _nextVoice = Time.time + .12f;
                    context.Play(burnCue, f.Muzzle);
                }
                f.Ignite(1.2f);
                Vector3 away = (f.transform.position - context.Player.position).normalized;
                f.Health.TakeDamage(new DamageInfo(damage, DamageType.Fire, f.Muzzle, away, context.Player.gameObject));
            }
        }
    }
}
