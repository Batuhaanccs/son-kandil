using System.Collections.Generic;
using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// Turns an ordinary creature into a lord: picks a fitting move before each attack, never the same
    /// twice in a row when it has a choice, and changes the fight whenever its health crosses a line.
    /// </summary>
    [RequireComponent(typeof(Fiend))]
    public sealed class LordMind : Lord, IMoveChooser
    {
        [SerializeField] private LordData data;

        private readonly List<FiendData> _fitting = new();
        private Fiend _me;
        private FiendData _last;
        private LordKneelState _kneel;

        public LordData Data => data;
        public int Phase { get; private set; }
        public override string Title => data.title;
        public override float Life => _me.Health.Normalized;
        public override bool IsAlive => _me.IsAlive;
        public override string Words(int phase) => data.phases[phase].words;
        /// <summary>Iron turns bullets away until the lamp's fire softens it.</summary>
        public override bool Armored => !_me.IsBurning && !_me.IsReeling;
        public Fiend Body => _me;

        public void Begin(Fiend me)
        {
            _me = me;
            _kneel = new LordKneelState(me, this);
            me.Health.Damaged += OnDamaged;
            me.Health.Died += OnDied;
            me.Context.AnnounceLord(this);
        }

        private void OnDestroy()
        {
            if (_me == null) return;
            _me.Health.Damaged -= OnDamaged;
            _me.Health.Died -= OnDied;
        }

        public FiendData Next()
        {
            FiendData[] moves = data.phases[Phase].moves;
            float d = Vector3.Distance(transform.position, _me.Context.Player.position);
            _fitting.Clear();
            foreach (FiendData m in moves)
                if (m != _last && d <= m.attackRange * 1.3f && d >= m.minimumRange) _fitting.Add(m);
            _last = _fitting.Count > 0 ? _fitting[Random.Range(0, _fitting.Count)] : moves[Random.Range(0, moves.Length)];
            return _last;
        }

        private void OnDamaged(DamageInfo info)
        {
            if (!_me.IsAlive || Phase + 1 >= data.phases.Length || Life > data.phases[Phase + 1].belowHealth) return;
            Phase++;
            _me.Machine.ChangeState(_kneel);
        }

        /// <summary>The roar that ends the kneeling: the hall changes and help arrives.</summary>
        public void Roar()
        {
            LordData.Phase phase = data.phases[Phase];
            JourneyContext context = _me.Context;
            context.Shake(transform.position, 2.2f, true);
            context.AnnounceTurn(this, Phase);
            if (data.roarRing != null)
                context.Pool.Spawn(data.roarRing, transform.position, Quaternion.identity).Launch(context, gameObject, data.roarRadius, data.roarSpeed, data.roarDamage);
            for (int i = 0; i < phase.spoils; i++) context.DropAmmo(_me.Muzzle);
            context.DropEmbers(_me.Muzzle, phase.embers, _me.Data.emberFlame);
            for (int i = 0; i < phase.remedies; i++) context.DropItem(i == 0 ? PickupKind.Kimiz : PickupKind.Vigor, _me.Muzzle, true);
            _me.Call(phase.helper, phase.helperCount, data.helperLimit);
        }

        private void OnDied(DamageInfo info)
        {
            JourneyContext context = _me.Context;
            // Whatever he called, and anything else still standing in his hall, goes with him.
            foreach (Fiend f in new List<Fiend>(context.Fiends))
                if (f != _me && f.IsAlive && Vector3.Distance(f.transform.position, transform.position) < context.HallReach) f.Health.TakeDamage(new DamageInfo(f.Health.Max * 4f, DamageType.Fire, f.Muzzle, Vector3.up, context.Player.gameObject));
            context.AnnounceFall(this);
        }
    }
}
