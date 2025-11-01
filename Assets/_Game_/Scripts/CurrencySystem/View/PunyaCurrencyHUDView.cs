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
    public class PunyaCurrencyHUDView : MonoBehaviour
    {
        #region Variables
        [SerializeField] private CurrencyType currencyType;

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
            string amount = NumberFormatter.Format(currencyCollection.Amount, NumberFormatMode.Indian);
            if (currencyText)
                currencyText.text = $"{amount}";
        }
        #endregion
    }
}
