using SonKandil.Economy;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    public sealed class BlessingCard : MonoBehaviour
    {
        [SerializeField] private TMP_Text title, effect, story;

        public void Show(Blessing blessing)
        {
            title.text = blessing.displayName;
            effect.text = blessing.description;
            story.text = blessing.flavour;
        }
    }
}
