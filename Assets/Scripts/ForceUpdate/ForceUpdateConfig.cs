using System;
using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "ForceUpdateConfig", menuName = "Config/Force Update Config")]
public class ForceUpdateConfig : FirebaseAsset
{
    public string versionStr;
    public List<PlatformToStore> platformToStores;
}