using System;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

using Utils.Signals;
using Utils.ServiceLocator;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using UnityEditor;
using Nukebox.Games.MigrationCode;

public class VersionDetector : MonoBehaviour
{
    private const string DebugKey = "VersionChecker";
    private const string MigrationSavePrefs = "SaveFileVersion";

    public static bool shouldControlGameLoading = false;

    private List<IMigrationContent> migrationContents = new List<IMigrationContent>();

    [SerializeField] private MigrationVersionConfigSO migrationVersionConfigSO;

    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        InitializeMigrationContents();

        shouldControlGameLoading = CheckIfThereIsVersionMisMatch();

        Debug.LogError($"[VersionChecker] Should Control Game Loading {shouldControlGameLoading}");
    }

    private void InitializeMigrationContents()
    {
        IMigrationContent facilityMigrationContent = new FacilityDataMigrationContent();
        IMigrationContent missionMigrationContent = new MissionDataMigrationContent();
        IMigrationContent murganMigrationContent = new MurganTempleDataMigration();
        IMigrationContent donationBoxMigrationContent = new DonationBoxDataMigration();

        migrationContents.Add(facilityMigrationContent);
        migrationContents.Add(missionMigrationContent);
        migrationContents.Add(murganMigrationContent);
        migrationContents.Add(donationBoxMigrationContent);
    }

    private bool CheckIfThereIsVersionMisMatch()
    {
        var isMigrationRequired = SaveSystemHelper.GameData.Data.saveFileVersion < migrationVersionConfigSO.MigrationCurrentVersion;

        UpdateVersion();

        return isMigrationRequired;

		//if (!PlayerPrefs.HasKey(MigrationSavePrefs))
		//{
		//    Debug.LogError($"[VersionChecker] Doesn't contain the key");
		//    PlayerPrefs.SetInt(MigrationSavePrefs, migrationVersionConfigSO.MigrationCurrentVersion);
		//    return true;
		//}

		//int savedVersion = PlayerPrefs.GetInt(MigrationSavePrefs);
		//Debug.LogError($"[VersionChecker] Already Has Key OlderVersion: {savedVersion} New Version: {migrationVersionConfigSO.MigrationCurrentVersion}");
		//return savedVersion < migrationVersionConfigSO.MigrationCurrentVersion;
	}

    private void OnEnable()
    {
        signalManager.AddListener<OnDataLoadedSignal>(PerformMigrationAndLoadScene);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDataLoadedSignal>(PerformMigrationAndLoadScene);
    }

    private void PerformMigrationAndLoadScene(OnDataLoadedSignal signal)
    {
        if (!shouldControlGameLoading)
            return;

        Debug.LogError($"[{DebugKey}] Is A New Player: {IsANewPlayer()}");

        if(IsANewPlayer())
        {
            Debug.LogError($"[VersionChecker] He is a new player");
            return;
        }

        if(IsPlayerInDivinityZero())
        {
            Debug.LogError($"[VersionChecker] Player is in divinity zero");
            UpdateVersionAndLoadGame();
            return;
        }

        PerformMigrations();
    }

    private void PerformMigrations()
    {
        bool allSucceeded = ExecuteAllMigrations();

        if (allSucceeded)
        {
            Debug.LogError($"[{DebugKey}] All migrations completed successfully");
            UpdateVersionAndLoadGame();
        }
        else
        {
            HandleMigrationFailure();
        }
    }

    private bool ExecuteAllMigrations()
    {
        foreach (var content in migrationContents)
        {
            if (!ExecuteSingleMigration(content))
            {
                return false;
            }
        }
        return true;
    }

    private bool ExecuteSingleMigration(IMigrationContent content)
    {
        try
        {
            Debug.LogError($"[{DebugKey}] Executing migration: {content.GetType().Name}");
            content.OverridePreviousData();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[{DebugKey}] Migration failed: {content.GetType().Name}\n{e}");
            return false;
        }
    }

    private void HandleMigrationFailure()
    {
        Debug.LogError($"[{DebugKey}] Migration failed - not updating version!");
        LoadGameScene();
    }

    private bool IsPlayerInDivinityZero()
    {
        return SaveSystemHelper.GameData.Data.divinityLevel == 0;
    }

    private void UpdateVersion()
    {
        SaveSystemHelper.GameData.Data.saveFileVersion = migrationVersionConfigSO.MigrationCurrentVersion;
        SaveSystemHelper.GameData.MarkAsDirty();
        SaveSystemHelper.SaveAllData();
        SaveSystemHelper.SaveAllDataLocally();
    }

    private void UpdateVersionAndLoadGame()
    {
        UpdateVersion();

        LoadGameScene();
    }

    private void LoadGameScene()
    {
        SceneManager.LoadScene("GameScene");
    }

#if UNITY_EDITOR
    [MenuItem("Tools/ClearVersionPrefs")]
    public static void ClearVersionSavePrefs()
    {
        PlayerPrefs.DeleteKey(MigrationSavePrefs);
    }
#endif

    public bool IsANewPlayer()
    {
        return SaveSystemHelper.Preferences.Data.isFirstTimeUser;
    }    
}