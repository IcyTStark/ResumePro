using System;
using UnityEngine;

public class AnimationTriggerFx : MonoBehaviour
{
    public static event Action OnUpgradeFx;
    public static event Action OnUnlockFx;
    public static event Action OnSmallUpgradeFx;
    public static event Action OnMinorUpgradeCompleteFx;
    void UpgradeFx()
    {
        if (OnUpgradeFx != null)
            OnUpgradeFx();
    }

    void UnlockFx()
    {
        if (OnUnlockFx != null)
            OnUnlockFx();
    }

    void SmallUpgradeFx()
    {
        if (OnSmallUpgradeFx != null)
            OnSmallUpgradeFx();
    }

    void MinorUpgradeCompleteFx()
    {
        if (OnMinorUpgradeCompleteFx != null)
            OnMinorUpgradeCompleteFx();
    }
}
