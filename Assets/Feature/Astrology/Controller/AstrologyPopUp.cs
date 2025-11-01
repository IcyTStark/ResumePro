using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.Feature.WallPaper.WebView;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Feature.Astrology.Controller;

public class AstrologyPopUp : MonoBehaviour
{
    [SerializeField] private TMP_InputField dayInputField;
    [SerializeField] private TMP_InputField monthInputField;
    [SerializeField] private TMP_InputField yearInputField;

    [SerializeField] private GameObject popUp;

    [SerializeField] private Button closeButton;
    [SerializeField] private Button submitButton;

    [SerializeField] private ISignalManager signalManager;

    private const string BIRTH_DAY_KEY = "AstrologyBirthDay";
    private const string BIRTH_MONTH_KEY = "AstrologyBirthMonth";
    private const string BIRTH_YEAR_KEY = "AstrologyBirthYear";
    private const string FIRST_TIME_KEY = "AstrologyFirstTime";

    private void Awake()
    {
        ApplyInputFieldRestrictions();

        closeButton.onClick.AddListener(CloseUI);

        submitButton.onClick.AddListener(OnSubmitClicked);

        signalManager = ServiceLocator.GetService<ISignalManager>();

        signalManager?.AddListener<OnAstrologerClickedSignal>(OpenUI);
    }

    private void ApplyInputFieldRestrictions()
    {
        dayInputField.characterLimit = 2;
        monthInputField.characterLimit = 2;
        yearInputField.characterLimit = 4;

        dayInputField.contentType = TMP_InputField.ContentType.IntegerNumber;
        monthInputField.contentType = TMP_InputField.ContentType.IntegerNumber;
        yearInputField.contentType = TMP_InputField.ContentType.IntegerNumber;
    }

    private void OnDestroy()
    {
        closeButton.onClick.RemoveListener(CloseUI);

        submitButton.onClick.RemoveListener(OnSubmitClicked);

        signalManager?.RemoveListener<OnAstrologerClickedSignal>(OpenUI);
    }

    private void OpenUI(OnAstrologerClickedSignal signal)
    {
        LoadBirthDetails();

        popUp.gameObject.SetActive(true);
    }

    private void LoadBirthDetails()
    {
        // Check if this is the first time opening
        bool isFirstTime = PlayerPrefs.GetInt(FIRST_TIME_KEY, 1) == 1;

        if (isFirstTime)
        {
            // Generate random birth date for first time
            dayInputField.text = "15";
            monthInputField.text = "08";
            yearInputField.text = "1947";
            // Mark as not first time anymore
            PlayerPrefs.SetInt(FIRST_TIME_KEY, 0);
            PlayerPrefs.Save();
        }
        else
        {
            // Load saved birth details
            int savedDay = PlayerPrefs.GetInt(BIRTH_DAY_KEY, 15);
            int savedMonth = PlayerPrefs.GetInt(BIRTH_MONTH_KEY, 8);
            int savedYear = PlayerPrefs.GetInt(BIRTH_YEAR_KEY, 1947);

            dayInputField.text = savedDay.ToString();
            monthInputField.text = savedMonth.ToString();
            yearInputField.text = savedYear.ToString();
        }
    }

    private void OnSubmitClicked()
    {
        if (ValidateInput())
        {
            int day = int.Parse(dayInputField.text);
            int month = int.Parse(monthInputField.text);
            int year = int.Parse(yearInputField.text);

            // Save the entered birth details
            SaveBirthDetails(day, month, year);

            // Close the popup
            CloseUI();

            RedirectToAstrologyWebView();
        }
        else
        {
            Debug.LogWarning("Invalid birth date entered");
        }
    }

    private void RedirectToAstrologyWebView()
    {
        var gameData = SaveSystemHelper.GameData.Data;

        if (gameData == null)
        {
            Debug.LogWarning("Cannot access astrology - game data not available", this);
            return;
        }

        int day = int.Parse(dayInputField.text);
        int month = int.Parse(monthInputField.text);
        int year = int.Parse(yearInputField.text);

        FeedbackManager.Instance.PlayUIButtonSound();
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UiButtonClick, AnalyticsProviders.Firebase, new AnalyticsParameter("pop_up", "astrology_sprite"));
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AstrologerVisit, AnalyticsProviders.Firebase, new AnalyticsParameter("dob", $"{day}/{month}/{year}"));

        AstrologyIconHandler.Instance?.OpenAstrologyView();
    }

    private bool ValidateInput()
    {
        // Check if all fields have values
        if (string.IsNullOrEmpty(dayInputField.text) ||
            string.IsNullOrEmpty(monthInputField.text) ||
            string.IsNullOrEmpty(yearInputField.text))
        {
            return false;
        }

        // Try to parse the values
        if (!int.TryParse(dayInputField.text, out int day) ||
            !int.TryParse(monthInputField.text, out int month) ||
            !int.TryParse(yearInputField.text, out int year))
        {
            return false;
        }

        if (day < 1 || day > 31 || month < 1 || month > 12 || year < 1900)
        {
            return false;
        }

        // Validate if the date is valid (e.g., not 31st February)
        try
        {
            var enteredDate = new System.DateTime(year, month, day);
            var currentDate = System.DateTime.Now.Date;

            // Reject future dates
            if (enteredDate > currentDate)
                return false;

            return true;
        }
        catch (System.ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private void SaveBirthDetails(int day, int month, int year)
    {
        PlayerPrefs.SetInt(BIRTH_DAY_KEY, day);
        PlayerPrefs.SetInt(BIRTH_MONTH_KEY, month);
        PlayerPrefs.SetInt(BIRTH_YEAR_KEY, year);
        PlayerPrefs.Save();

        Debug.Log($"Birth details saved: {day}/{month}/{year}");
    }

    private void CloseUI() => popUp.gameObject.SetActive(false);
}