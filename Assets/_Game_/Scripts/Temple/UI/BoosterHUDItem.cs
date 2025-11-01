using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class BoosterHUDItem : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private Slider percentageSlider;
    [SerializeField] private GameObject content;

    [Header("Slider DoTween Configs: ")]
    [SerializeField] private DoTweenBasicConfig sliderDoTweenConfig;

    private void Awake()
    {
        percentageSlider.value = 0;
    }

    public void UpdateTimer(float remainingTime, float totalTime)
    {
        // Update timer text
        int minutes = Mathf.FloorToInt(remainingTime / 60);
        int seconds = Mathf.FloorToInt(remainingTime % 60);
        timerText.text = $@"<font=""English"">{minutes:00}:{seconds:00}</font>";

        // Update slider
        float percentage = remainingTime / totalTime;

        percentageSlider.value = percentage;

        // Hide the booster HUD when timer reaches 0
        if (remainingTime <= 0)
        {
            Hide();
            percentageSlider.value = 0;
        }
    }

    public void Show(bool showcontent = false)
    {
        gameObject.SetActive(true);
        SetContent(showcontent);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void SetContent(bool val)
    {
        if (content != null)
            content.SetActive(val);
    }

   
}
