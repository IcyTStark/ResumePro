using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Utils.ServiceLocator;
using Nukebox.Games.CurrencySystem.Economy;
using System.Collections;
using Utils.Signals;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.Mission;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.StaticCoroutineScheduler;
using Nukebox.Games.MissionSystem.UI;
using System;
using Nukebox.Games.Core;
using PrimaryMeta;
using Nukebox.Games.Mission.Manager;

/// <summary>
/// Controls the Donation Box upgrade popup UI (Canvas_Donation)
/// Manages the upgrade menu with Generation (Bhakts) and Storage (Special) sections
/// </summary>
public class DonationBoxPopupController : MonoBehaviour
{
    [Header("Main References")]
    [SerializeField] private GameObject donationParent;
    private DonationBox currentDonationBox;
    [SerializeField] private Transform missionCard;

    #region Header Section
    [Header("Header")]
    [SerializeField] private TextMeshProUGUI txtHeading;
    [SerializeField] private TextMeshProUGUI txtLevel;
    [SerializeField] private Image iconHeader;

    [Header("Upgrade Configuration")]
    [SerializeField] private DonationBoxUpgradesSO upgradeConfig;
    #endregion

    #region Description
    [Header("Description")]
    [SerializeField] private TextMeshProUGUI txtDescription;
    #endregion

    #region Bhakts Section (Generation Upgrade)
    [Header("Generation (Bhakts Section)")]
    [SerializeField] private GameObject bhaktsSection;
    [SerializeField] private TextMeshProUGUI txtBhaktsHeading;
    [SerializeField] private TextMeshProUGUI txtBhaktsDescription;
    [SerializeField] private Slider bhaktsSlider;
    [SerializeField] private Image bhaktsSliderFill;
    [SerializeField] private TextMeshProUGUI txtBhaktsCurrentValue;
    [SerializeField] private TextMeshProUGUI txtBhaktsNextValue;
    [SerializeField] private GameObject bhaktsArrow;
    [SerializeField] private TextMeshProUGUI txtBhaktsMaxLevel;
    [SerializeField] private Image bhaktsIcon;
    [SerializeField] private Button btnBhaktsBuy;
    [SerializeField] private TextMeshProUGUI txtBhaktsUpgrade;
    [SerializeField] private TextMeshProUGUI txtBhaktsBuy;
    [SerializeField] private GameObject btnBhaktsDisabled;
    [SerializeField] private GameObject bhaktsTooltip;
    [SerializeField] private TextMeshProUGUI txtBhaktsRenovate;
    #endregion

    #region Special Section (Storage Upgrade)
    [Header("Storage (Special Section)")]
    [SerializeField] private GameObject specialSection;
    [SerializeField] private TextMeshProUGUI txtSpecialHeading;
    [SerializeField] private TextMeshProUGUI txtSpecialDescription;
    [SerializeField] private Slider specialSlider;
    [SerializeField] private Image specialSliderFill;
    [SerializeField] private TextMeshProUGUI txtSpecialCurrentValue;
    [SerializeField] private TextMeshProUGUI txtSpecialNextValue;
    [SerializeField] private GameObject specialArrow;
    [SerializeField] private TextMeshProUGUI txtSpecialMaxLevel;
    [SerializeField] private Image specialIcon;
    [SerializeField] private Button btnSpecialBuy;
    [SerializeField] private TextMeshProUGUI txtSpecialUpgrade;
    [SerializeField] private TextMeshProUGUI txtSpecialBuy;
    [SerializeField] private GameObject btnSpecialDisabled;
    [SerializeField] private GameObject specialTooltip;
    [SerializeField] private TextMeshProUGUI txtSpecialRenovate;
    #endregion

    #region Close Button
    [Header("Close")]
    [SerializeField] private Button btnClose;
    #endregion

    #region Icons
    [Header("Icons")]
    [SerializeField] private Sprite generationIcon;
    [SerializeField] private Sprite storageIcon;
    [SerializeField] private Sprite donationBoxHeaderIcon;
    #endregion


    private ISignalManager signalManager;
    private Coroutine missionCardCoroutine;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        if (signalManager != null)
        {
            signalManager.AddListener<OpenDonationBoxUISignal>(OnOpenDonationBoxUI);
        }

        SetupButtonListeners();

        // Subscribe to language change event
        if (LocalizationManager.Instance?.LanguageProvider != null)
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += UpdateText;
        }

        // Hide popup initially
        if (donationParent != null)
            donationParent.SetActive(false);
    }

    private void OnDestroy()
    {
        if (signalManager != null)
        {
            signalManager.RemoveListener<OpenDonationBoxUISignal>(OnOpenDonationBoxUI);
        }

        // Subscribe to language change event
        if (LocalizationManager.Instance?.LanguageProvider != null)
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= UpdateText;
        }

        RemoveButtonListeners();
    }

    private void UpdateText()
    {
        // Only update if the popup is open and we have a donation box
        if (currentDonationBox == null || !donationParent.activeSelf)
            return;

        // Update header level text
        if (txtLevel != null)
        {
            var levelLoca = LocalizationManager.Instance.Service.Get("Level_level", txtLevel);
            txtLevel.text = levelLoca.Replace("{0}", $"{currentDonationBox.FacilityLevel}");
        }

        // Update generation section max level text
        if (txtBhaktsMaxLevel != null && txtBhaktsMaxLevel.gameObject.activeSelf)
        {
            txtBhaktsMaxLevel.text = LocalizationManager.Instance.Service.Get("Max_Serve", txtBhaktsMaxLevel);
        }

        // Update generation button text if at max level
        if (txtBhaktsBuy != null && currentDonationBox.GenerationLevel >= (upgradeConfig?.GetMaxGenerationLevel() ?? 50))
        {
            txtBhaktsBuy.text = LocalizationManager.Instance.Service.Get("Max_Serve", txtBhaktsBuy);
        }

        // Update storage section max level text
        if (txtSpecialMaxLevel != null && txtSpecialMaxLevel.gameObject.activeSelf)
        {
            txtSpecialMaxLevel.text = LocalizationManager.Instance.Service.Get("Max_Serve", txtSpecialBuy);
        }

        // Update storage button text if at max level
        if (txtSpecialBuy != null && currentDonationBox.StorageLevel >= (upgradeConfig?.GetMaxStorageLevel() ?? 10))
        {
            txtSpecialBuy.text = LocalizationManager.Instance.Service.Get("Max_Serve", txtSpecialBuy);
        }
    }

    private void SetupButtonListeners()
    {
        if (btnBhaktsBuy != null)
        {
            if (btnBhaktsBuy is HoldButton holdButton)
            {
                holdButton.AssignButtonFunction(() =>
                {
                    OnGenerationUpgradeClicked();
                });
            }

        }

        if (btnSpecialBuy != null)
        {
            if (btnSpecialBuy is HoldButton holdButton)
            {
                holdButton.AssignButtonFunction(() =>
                {
                    OnStorageUpgradeClicked();
                });
            }
        }

        if (btnClose != null)
            btnClose.onClick.AddListener(OnCloseClicked);

        signalManager.AddListener<CloseDonationFacilityUI>(CloseUI);
    }

    private void RemoveButtonListeners()
    {
        if (btnClose != null)
            btnClose.onClick.RemoveListener(OnCloseClicked);
        signalManager.AddListener<CloseDonationFacilityUI>(CloseUI);
    }
    #region Signal Handling

    private void CloseUI(CloseDonationFacilityUI uI)
    {
        ClosePopup();
    }

    private void OnOpenDonationBoxUI(OpenDonationBoxUISignal signal)
    {
        if (signal.donationBox == null)
        {
            Debug.LogError("[DonationBoxPopup] Received signal with null donation box!");
            return;
        }

        currentDonationBox = signal.donationBox;

        // Get upgrade config from donation box
        upgradeConfig = GetUpgradeConfig();

        OpenPopup();
        if (missionCardCoroutine != null)
            StaticCoroutineScheduler.Stop(missionCardCoroutine);
        missionCardCoroutine = StaticCoroutineScheduler.Schedule(() => { signalManager.SendSignal(new OnOpenFacilityPopup() { cardTransform = this.missionCard }); }, gameObject.activeSelf ? 0.3f : 0.5f);

                MoveOutSideHUDSignal moveOutHUDSignal = new()
        {
            moveOutHUD = true
        };

        signalManager.SendSignal(moveOutHUDSignal);
        var camera = ServiceLocator.GetService<CameraMovement>();
        camera.HandleCameraLockState(shouldLockCamera: true);
    }

    private DonationBoxUpgradesSO GetUpgradeConfig()
    {
        return upgradeConfig;
    }

    #endregion

    #region Open/Close

    private void OpenPopup()
    {
        if (donationParent != null)
            donationParent.SetActive(true);

        UpdateAllUI();

        Debug.Log($"[DonationBoxPopup] Opened for instance {currentDonationBox.InstanceId}");
    }

    private void OnCloseClicked()
    {
        ClosePopup();
    }

    private void ClosePopup()
    {
        if (donationParent != null)
            donationParent.SetActive(false);

        currentDonationBox = null;
        //  upgradeConfig = null;

        var camera = ServiceLocator.GetService<CameraMovement>();
        camera.HandleCameraLockState(shouldLockCamera: false);

        signalManager.SendSignal(new OnCloseFacilityPopup() { });
        signalManager.SendSignal<HideHandTap>(new HideHandTap
        {
            missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.CapacityBuyButton
        });
        Debug.Log("[DonationBoxPopup] Closed");
    }

    #endregion

    #region Update UI

    private void UpdateAllUI()
    {
        if (currentDonationBox == null)
            return;

        UpdateHeader();
        UpdateDescription();
        UpdateGenerationSection();
        UpdateStorageSection();
    }

    private void UpdateHeader()
    {
        // Set level (format: "Lv. 1/10")
        if (txtLevel != null)
        {
            int maxLevel = upgradeConfig != null ? upgradeConfig.GetMaxGenerationLevel() + 1 : 60;
            var levelLoca = LocalizationManager.Instance.Service.Get("Level_level", txtLevel);
            txtLevel.text = levelLoca.Replace("{0}", $"{currentDonationBox.FacilityLevel}");
        }

        // Set icon
        if (iconHeader != null && donationBoxHeaderIcon != null)
        {
            iconHeader.sprite = donationBoxHeaderIcon;
        }
    }

    private void UpdateDescription()
    {
    }

    #endregion

    #region Generation Section

    private void UpdateGenerationSection()
    {
        if (bhaktsSection == null)
            return;

        // Set icon
        if (bhaktsIcon != null && generationIcon != null)
        {
            bhaktsIcon.sprite = generationIcon;
        }

        // Update values and button
        UpdateGenerationValues();
        UpdateGenerationButton();
    }

    private void UpdateGenerationValues()
    {
        int currentLevel = currentDonationBox.GenerationLevel;
        float currentValue = currentDonationBox.PunyaPerMinute;

        // Get max level
        int maxLevel = upgradeConfig != null ? upgradeConfig.GetMaxGenerationLevel() : 50;
        bool isMaxLevel = currentLevel >= maxLevel;

        // Update current value
        if (txtBhaktsCurrentValue != null)
        {
            //
            txtBhaktsCurrentValue.text = (currentLevel+1).ToString(); //FormatNumber((long)currentValue);
        }

        if (isMaxLevel)
        {
            // Max level reached
            if (txtBhaktsMaxLevel != null)
            {
                txtBhaktsMaxLevel.gameObject.SetActive(true);
                txtBhaktsNextValue.gameObject.SetActive(false);
                txtBhaktsCurrentValue.gameObject.SetActive(false);
                bhaktsArrow.SetActive(false);
                txtBhaktsMaxLevel.text = LocalizationManager.Instance.Service.Get("Max_Serve", txtBhaktsMaxLevel);
            }

            if (txtBhaktsNextValue != null)
                txtBhaktsNextValue.gameObject.SetActive(false);

            if (bhaktsArrow != null)
                bhaktsArrow.SetActive(false);

            if (bhaktsSlider != null)
                bhaktsSlider.value = 1f;
        }
        else
        {
            // Not max - show next value
            if (txtBhaktsMaxLevel != null)
                txtBhaktsMaxLevel.gameObject.SetActive(false);

            if (txtBhaktsNextValue != null)
            {
                txtBhaktsNextValue.gameObject.SetActive(true);

                // Get next level value
                float nextValue = currentValue;
                if (upgradeConfig != null)
                {
                    var nextData = upgradeConfig.GetGenerationData(currentLevel + 1);
                    nextValue = nextData.punyaPerMinute;
                }
                else
                {
                    nextValue = currentValue + 5f; // Fallback
                }
                int maxGenLevel = upgradeConfig != null ? upgradeConfig.GetMaxGenerationLevel() : 50;
                
                txtBhaktsNextValue.text = Mathf.Min(currentDonationBox.GenerationLevel + 2, maxGenLevel+1).ToString(); //FormatNumber((long)nextValue);
            }

            if (bhaktsArrow != null)
                bhaktsArrow.SetActive(true);

            // Update slider (progress within current star/milestone)
            if (bhaktsSlider != null)
            {
                float progress = CalculateGenerationProgress(currentLevel, maxLevel);
                bhaktsSlider.value = progress;
            }
        }
    }

    private float CalculateGenerationProgress(int currentLevel, int maxLevel)
    {
        int milestoneCycles = upgradeConfig != null ? upgradeConfig.GetMilestoneCycles() : 5;
        int levelsPerCycle = maxLevel / milestoneCycles;

        if (levelsPerCycle == 0)
            return 0f;

        int currentCycleProgress = currentLevel % levelsPerCycle;
        return (float)currentCycleProgress / levelsPerCycle;
    }

    private void UpdateGenerationButton()
    {
        int currentLevel = currentDonationBox.GenerationLevel;
        int maxLevel = upgradeConfig != null ? upgradeConfig.GetMaxGenerationLevel() : 50;
        bool isMaxLevel = currentLevel >= maxLevel;
        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(
            Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya
        );
        var cost = new MantissaExponent(currentDonationBox.CurrentGenerationUpgradeCost, 0);
        bool canAfford = !isMaxLevel && collection.IsGreaterThanOrEqual(cost);

        // Update button state
        if (btnBhaktsBuy != null)
        {
            btnBhaktsBuy.interactable = !isMaxLevel && canAfford;
        }

        // Show/hide disabled overlay
        if (btnBhaktsDisabled != null)
        {
            btnBhaktsDisabled.SetActive(!canAfford);
        }

        // Update cost text
        if (txtBhaktsBuy != null)
        {
            if (isMaxLevel)
            {
                txtBhaktsBuy.text = LocalizationManager.Instance.Service.Get("Max_Serve", txtBhaktsBuy);
            }
            else
            {
                txtBhaktsBuy.text = $"<font=\"English\">{FormatNumber(currentDonationBox.CurrentGenerationUpgradeCost)}</font>";
            }
        }

        // Show/hide tooltip
        if (bhaktsTooltip != null)
        {
            // Show tooltip if not affordable or max level
            //  bhaktsTooltip.SetActive(!canAfford && !isMaxLevel);
        }

        // Update tooltip text
        if (txtBhaktsRenovate != null && !canAfford && !isMaxLevel)
        {
            //txtBhaktsRenovate.text = "Not enough Punya!";
        }
    }

    #endregion

    #region Storage Section

    private void UpdateStorageSection()
    {
        if (specialSection == null)
            return;

        // Set heading
        if (txtSpecialHeading != null)
        {
            //  txtSpecialHeading.text = "STORAGE CAPACITY";
        }

        // Set description
        if (txtSpecialDescription != null)
        {
            // txtSpecialDescription.text = "Increases donation box's capacity";
        }

        // Set icon
        if (specialIcon != null && storageIcon != null)
        {
            specialIcon.sprite = storageIcon;
        }

        // Update values and button
        UpdateStorageValues();
        UpdateStorageButton();
    }

    private void UpdateStorageValues()
    {
        int currentLevel = currentDonationBox.StorageLevel;
        long currentValue = currentDonationBox.StorageCapacity;

        // Get max level
        int maxLevel = upgradeConfig != null ? upgradeConfig.GetMaxStorageLevel() : 10;
        bool isMaxLevel = currentLevel >= maxLevel;

        // Update current value
        if (txtSpecialCurrentValue != null)
        {
            
            txtSpecialCurrentValue.text = (currentLevel+1).ToString();//FormatNumber(currentValue);
        }

        if (isMaxLevel)
        {
            // Max level reached
            if (txtSpecialMaxLevel != null)
            {
                txtSpecialMaxLevel.gameObject.SetActive(true);
                txtSpecialNextValue.gameObject.SetActive(false);
                txtSpecialCurrentValue.gameObject.SetActive(false);
                specialArrow.SetActive(false);
                txtSpecialMaxLevel.text = LocalizationManager.Instance.Service.Get("Max_Serve", txtBhaktsBuy);
            }

            if (txtSpecialNextValue != null)
                txtSpecialNextValue.gameObject.SetActive(false);

            if (specialArrow != null)
                specialArrow.SetActive(false);

            if (specialSlider != null)
                specialSlider.value = 1f;
        }
        else
        {
            // Not max - show next value
            if (txtSpecialMaxLevel != null)
                txtSpecialMaxLevel.gameObject.SetActive(false);

            if (txtSpecialNextValue != null)
            {
                txtSpecialNextValue.gameObject.SetActive(true);

                // Get next level value
                long nextValue = currentValue;
                if (upgradeConfig != null)
                {
                    var nextData = upgradeConfig.GetStorageData(currentLevel + 1);
                    nextValue = nextData.capacity;
                }
                else
                {
                    nextValue = currentValue + 500; // Fallback
                }

               
                int maxStorageLevel = upgradeConfig != null ? upgradeConfig.GetMaxStorageLevel() : 10;
                txtSpecialNextValue.text = Mathf.Min(currentDonationBox.StorageLevel + 2, maxStorageLevel+1).ToString();//FormatNumber(nextValue);
            }

            if (specialArrow != null)
                specialArrow.SetActive(true);

            // Update slider
            if (specialSlider != null)
            {
                float progress = maxLevel > 0 ? (float)currentLevel / maxLevel : 0f;
                specialSlider.value = progress;
            }
        }
    }

    private void UpdateStorageButton()
    {
        int currentLevel = currentDonationBox.StorageLevel;
        int maxLevel = upgradeConfig != null ? upgradeConfig.GetMaxStorageLevel() : 10;
        bool isMaxLevel = currentLevel >= maxLevel;

        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(
    Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya
);
        var cost = new MantissaExponent(currentDonationBox.CurrentStorageUpgradeCost, 0);

        bool canAfford = !isMaxLevel && collection.IsGreaterThanOrEqual(cost);

        // Update button state
        if (btnSpecialBuy != null)
        {
            btnSpecialBuy.interactable = !isMaxLevel && canAfford;
        }

        // Show/hide disabled overlay
        if (btnSpecialDisabled != null)
        {
            btnSpecialDisabled.SetActive(!canAfford);
        }

        // Update cost text
        if (txtSpecialBuy != null)
        {
            if (isMaxLevel)
            {
                txtSpecialBuy.text = LocalizationManager.Instance.Service.Get("Max_Serve", txtSpecialBuy);
            }
            else
            {
                txtSpecialBuy.text = $"<font=\"English\">{FormatNumber(currentDonationBox.CurrentStorageUpgradeCost)}</font>";
            }
        }

        // Show/hide tooltip
        if (specialTooltip != null)
        {
            //specialTooltip.SetActive(!canAfford && !isMaxLevel);
        }

        // Update tooltip text
        if (txtSpecialRenovate != null && !canAfford && !isMaxLevel)
        {
            //  txtSpecialRenovate.text = "Not enough Punya!";
        }
    }

    #endregion

    #region Button Handlers

    private void OnGenerationUpgradeClicked()
    {
        if (currentDonationBox == null)
            return;

        currentDonationBox.UpgradeGeneration();

        // Refresh UI after a frame to show updated values
        StartCoroutine(RefreshUINextFrame());
        signalManager.SendSignal<HideHandTap>(new HideHandTap
        {
            missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.DonationLevelButton
        });
    }

    private void OnStorageUpgradeClicked()
    {
        if (currentDonationBox == null)
            return;

        currentDonationBox.UpgradeStorage();

        // Refresh UI after a frame
        StartCoroutine(RefreshUINextFrame());
        signalManager.SendSignal<HideHandTap>(new HideHandTap
        {
            missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.DonationCapacity
        });
    }

    private IEnumerator RefreshUINextFrame()
    {
        yield return null;
        UpdateAllUI();
    }

    #endregion

    #region Helpers

    private string FormatNumber(long number)
    {
        return NumberFormatter.Format(number, NumberFormatMode.Indian);
    }
    #endregion
}

public class CloseDonationFacilityUI { }