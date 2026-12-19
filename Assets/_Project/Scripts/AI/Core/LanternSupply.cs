using Unity.AI.Navigation;
using UnityEngine;

namespace SonKandil.AI.Core
{
    /// <summary>
    /// Extra lanterns bought in the shop. Each one is placed in the scene already (inactive) with a
    /// "LitLantern" NavMesh modifier volume; switching it on and rebuilding the NavMesh makes the lit
    /// ground expensive for the Al karısı (she shuns light), so her dark route gets longer. Costs only:
    /// she is never blocked, at worst she walks through the light where the player can spot her.
    /// </summary>
    public sealed class LanternSupply : MonoBehaviour
    {
        [Tooltip("Extra lanterns, inactive until bought, lit in this order.")]
        [SerializeField] private GameObject[] extraLanterns = System.Array.Empty<GameObject>();
        [Tooltip("The level NavMesh, rebuilt in the background after a lantern is placed.")]
        [SerializeField] private NavMeshSurface surface;

        public int Placed { get; private set; }
        public int Capacity => extraLanterns.Length;
        public bool CanPlace => Placed < extraLanterns.Length;

        private void Awake()
        {
            foreach (GameObject l in extraLanterns) if (l != null) l.SetActive(false);
        }

        public bool Place()
        {
            if (!CanPlace) return false;
            extraLanterns[Placed++].SetActive(true);
            if (surface != null && surface.navMeshData != null) surface.UpdateNavMesh(surface.navMeshData);
            return true;
        }
    }
}
