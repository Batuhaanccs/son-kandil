namespace SonKandil.Journey
{
    /// <summary>Gives a creature more than one way to attack. Asked before every blow.</summary>
    public interface IMoveChooser
    {
        void Begin(Fiend me);
        FiendData Next();
    }
}
