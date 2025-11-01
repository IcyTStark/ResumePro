using System.Collections.Generic;
using Newtonsoft.Json;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "New Scriptable Object", menuName = "ScriptableObjects/Parameters/DevoteeWalkSpeedConfig")]
public class DevoteeWalkSpeedConfig : FirebaseAsset
{
    [System.Serializable]
    private struct WalkSpeedRange
    {
        [Range(1f, 10f)] public float MinimumSpeed;
        [Range(1f, 10f)] public float MaximumSpeed;
    }

    [Header("Walk Speed Settings")]
    [SerializeField]
    private float ftueWalkSpeed = 3f;
    public float FTUEWalkSpeed => ftueWalkSpeed;

    [SerializeField][JsonProperty] private WalkSpeedRange kidsWalkSpeed = new WalkSpeedRange { MinimumSpeed = 3f, MaximumSpeed = 4f };
    [SerializeField][JsonProperty] private WalkSpeedRange youngAdultsWalkSpeed = new WalkSpeedRange { MinimumSpeed = 4f, MaximumSpeed = 6f };
    [SerializeField][JsonProperty] private WalkSpeedRange adultsWalkSpeed = new WalkSpeedRange { MinimumSpeed = 3.5f, MaximumSpeed = 5f };

    private readonly Dictionary<DevoteeType, WalkSpeedRange> walkSpeedMap = new Dictionary<DevoteeType, WalkSpeedRange>();

    private void OnEnable()
    {
        walkSpeedMap[DevoteeType.KIDS] = kidsWalkSpeed;
        walkSpeedMap[DevoteeType.YOUNG_ADULTS] = youngAdultsWalkSpeed;
        walkSpeedMap[DevoteeType.ADULTS] = adultsWalkSpeed;
    }

    public float GetMinimumWalkSpeed(DevoteeType devoteeType) => walkSpeedMap.ContainsKey(devoteeType) ? walkSpeedMap[devoteeType].MinimumSpeed : 1f;
    public float GetMaximumWalkSpeed(DevoteeType devoteeType) => walkSpeedMap.ContainsKey(devoteeType) ? walkSpeedMap[devoteeType].MaximumSpeed : 1f;
}