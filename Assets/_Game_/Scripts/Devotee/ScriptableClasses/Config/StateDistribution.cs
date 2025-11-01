using UnityEngine;

namespace Nukebox.Games.ScriptableClasses.Config
{
    [System.Serializable]
    public class StateDistribution
    {
        [Range(0f, 100f)] public float walkingPercentage;
        [Range(0f, 100f)] public float processingPercentage;
        [Range(0f, 100f)] public float waitingPercentage;
    }
}
