using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "SaadhuAdContent", menuName = "ScriptableObjects/Saadhu/SaadhuAdContent")]
public class SaadhuWatchAdContent : FirebaseAsset
{
    [Header("Saadhu Contents: ")]
    [SerializeField] private WatchAdPopUpContent saadhuAdContent;

    public WatchAdPopUpContent SaadhuAdContent => saadhuAdContent;
}