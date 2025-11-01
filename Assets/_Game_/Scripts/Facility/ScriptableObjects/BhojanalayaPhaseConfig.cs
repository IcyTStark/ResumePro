using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "Bhojanalaya", menuName = "ScriptableObjects/Parameters/Bhojanalaya")]
public class BhojanalayaPhaseConfig : FirebaseAsset
{
    [SerializeField] private float processingPhaseInSeconds;
    [SerializeField] private float servingPhaseInSeconds;
    [SerializeField] private float cleaningPhaseInSeconds;

    public float ProcessingPhaseTime => processingPhaseInSeconds;
    public float ServingPhaseTime => servingPhaseInSeconds;
    public float CleaningPhaseTime => cleaningPhaseInSeconds;
}