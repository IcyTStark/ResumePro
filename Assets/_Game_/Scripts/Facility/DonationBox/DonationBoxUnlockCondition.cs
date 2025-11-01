using UnityEngine;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.MissionSystem;
#region Unlock Configuration

[System.Serializable]
public class DonationBoxUnlockCondition
{
    [Header("Identity")]
    public int instanceId;
    public string displayName;

    [Header("Unlock Requirements")]
    public UnlockConditionType conditionType;
    public int requiredValue;

    [Header("Optional: Mission")]
    public string unlockMissionId;
    public long unlockCost;

    public bool IsUnlockConditionMet()
    {
        switch (conditionType)
        {
            case UnlockConditionType.AlwaysUnlocked:
                return true;

            case UnlockConditionType.DivinityLevel:
                return SaveSystemHelper.GameData.Data.divinityLevel >= requiredValue;

            case UnlockConditionType.TempleLevel:
                // Implement your temple level check
                return false;

            case UnlockConditionType.Mission:
                if (string.IsNullOrEmpty(unlockMissionId))
                    return false;
                var mission = GameMissionListener.Instance.MissionManagerLong.GetMission(unlockMissionId);
                return mission?.IsCompleted ?? false;

            default:
                return false;
        }
    }
}

#endregion