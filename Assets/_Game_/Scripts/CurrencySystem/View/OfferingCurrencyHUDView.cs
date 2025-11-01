using Nukebox.Games.CurrencyManager.Interfaces;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using TMPro;
using UnityEngine;

namespace Nukebox.Games.CurrencySystem.View
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class OfferingCurrencyHUDView : MonoBehaviour
    {
        #region Variables
        [SerializeField] private CurrencyType currencyType = CurrencyType.offering;

        private TextMeshProUGUI currencyText;

        private ICreditableCollection<CurrencyType, MantissaExponent> currencyCollection;
        #endregion

        #region Methods
        private void Awake()
        {
            var creditManager = EconomyManager.Instance.CreditManager;
            currencyCollection = creditManager?.GetCreditCollection(currencyType) ?? null;
            TryGetComponent(out currencyText);
        }

        private void Start()
        {
            if (currencyCollection != null)
            {
                currencyCollection.OnValueChangedEvent += OnValueChanged;
                UpdateCurrencyDisplay();
            }
        }

        private void OnDestroy()
        {
            if (currencyCollection != null)
            {
                currencyCollection.OnValueChangedEvent -= OnValueChanged;
            }
        }

        private void OnValueChanged(CurrencyType currency, MantissaExponent newAmount)
        {
            if (currency == currencyType)
            {
                UpdateCurrencyDisplay();
            }
        }

        private void UpdateCurrencyDisplay()
        {
            // For offerings, we'll display as a simple long value since they don't need complex formatting
            long offeringAmount = EconomyManager.Instance.GetOfferingAmount();
            
            if (currencyText)
            {
                // Format with thousand separators for readability
                currencyText.text = offeringAmount.ToString("N0");
            }
        }
        #endregion
    }
}