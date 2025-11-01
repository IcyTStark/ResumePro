using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    [System.Serializable]
    public class OfferingUIElement
    {
        public string offeringId;
        public Button mainButton;
        public GameObject lockedState;
        public GameObject watchAdState;
        public GameObject buyState;
        public Button watchAdButton;
        public Button buyButton;
        public GameObject watchAdDisabledState;
        public GameObject vfxGameObject;
    }
}
