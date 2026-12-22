using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>Small pictures of the boons carried, at the top of the view.</summary>
    public sealed class BoonRow : MonoBehaviour
    {
        [SerializeField] private Boons boons;
        [SerializeField] private RawImage[] pictures = System.Array.Empty<RawImage>();

        private void OnEnable()
        {
            boons.Changed += Show;
            Show();
        }

        private void OnDisable() => boons.Changed -= Show;

        private void Show()
        {
            for (int i = 0; i < pictures.Length; i++)
            {
                bool on = i < boons.Taken.Count;
                pictures[i].transform.parent.gameObject.SetActive(on);
                if (!on) continue;
                pictures[i].texture = boons.Taken[i].art;
                pictures[i].uvRect = boons.Taken[i].artCell;
            }
        }
    }
}
