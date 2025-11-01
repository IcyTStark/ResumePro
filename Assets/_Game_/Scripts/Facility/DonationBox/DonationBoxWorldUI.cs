using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using Nukebox.Games.CurrencyManager.Utilities;

/// <summary>
/// Handles the world-space UI for the Donation Box
/// This is the Canvas_Facility on the DonationBox GameObject
/// Shows the capacity slider and collect button with animated counter
/// </summary>
public class DonationBoxWorldUI : MonoBehaviour
{
    [Header("Capacity Section")]
    [SerializeField] private GameObject capacityParent;
    [SerializeField] private Image iconImage;
    [SerializeField] private Slider capacitySlider;
    [SerializeField] private Image fillImage;
    [SerializeField] private TextMeshProUGUI txtCapacity;

    [Header("Optional: Collect Button")]
    [SerializeField] private GameObject collectButton;
    [SerializeField] private TextMeshProUGUI txtCollectAmount;

    [Header("Configuration")]
    [SerializeField] private Sprite donationBoxIcon;
    [SerializeField] private Color fillColorEmpty = Color.white;
    [SerializeField] private Color fillColorFull = Color.green;

    [Header("Animation Settings")]
    [SerializeField] private float counterAnimationSpeed = 1f; // How fast the counter animates
    [SerializeField] private bool animateCounter = true; // Enable/disable animation

    private DonationBox donationBox;
    private long displayedPunya = 0; // The currently displayed value
    private Coroutine counterCoroutine;

    public void Initialize(DonationBox box)
    {
        donationBox = box;

        if (iconImage != null && donationBoxIcon != null)
        {
            iconImage.sprite = donationBoxIcon;
        }

        // Start from 0
        displayedPunya = 0;

        UpdateUI();
    }

    public void UpdateUI()
    {
        if (donationBox == null)
            return;

        UpdateProgressBar();
        UpdateCapacityText();
        UpdateCollectButton();
    }

    public void UpdateProgressBar(float? fillAmount = null)
    {

        if (fillImage == null || donationBox == null || donationBox.StorageCapacity == 0)
            return;

        float currentValue = fillAmount ?? donationBox.CurrentStoredPunya;
        float fill = Mathf.Clamp01(currentValue / donationBox.StorageCapacity);
        fillImage.fillAmount = fill;
       // fillImage.color = Color.Lerp(fillColorEmpty, fillColorFull, fill);


        //if (capacitySlider == null)
        //    return;

        //float fill = fillAmount ?? CalculateFillAmount();
        //capacitySlider.value = fill;

        //// Optional: Change fill color based on how full it is
        //if (fillImage != null)
        //{
        //    fillImage.color = Color.Lerp(fillColorEmpty, fillColorFull, fill);
        //}
    }

    private float CalculateFillAmount()
    {
        if (donationBox == null || donationBox.StorageCapacity == 0)
            return 0f;

        return (float)donationBox.CurrentStoredPunya / donationBox.StorageCapacity;
    }

    private void UpdateCapacityText()
    {
        if (txtCapacity == null || donationBox == null)
            return;

        long targetPunya = donationBox.CurrentStoredPunya;

        // If animation is enabled and there's a difference, animate
        if (animateCounter && displayedPunya != targetPunya)
        {
            if (counterCoroutine != null)
            {
                StopCoroutine(counterCoroutine);
            }
            counterCoroutine = StartCoroutine(AnimateCounter(displayedPunya, targetPunya));
        }
        else
        {
            // Direct update without animation
            displayedPunya = targetPunya;
            UpdateCapacityTextDirect();
        }
    }

    private IEnumerator AnimateCounter(long fromValue, long toValue)
    {
        float duration = Mathf.Clamp(Mathf.Abs(toValue - fromValue) / 100f, 0.2f, 2f) / counterAnimationSpeed;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Smooth interpolation
            displayedPunya = (long)Mathf.Lerp(fromValue, toValue, t);

            UpdateCapacityTextDirect();

            yield return null;
        }

        // Ensure we end at the exact target value
        displayedPunya = toValue;
        UpdateCapacityTextDirect();

        counterCoroutine = null;
    }

    private void UpdateCapacityTextDirect()
    {
        if (txtCapacity == null || donationBox == null)
            return;

        string currentFormatted = FormatNumber(displayedPunya);
        string maxFormatted = FormatNumber(donationBox.StorageCapacity);

        txtCapacity.text = $"{currentFormatted}/{maxFormatted}";
    }

    private void UpdateCollectButton()
    {
        if (collectButton == null)
            return;

        bool hasPunya = donationBox != null && donationBox.CurrentStoredPunya > 0;

        if (collectButton.activeSelf != hasPunya)
        {
            collectButton.SetActive(hasPunya);
        }
    }

    public void OnCollectButtonClicked()
    {
        if (donationBox != null)
        {
            donationBox.CollectPunya();

            // Reset displayed value to 0 after collection
            displayedPunya = 0;
            UpdateCapacityTextDirect();
        }
    }

    private string FormatNumber(long number)
    {
        return NumberFormatter.Format(number, NumberFormatMode.Indian);
        //if (number >= 1000000000)
        //    return $"{number / 1000000000f:F1}B";
        //if (number >= 1000000)
        //    return $"{number / 1000000f:F1}M";
        //if (number >= 1000)
        //    return $"{number / 1000f:F1}K";
        //return number.ToString();
    }
}