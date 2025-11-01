using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "PublicBoardTimingConfig", menuName = "ScriptableObjects/PublicBoard/PublicBoardTimingConfig")]
public class PublicBoardTimingConfig : FirebaseAsset
{
    [Header("Timing Configuration")]
    [SerializeField] private int unlockLevel;

    [SerializeField] private float delayedStartTime = 300f;
    [SerializeField] private float coolDownTime = 300f;

    public int UnlockLevel => unlockLevel;
    public float DelayedStartTime => delayedStartTime;
    public float CoolDownTime => coolDownTime;
}