using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.CurrencyManager.Interfaces;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RewardInitializer : MonoBehaviour
{
    [Header("Reward Details: ")]
    [SerializeField] private Image rewardImage;
    [SerializeField] private TextMeshProUGUI rewardAmount;

    [SerializeField] private GenericRewardData rewardData;

    [SerializeField] private IReward currentReward;
    public IReward CurrentReward => currentReward;

    public void InitializeRewardTemplate(GenericRewardData rewardData)
    {
        this.rewardData = rewardData;

        currentReward ??= RewardFactory.CreateReward(rewardData);

        rewardImage.sprite = GetIconByPath();

        if(rewardData.rewardType == RewardType.DoubleMultiplier)
        {
            string timeText = TimeConverter.FormatTimeWithLabels(rewardData.amount);

            rewardAmount.text = timeText;
        }
        else if(rewardData.rewardType == RewardType.Punya)
        {
            string amount = NumberFormatter.Format(rewardData.amount, NumberFormatMode.Indian);
            if (rewardAmount)
                rewardAmount.text = $"{amount}";
        }

        //rewardAmount.text = rewardData.amount.ToString();
    }

    private Sprite GetIconByPath()
    {
        return Resources.Load<Sprite>(rewardData.iconPath);
    }
}