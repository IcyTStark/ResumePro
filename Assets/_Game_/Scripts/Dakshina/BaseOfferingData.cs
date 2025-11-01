using UnityEngine;

namespace Nukebox.Games.Dakshina
{
    [System.Serializable]
    public abstract class BaseOfferingData
    {
        [Header("Core Identification")]
        public string offeringId;
        public string offeringName;

        [Header("Requirements")]
        public int requiredDivinityLevel;

        [Header("Purchase Configuration")]
        public string skuId;
        public bool isIAPOnly;

        [Header("Display")]
        public string displayText;
        public Sprite iconSprite;

        [Header("Rewards")]
        public int rewardAmount;
        public bool hasSpecialEffect;
    }
}
