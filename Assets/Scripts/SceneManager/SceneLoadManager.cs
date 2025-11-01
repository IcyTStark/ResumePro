using System;
using System.Collections;
using System.Collections.Generic;
using AddressableManagement;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

using UnityEngine.SceneManagement;

using Utils.ServiceLocator;
using Utils.Signals;

public class SceneLoadManager : Singleton<SceneLoadManager>
{
    [Header("Config")]
    [SerializeField] private ForceUpdateConfig config;

    [Header("Editor bools: ")]
    [SerializeField] private bool shouldLoadGameScene = false;

    [Header("Signals: ")]
    [SerializeField] private ISignalManager signalManager;

    protected override void Awake()
    {
        base.Awake();
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        CustomDebug.Log("SceneLoadManager", "OnEnable called.");
        signalManager.AddListener<OnDataLoadedSignal>(OnDataLoaded);
    }

    private void OnDisable()
    {
        CustomDebug.Log("SceneLoadManager", "OnDisable called.");
        signalManager.RemoveListener<OnDataLoadedSignal>(OnDataLoaded);
    }

    private void OnDataLoaded(OnDataLoadedSignal signal)
    {
#if UNITY_EDITOR
        if (shouldLoadGameScene)
#endif
        {
            LoadGameScene();
        }
    }

    public void LoadGameScene()
    {
        if (CheckForceUpdate())
        {
            return;
        }

        var preferenceData = SaveSystemHelper.Preferences.Data;
        if(preferenceData.isFirstTimeUser)
        {
            OpenLanguagePopUpSignal signal = new()
            {
                onButtonClickActionSignal = () =>
                {
                    SceneManager.LoadScene("GameScene");
                }
            };
            signalManager.SendSignal(signal);
        }
        else
        {
            Debug.LogError($"[VersionChecker] Load Scene");
            if (!VersionDetector.shouldControlGameLoading)
                SceneManager.LoadScene("GameScene");
        }  
    }

    private bool CheckForceUpdate()
    {
        string localVersion = Application.version; // real app version
        if (IsUpdateRequired(localVersion, config.versionStr))
        {
            string updateUrl = "";
#if UNITY_ANDROID
            updateUrl = config.platformToStores.Find(p => p.platform == 11)?.url;
#elif UNITY_IOS
            updateUrl = config.platformToStores.Find(p => p.platform == 20)?.url;
#else
            updateUrl = config.platformToStores.Count > 0 ? config.platformToStores[0].url : "";
#endif

            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal(new ForceUpdateSignal(config.versionStr, updateUrl));
            return true;
        }

        return false;
    }

    private bool IsUpdateRequired(string local, string remote)
    {
        Version localVer = new Version(local);
        Version remoteVer = new Version(remote);
        return localVer < remoteVer;
    }

    public void LoadSplashScene()
    {
        SceneManager.LoadScene("SplashScene");
    }


   
}

public class ForceUpdateSignal
{
    public readonly string requiredVersion;
    public readonly string updateUrl;

    public ForceUpdateSignal(string requiredVersion, string updateUrl)
    {
        this.requiredVersion = requiredVersion;
        this.updateUrl = updateUrl;
    }
}