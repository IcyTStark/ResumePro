using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

public class MigrationVersionConfigSO : FirebaseAsset
{
    [SerializeField] private int migrationCurrentVersion = 1;

    public int MigrationCurrentVersion => migrationCurrentVersion;
}