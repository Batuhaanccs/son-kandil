namespace SonKandil.Combat
{
    /// <summary>Anything that can be hit: health components, hitboxes, the gate, barrels.</summary>
    public interface IDamageable
    {
        bool CanTakeDamage { get; }

        /// <summary>
        /// Identifies the owner that actually loses health. Several hitboxes of one enemy share it,
        /// so a single bullet never damages the same enemy twice.
        /// </summary>
        int OwnerId { get; }

        void TakeDamage(in DamageInfo info);
    }
}
