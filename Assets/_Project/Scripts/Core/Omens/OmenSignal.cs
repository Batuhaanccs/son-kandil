namespace SonKandil.Core.Omens
{
    public readonly struct OmenSignal
    {
        public readonly NightOmen Omen;
        public readonly OmenSignalType Type;

        public OmenSignal(NightOmen omen, OmenSignalType type)
        {
            Omen = omen;
            Type = type;
        }
    }
}
