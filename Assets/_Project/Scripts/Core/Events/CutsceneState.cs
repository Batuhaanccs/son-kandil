using UnityEngine;

namespace SonKandil.Core.Events
{
    public static class CutsceneState
    {
        private static BoolEventChannel _active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => _active = null;

        public static bool IsPlaying(BoolEventChannel channel) => channel != null && channel == _active;

        public static void SetPlaying(BoolEventChannel channel, bool playing)
        {
            if (channel == null) return;
            _active = playing ? channel : null;
            channel.Raise(playing);
        }
    }
}
