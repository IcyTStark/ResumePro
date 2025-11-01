using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "AartiScreenConfig", menuName = "ScriptableObjects/Parameters/AartiScreenConfig")]
public class AartiScreenConfig : FirebaseAsset
{
    [SerializeField] private float delayedStartTime;

    public float DelayedStartTime => delayedStartTime;
}