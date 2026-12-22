using System;
using System.Collections;
using System.Collections.Generic;
using SonKandil.Core.Audio;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// A scripted fight: walking into its volume closes the doors, waves arrive one after another and the
    /// doors open again when the last creature falls. Sleeping creatures wait in place and lock nothing.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Encounter : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private JourneyContext context;
        [SerializeField] private SpawnPoint[] points = Array.Empty<SpawnPoint>();
        [Tooltip("Closed while the fight lasts.")]
        [SerializeField] private SlidingDoor[] seals = Array.Empty<SlidingDoor>();
        [Tooltip("Opened when the fight is won.")]
        [SerializeField] private SlidingDoor[] rewards = Array.Empty<SlidingDoor>();
        [Tooltip("Walking in does nothing until all of these are won.")]
        [SerializeField] private Encounter[] requires = Array.Empty<Encounter>();
        [Tooltip("Never starts by walking in; something else calls Begin (a forge that is lit).")]
        [SerializeField] private bool byHand;
        [Tooltip("The next wave starts when this many creatures of the fight are left.")]
        [SerializeField, Min(0)] private int nextWaveAt = 2;
        [SerializeField, Min(0)] private float waveDelay = 1.1f;
        [SerializeField] private PooledObject arrivalEffect;
        [SerializeField] private SoundCue startCue, clearCue, arrivalCue;

        public string Id => id;
        /// <summary>A fight that shuts or opens a way is worth a checkpoint of its own.</summary>
        public bool IsMilestone => byHand || seals.Length > 0 || rewards.Length > 0;
        public bool Started { get; private set; }
        public bool Cleared { get; private set; }
        public int CreatureCount => points.Length;
        /// <summary>Creatures of this fight that fell since it was last prepared.</summary>
        public int Slain { get; private set; }
        public event Action<Encounter> Began, Won;
        /// <summary>The fight was set up again: new chapter or a return to the last checkpoint.</summary>
        public event Action<Encounter> Prepared;

        private bool Ready
        {
            get
            {
                foreach (Encounter e in requires) if (!e.Cleared) return false;
                return true;
            }
        }

        private readonly HashSet<Fiend> _mine = new();
        private Coroutine _routine;

        private void OnEnable() => context.FiendDied += OnFiendDied;
        private void OnDisable() => context.FiendDied -= OnFiendDied;

        /// <summary>Puts the sleeping creatures in place. Called when the chapter starts or a checkpoint reloads.</summary>
        public void Prepare(bool alreadyCleared)
        {
            if (_routine != null) StopCoroutine(_routine);
            _mine.Clear();
            Started = Cleared = alreadyCleared;
            foreach (SlidingDoor d in seals) d.SetOpen(true, true);
            foreach (SlidingDoor d in rewards) d.SetOpen(alreadyCleared, true);
            Slain = alreadyCleared ? points.Length : 0;
            Prepared?.Invoke(this);
            if (alreadyCleared) return;
            foreach (SpawnPoint p in points)
                if (p.asleep) _mine.Add(context.Spawn(p.fiend, p.transform.position, p.transform.rotation, false));
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Started || byHand || other.transform != context.Player || !Ready) return;
            Begin();
        }

        // The last condition may be met while the player already stands inside.
        private void OnTriggerStay(Collider other)
        {
            if (requires.Length > 0) OnTriggerEnter(other);
        }

        public void Begin()
        {
            if (Started) return;
            Started = true;
            foreach (SlidingDoor d in seals) d.SetOpen(false);
            context.Play(startCue, context.Player.position);
            Began?.Invoke(this);
            _routine = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            int last = -1;
            foreach (SpawnPoint p in points) if (!p.asleep) last = Mathf.Max(last, p.wave);
            for (int wave = 0; wave <= last; wave++)
            {
                if (wave > 0) yield return new WaitForSeconds(waveDelay);
                float start = Time.time;
                var pending = new List<SpawnPoint>();
                foreach (SpawnPoint p in points) if (!p.asleep && p.wave == wave) pending.Add(p);
                pending.Sort((a, b) => a.delay.CompareTo(b.delay));
                foreach (SpawnPoint p in pending)
                {
                    while (Time.time - start < p.delay) yield return null;
                    context.Effect(arrivalEffect, p.transform.position + Vector3.up * (.2f + p.fiend.hover), Quaternion.identity);
                    context.Play(arrivalCue, p.transform.position);
                    yield return new WaitForSeconds(.12f);
                    _mine.Add(context.Spawn(p.fiend, p.transform.position, p.transform.rotation, true));
                }
                int threshold = wave == last ? 0 : nextWaveAt;
                while (_mine.Count > threshold) yield return null;
            }
            while (_mine.Count > 0) yield return null;
            Cleared = true;
            _routine = null;
            foreach (SlidingDoor d in seals) d.SetOpen(true);
            foreach (SlidingDoor d in rewards) d.SetOpen(true);
            context.Play(clearCue, context.Player.position);
            Won?.Invoke(this);
        }

        private void OnFiendDied(Fiend fiend)
        {
            if (_mine.Remove(fiend)) Slain++;
        }
    }
}
