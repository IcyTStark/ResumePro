using UnityEngine;
using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
#region Unlock Configuration

/// <summary>
/// ScriptableObject for configuring unlock conditions
/// </summary>
[CreateAssetMenu(fileName = "DonationBoxUnlockConfig", menuName = "Game/Donation Box/Unlock Config")]
public class DonationBoxUnlockConfigSO : FirebaseAsset
{
    [SerializeField] private List<DonationBoxUnlockCondition> unlockConditions = new List<DonationBoxUnlockCondition>();

    public DonationBoxUnlockCondition GetUnlockCondition(int instanceId)
    {
        return unlockConditions.Find(c => c.instanceId == instanceId);
    }
}

#endregion