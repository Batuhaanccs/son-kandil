using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>Puts the wallet back to its starting gold when the scene loads (new run or restart).</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class WalletInitializer : MonoBehaviour
    {
        [SerializeField] private GoldWallet wallet;

        private void Awake()
        {
            if (wallet != null) wallet.ResetToStart();
        }
    }
}
