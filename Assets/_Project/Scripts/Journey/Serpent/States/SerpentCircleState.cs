using System.Collections.Generic;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Swims around the shaft and chooses the next attack. The heavy ones wait until it passes the player.</summary>
    public sealed class SerpentCircleState : SerpentState
    {
        // The player must be this far ahead around the ring (radians) for a breath or a bite.
        private const float Nearest = .15f, Farthest = 1.15f, FarthestInPit = 2.2f;
        // After this many light attacks in a row it waits for a pass and uses a heavy one.
        private const int MostLight = 1;
        private readonly List<SerpentState> _fitting = new();
        private SerpentState _last, _lastHeavy;
        private float _rest;
        private int _light;

        public SerpentCircleState(SerpentLord me) : base(me) { }
        public override string Name => "Circle";

        public override void Enter()
        {
            base.Enter();
            _rest = Random.Range(Data.pause.x, Data.pause.y) * Context.Hardship.Current.attackPause * (Me.Raging ? Data.ragePause : 1f);
            Me.Pose(SerpentPose.Calm);
        }

        protected override void Run(float dt)
        {
            Me.Cruise(Data.circleSpeed, dt);
            Me.LeadWithHead(.35f);
            if (Elapsed < _rest || !Me.InReach) return;

            float gap = Me.Orbit.Gap(Feet);
            bool deep = Me.Stage == SerpentStage.Pit, passing = gap > Nearest && gap < (deep ? FarthestInPit : Farthest);
            _fitting.Clear();
            // Fire and teeth take turns, so a fight always shows both.
            if (passing) _fitting.Add(_lastHeavy = _lastHeavy == Me.Breath ? Me.Bite : Me.Breath);
            else if (Elapsed < _rest + .5f || _light >= MostLight && Elapsed < _rest + 5f) return; // a pass may be close
            else if (Me.Sees(Context.PlayerChest)) Add(Me.Spit);
            if (deep && !passing) Add(Me.Tail);
            if (Me.Raging && !passing) Add(Me.Rain);
            if (_fitting.Count == 0) return;
            _last = _fitting[Random.Range(0, _fitting.Count)];
            _light = passing ? 0 : _light + 1;
            Me.Go(_last);
        }

        private void Add(SerpentState move)
        {
            if (move != _last) _fitting.Add(move);
        }
    }
}
