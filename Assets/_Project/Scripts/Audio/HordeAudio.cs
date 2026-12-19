using SonKandil.AI.Horde;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Audio
{
    /// <summary>
    /// Gives the swarm a voice without one AudioSource per creature: death squeals where an agent
    /// dies, and every so often a bark from a random living agent near the listener. The bark rate
    /// rises with the crowd size, so a big wave sounds like a big wave.
    /// </summary>
    public sealed class HordeAudio : MonoBehaviour
    {
        [SerializeField] private HordeManager horde;
        [SerializeField] private SoundEventChannel channel;
        [SerializeField] private Transform listener;
        [SerializeField] private SoundCue deathCue;
        [SerializeField] private SoundCue barkCue;

        [Tooltip("Barks per second with a single agent, and the cap for a full wave.")]
        [SerializeField] private Vector2 barksPerSecond = new Vector2(0.25f, 2.5f);
        [Tooltip("Agent count at which the bark rate reaches its cap.")]
        [SerializeField, Min(1)] private int crowdForMaxRate = 40;
        [Tooltip("Only agents within this distance of the listener bark.")]
        [SerializeField, Min(1f)] private float barkRadius = 30f;

        private float _barkTimer;

        private void OnEnable() { if (horde != null) horde.AgentKilled += OnKilled; }
        private void OnDisable() { if (horde != null) horde.AgentKilled -= OnKilled; }

        private void OnKilled(HordeAgent agent, DamageInfo info)
        {
            // Sunlight kills a whole wave at once at dawn; let that be quiet.
            if (info.Type == DamageType.Sunlight) return;
            channel.Play(deathCue, agent.transform.position + Vector3.up * 0.5f);
        }

        private void Update()
        {
            if (horde == null || listener == null) return;
            var agents = horde.Agents;
            int n = agents.Count;
            if (n == 0) return;
            float rate = Mathf.Lerp(barksPerSecond.x, barksPerSecond.y, Mathf.Clamp01(n / (float)crowdForMaxRate));
            _barkTimer -= Time.deltaTime * rate;
            if (_barkTimer > 0f) return;
            _barkTimer = Random.Range(0.6f, 1.4f);

            // A few random probes are cheaper than sorting the crowd by distance.
            for (int tries = 0; tries < 4; tries++)
            {
                var a = agents[Random.Range(0, n)];
                if (a == null || a.State == HordeAgent.AgentState.Dying) continue;
                Vector3 p = a.transform.position;
                if ((p - listener.position).sqrMagnitude > barkRadius * barkRadius) continue;
                channel.Play(barkCue, p + Vector3.up * 0.5f);
                return;
            }
        }
    }
}
