using UnityEngine;

namespace SonKandil.AI.Agents.AlKarisi
{
    /// <summary>
    /// Stands over the kandil and blows it out. Takes a few seconds: being spotted, shot or shoved
    /// in that time interrupts it (the brain switches to Scream).
    /// </summary>
    public sealed class AlKarisiSnuffState : AlKarisiState
    {
        private float _timer;

        public AlKarisiSnuffState(AlKarisiBrain brain) : base(brain) { }
        public override string Name => "Snuff";

        /// <summary>0..1, for the debug overlay.</summary>
        public float Progress => Data.snuffDuration > 0f ? Mathf.Clamp01(_timer / Data.snuffDuration) : 1f;

        public override void Enter()
        {
            Motor.Stop();
            _timer = 0f;
            Brain.Sprite.SpeedFactor = 1f;
            Brain.Sprite.Play(Data.snuffFrames, 1f, loop: true);
        }

        public override void Tick(float dt)
        {
            var kandil = Brain.Kandil;
            if (kandil == null || !kandil.IsLit) { Brain.Machine.ChangeState(Brain.Flee); return; }
            Motor.FaceTowards(kandil.Position);
            _timer += dt;
            if (_timer < Data.snuffDuration) return;
            kandil.Snuff();
            Brain.Machine.ChangeState(Brain.Flee);
        }
    }
}
