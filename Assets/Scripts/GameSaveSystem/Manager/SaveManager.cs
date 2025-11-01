using System;
using System.Threading.Tasks;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Wrapper;
using UnityEngine;
using Utils.ServiceLocator;
using NaughtyAttributes;

using Utils.Signals;

public class SaveManager : Singleton<SaveManager>
{
    private ISaveSystem saveSystem;

    [Header("Select Save System: ")]
    [SerializeField] private SaveSystemType saveSystemType;

    [Header("Version Control: ")]
    [SerializeField] private string currentGameVersion = "0.1.1";
    [SerializeField] private string[] versionsToClear = { "0.1.0" }; // Versions that should trigger data clear


    [Header("Game Data: ")]
    [SerializeField] private GameSaveData saveData;
    public GameSaveData SaveData
    {
        get => saveData;
        set
        {
            saveData = value;
            Debug.LogError("Saving it");
        }
    }

    public event Action OnLoad;
    public event Action OnDataCleared; // Event for when data is cleared

    private ISignalManager signalManager;

    protected override void Awake()
    {
        base.Awake();
        ServiceLocator.RegisterService(this);
        signalManager = ServiceLocator.GetService<ISignalManager>();

        InitializeSaveSystem();
    }

    private void Start()
    {
        OnDataLoadedSignal signal = new();
        signalManager.SendSignal(signal);
        //Initialize();
    }

    public void InitializeSaveSystem()
    {
        saveSystem = CreateSaveSystem(saveSystemType);
    }

    private ISaveSystem CreateSaveSystem(SaveSystemType saveSystemType)
    {
        return saveSystemType switch
        {
            SaveSystemType.LOCAL => new PlayerPrefsSaveSystem(),
            SaveSystemType.PLAYGAMA => new PlayGamaSaveSystem(),
            //SaveSystemType.FIREBASE => new FirebaseSaveSystem(),
            //SaveSystemType.CRAZY_GAMES => new CrazyGamesSaveSystem(),
            _ => new PlayerPrefsSaveSystem(), // Default to PlayerPrefs
        };
    }

    public async void Initialize()
    {
        bool saveDataExists = DoesGameSaveDataExist();
        await LoadAsync(
            onSuccess: (Action<GameSaveData>)((data) =>
            {
                //if (saveDataExists && ShouldClearData(data))
                //{
                //    Debug.Log($"Clearing save data due to version update from {data?.gameData?.gameVersion ?? "unknown"} to {currentGameVersion}");
                //    ClearAllSaveData();

                //    // Create new save data with current version
                //    saveData = CreateNewSaveData();

                //    OnDataCleared?.Invoke();
                //}
                //else
                //{
                saveData = data;

                // Update version if it's different but doesn't require clearing
                //if (saveData?.gameData.gameVersion != currentGameVersion)
                //{
                //    saveData.gameData.gameVersion = currentGameVersion;
                //    Debug.Log($"Updated game version to {currentGameVersion}");
                //}
                //}

                OnDataLoadedSignal signal = new();
                signalManager.SendSignal(signal);

                UpdateAnalyticsData();
            }),
            onFailure: (error) =>
            {
                Debug.LogError($"Failed to load data: {error.ToString()}");
            });
    }

    private bool DoesGameSaveDataExist()
    {
        // Check if PlayerPrefs has the key for GameSaveData
        string key = typeof(GameSaveData).Name;
        return PlayerPrefs.HasKey(key);
    }

    private void ClearAllSaveData()
    {
        try
        {
            // Clear PlayerPrefs save data
            if (saveSystem is PlayerPrefsSaveSystem)
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
            }

            // Clear mission progress file
            ClearMissionProgressData();

            // Clear any other persistent data files if needed
            ClearOtherPersistentData();

            Debug.Log("All save data cleared successfully");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error clearing save data: {ex.Message}");
        }
    }

    private void ClearMissionProgressData()
    {
        try
        {
            string missionProgressPath = System.IO.Path.Combine(Application.persistentDataPath, "MissionProgress.json");
            if (System.IO.File.Exists(missionProgressPath))
            {
                System.IO.File.Delete(missionProgressPath);
                Debug.Log("Mission progress data cleared");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error clearing mission progress data: {ex.Message}");
        }
    }

    private void ClearOtherPersistentData()
    {
        // Add any other persistent data files that need to be cleared
        // For example:
        // - Achievement data
        // - Settings files
        // - Cache files
        // etc.
    }

    private GameSaveData CreateNewSaveData()
    {
        GameSaveData newSaveData = new GameSaveData();
        //newSaveData.gameData.gameVersion = currentGameVersion;

        //// Set punya to 4.5L (450,000) = 4.5 × 10^5
        //MantissaExponent initialPunya = new MantissaExponent(4.5, 5);
        //newSaveData.currencySaveData.SetPunya(initialPunya);
        //newSaveData.currencySaveData.isInitialized = true;

        // Initialize other default values as needed
        // newSaveData.gameData = new GameData();
        // newSaveData.facilitiesMasterSaveData = new FacilitiesMasterSaveData();
        // etc.

        return newSaveData;
    }

    private bool ShouldClearData(GameSaveData data)
    {
        //if (data.gameData == null || string.IsNullOrEmpty(data.gameData.gameVersion))
        //{
        //    // No version info, assume it's from an old version that needs clearing
        //    return true;
        //}

        //// Check if current save data version is in the list of versions to clear
        //foreach (string versionToClear in versionsToClear)
        //{
        //    if (data.gameData.gameVersion == versionToClear)
        //    {
        //        return true;
        //    }
        //}

        return false;
    }

    private void UpdateAnalyticsData()
    {
        //SaveData.analyticsData.UpdateAnalyticsData();
        //SaveAsync();
    }

    public async Task LoadAsync<T>(Action<T> onSuccess = null, Action<Exception> onFailure = null)
    {
        if (saveSystem == null)
        {
            onFailure?.Invoke(new InvalidOperationException("Save system not initialized."));
            return;
        }

        try
        {
            var data = await saveSystem.LoadDataAsync<T>();
            onSuccess?.Invoke(data);
        }
        catch (Exception ex)
        {
            onFailure?.Invoke(ex);
        }
    }

    public async Task SaveAsync(Action onSuccess = null, Action<Exception> onFailure = null)
    {
        Debug.Log($"[SaveManager] SaveAsync called. isFirstTimeUser={{saveData?.preferenceSaveData?.isFirstTimeUser}}, savedLanguage={{saveData?.preferenceSaveData?.savedLanguage}}");
        if (saveSystem == null)
        {
            Debug.LogError("[SaveManager] Save system not initialized.");
            onFailure?.Invoke(new InvalidOperationException("Save system not initialized."));
            return;
        }
        try
        {
            await saveSystem.SaveDataAsync(saveData);
            Debug.Log("[SaveManager] SaveAsync completed successfully.");
            onSuccess?.Invoke();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] SaveAsync failed: {ex}");
            onFailure?.Invoke(ex);
        }
    }
}
