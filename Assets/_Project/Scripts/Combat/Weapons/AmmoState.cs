namespace SonKandil.Combat
{
    /// <summary>Ammo snapshot for the HUD. Reserve is -1 when infinite.</summary>
    public readonly struct AmmoState
    {
        public readonly int Magazine;
        public readonly int MagazineSize;
        public readonly int Reserve;
        public readonly bool Reloading;
        public readonly bool Recovered;

        public AmmoState(int magazine, int magazineSize, int reserve, bool reloading, bool recovered = false)
        {
            Magazine = magazine;
            MagazineSize = magazineSize;
            Reserve = reserve;
            Reloading = reloading;
            Recovered = recovered;
        }
    }
}
