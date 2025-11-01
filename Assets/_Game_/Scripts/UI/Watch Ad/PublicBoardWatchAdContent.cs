using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "PublicBoardWatchAdContent", menuName = "ScriptableObjects/PublicBoard/PublicBoardWatchAdContent")]
public class PublicBoardWatchAdContent : FirebaseAsset
{
    [Header("Public Board Contents: ")]
    [SerializeField] private List<WatchAdPopUpContent> publicBoardAdContent;

    public IReadOnlyList<WatchAdPopUpContent> PublicBoardAdContent => publicBoardAdContent;
}