// ScriptableObject for PlayFab settings (stored in Editor folder)
using UnityEngine;

[CreateAssetMenu(fileName = "PlayFabEnvironmentSettings", menuName = "Environment/PlayFab Settings")]
public class PlayFabEnvironmentSettings : ScriptableObject
{
    [System.Serializable]
    public class PlayFabConfig
    {
        public string titleId = "";
        [TextArea(2, 3)]
        public string secretKey = "";
    }

    [Header("Sandbox Environment")]
    public PlayFabConfig sandbox = new PlayFabConfig();

    [Header("Production Environment")]
    public PlayFabConfig production = new PlayFabConfig();
}