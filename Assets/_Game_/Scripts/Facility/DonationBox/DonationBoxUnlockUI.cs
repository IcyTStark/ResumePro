using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Utils.ServiceLocator;
using Nukebox.Games.CurrencySystem.Economy;
using Utils.Signals;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.CurrencyManager.Utilities;

/// <summary>
/// Handles the unlock button UI for a Donation Box
/// Shows when unlock conditions are met (uses DonationBoxUnlockConfigSO)
/// Hides after the box is unlocked
/// </summary>
public class DonationBoxUnlockUI : Singleton<DonationBoxUnlockUI>
{
    [Header("References")]
    [SerializeField] private GameObject donationBox;
    [SerializeField] private DonationBoxUnlockConfigSO unlockConfig;
    [SerializeField] private GameObject unlockParent;

    [Header("UI Elements")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Button btnUnlock;
    [SerializeField] private GameObject calloutEnabled;
    [SerializeField] private GameObject calloutDisabled;
    [SerializeField] private TextMeshProUGUI txtPrice;
    [SerializeField] private TextMeshProUGUI txtPriceDisabled;

    private ISignalManager signalManager;
    private bool isInitialized = false;
    private DonationBoxUnlockCondition unlockCondition;
    private DonationBoxMasterSaveData progressData;
    private GameObject donationBoxInstance;

    public Image IconImage => iconImage;

    protected override void Awake()
    {
        base.Awake();
        signalManager = ServiceLocator.GetService<ISignalManager>();

        if (signalManager != null)
        {
            signalManager.AddListener<OnDivinityLevelIncreased>(OnDivinityLevelChanged);
        }

        if (btnUnlock != null)
        {
            btnUnlock.onClick.AddListener(OnUnlockButtonClicked);
        }
    }

    private void Start()
    {
        Initialize();
    }

    private void OnDestroy()
    {
        if (signalManager != null)
        {
            signalManager.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelChanged);
        }

        if (btnUnlock != null)
        {
            btnUnlock.onClick.RemoveListener(OnUnlockButtonClicked);
        }
    }

    private void Initialize()
    {
        if (isInitialized)
            return;

        progressData = SaveSystemHelper.DonationBox.Data;

        // Get unlock condition from config
        if (unlockConfig != null)
        {
            unlockCondition = unlockConfig.GetUnlockCondition(0);

            if (unlockCondition == null)
            {
                Debug.LogWarning($"[DonationBoxUnlockUI] No unlock condition found for donation box 0");
            }
        }
        else
        {
            Debug.LogWarning("[DonationBoxUnlockUI] Unlock config or donation box not assigned!");
        }

        UpdateUI();

        isInitialized = true;
    }

    private void OnDivinityLevelChanged(OnDivinityLevelIncreased signal)
    {
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (unlockCondition == null)
        {
            HideUnlockButton();
            return;
        }

        // Check if already unlocked
        if (progressData.donationBoxes.Count > 0 && progressData.donationBoxes[0].isUnlocked)
        {
            if (donationBoxInstance == null)
                donationBoxInstance = Instantiate(donationBox, transform.position, Quaternion.identity);
            HideUnlockButton();
            return;
        }

        // Check if unlock condition is met (divinity/mission/etc)
        bool conditionMet = unlockCondition.IsUnlockConditionMet();

        if (conditionMet)
        {
            ShowUnlockButton();
            UpdateAffordability();
        }
        else
        {
            HideUnlockButton();
        }
    }

    private void ShowUnlockButton()
    {
        if (unlockParent != null)
        {
            unlockParent.SetActive(true);
        }
    }

    private void HideUnlockButton()
    {
        if (unlockParent != null)
        {
            unlockParent.SetActive(false);
        }
    }

    private void UpdateAffordability()
    {
        if (unlockCondition == null)
            return;

        long unlockCost = unlockCondition.unlockCost;

        // Check if player can afford
        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(
            Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya
        );
        var costMantissa = new MantissaExponent(unlockCost, 0);
        bool canAfford = collection.IsGreaterThanOrEqual(costMantissa);

        // Show/hide appropriate callout
        if (calloutEnabled != null)
        {
            calloutEnabled.SetActive(canAfford);
        }

        if (calloutDisabled != null)
        {
            calloutDisabled.SetActive(!canAfford);
        }

        // Update button interactability
        if (btnUnlock != null)
        {
            btnUnlock.interactable = canAfford;
        }

        // Update price text
        string priceText = FormatNumber(unlockCost);

        if (txtPrice != null)
        {
            txtPrice.text = priceText;
        }

        if (txtPriceDisabled != null)
        {
            txtPriceDisabled.text = priceText;
        }
    }

    private void OnUnlockButtonClicked()
    {
        if (unlockCondition == null)
        {
            Debug.LogError("[DonationBoxUnlockUI] DonationBox or unlock condition not assigned!");
            return;
        }

        if (progressData.donationBoxes.Count > 0 && progressData.donationBoxes[0].isUnlocked)
        {
            Debug.LogWarning("[DonationBoxUnlockUI] DonationBox already unlocked!");
            if (donationBoxInstance == null)
                donationBoxInstance = Instantiate(donationBox, transform.position, Quaternion.identity);
            return;
        }

        long unlockCost = unlockCondition.unlockCost;

        // Check affordability
        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(
            Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya
        );
        var costMantissa = new MantissaExponent(unlockCost, 0);
        bool canAfford = collection.IsGreaterThanOrEqual(costMantissa);

        if (!canAfford)
        {
            Debug.LogWarning($"[DonationBoxUnlockUI] Cannot afford! Need {unlockCost} punya.");

            // Optional: Show "not enough punya" feedback
            FeedbackManager.Instance?.PlayAudioClip("Error");

            return;
        }

        // Deduct cost
        EconomyManager.Instance.SpendCurrency(
            Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya,
            unlockCost
        );

        if (donationBoxInstance == null)
            donationBoxInstance = Instantiate(donationBox, transform.position, Quaternion.identity);
        if (donationBoxInstance.TryGetComponent(out DonationBox db))
        {
            db.Unlock();
        }

        // Hide the unlock button
        HideUnlockButton();

        Debug.Log($"[DonationBoxUnlockUI] Unlocked donation box 0 for {unlockCost} punya!");
    }

    private string FormatNumber(long number)
    {
        return NumberFormatter.Format(number, NumberFormatMode.Indian);
    }
}