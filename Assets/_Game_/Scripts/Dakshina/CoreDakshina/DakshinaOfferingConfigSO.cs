using UnityEngine;

namespace Nukebox.Games.Dakshina.CoreDakshina
{
    [System.Serializable]
    public class DakshinaData : BaseOfferingData
    {
        [Header("Dakshina Specific")]
        public int donationAmount;
        public string currencySymbol = "₹";
    }

    [CreateAssetMenu(fileName = "DakshinaOfferingConfig", menuName = "Configs/Offerings/DakshinaOfferingConfig")]
    public class DakshinaOfferingConfigSO : BaseOfferingConfigSO<DakshinaData>
    {
        [Header("Dakshina Specific Settings")]
        [SerializeField] private bool showCurrencySymbol = true;

        public bool ShowCurrencySymbol => showCurrencySymbol;
    }

    [System.Serializable]
    public class DakshinaUIElement : BaseOfferingUIElement
    {
        // Add dakshina-specific UI elements if needed
    }
}
