using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.Analytics.Core;
using UnityEngine;

public class GaneshPandal : MonoBehaviour
{
    private void OnMouseUpAsButton()
    {
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.PandalClick, AnalyticsProviders.Firebase);
    }
}