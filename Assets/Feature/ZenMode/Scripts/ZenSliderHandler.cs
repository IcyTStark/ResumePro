using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;
using TMPro;

using Utils.ServiceLocator;

[RequireComponent(typeof(Slider))]
public class ZenSliderHandler : MonoBehaviour
{
    [SerializeField] private ZenModeConfigSO zenModeConfigSO;

    [SerializeField] private Slider slider;

    [SerializeField] private TextMeshProUGUI timerText;

	private void Awake()
	{
        ServiceLocator.RegisterService(this);

        slider = GetComponent<Slider>();

        SetSliderMinAndMax();

        if (slider != null)
        {
            ResetSliderValue();

            UpdateTimerText(slider.value);
            slider.onValueChanged.AddListener(OnSliderValueChanged);
        }
    }

    private void OnSliderValueChanged(float sliderValue)
    {
        UpdateTimerText(sliderValue);
    }

    private void UpdateTimerText(float sliderValue)
    {
        int timeInSeconds = (int)sliderValue * 60;

        if (timerText != null)
            timerText.SetText(TimeFormatter.FormatTimeHoursMinutes(timeInSeconds));
    }

	private void SetSliderMinAndMax()
	{
        if (slider != null)
        {
            slider.minValue = zenModeConfigSO.MinimumZenTime;
            slider.maxValue = zenModeConfigSO.MaximumZenTime;
        }
	}

    public int GetSliderValue()
    {
        if (slider != null)
            return (int)slider.value;

        return 0;
    }

    public void ResetSliderValue()
    {
        if (slider != null)
            slider.value = slider.minValue;
    }

    private void OnDestroy()
    {
        if (slider != null)
            slider.onValueChanged.RemoveListener(OnSliderValueChanged);
    }
}