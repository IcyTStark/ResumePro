using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Core;
using UnityEngine;

public class GameCompletionAction : FTUEActionDataSO
{
    public override async UniTask Execute(FTUEContext context)
    {
        Debug.Log("FTUE COmplete Singluar Event Passed");

        AnalyticsManager.Instance.LogEvent(
            AnalyticsEventNames.SngFTUEComplete,
            AnalyticsProviders.Singular
        );

        await UniTask.Yield(); // ensures async flow, instead of `await null`
    }
}