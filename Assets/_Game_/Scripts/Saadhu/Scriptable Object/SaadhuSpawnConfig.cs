using UnityEngine;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;

[CreateAssetMenu(fileName = "SaadhuSpawnConfig", menuName = "ScriptableObjects/SpecialDevotee/SaadhuSpawnConfig")]
public class SaadhuSpawnConfig : FirebaseAsset
{
    [Header("Saadhu Configs: ")]
    [SerializeField] private float initialSpawnTimeInSeconds;
    [SerializeField] private float visitIntervalAfterSpawnInSeconds;

    public float InitialSpawnTimeInSeconds => initialSpawnTimeInSeconds;
    public float VisitIntervalAfterSpawnInSeconds => visitIntervalAfterSpawnInSeconds;
}
