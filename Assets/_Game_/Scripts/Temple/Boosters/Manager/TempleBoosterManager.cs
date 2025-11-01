using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

using NaughtyAttributes;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.BoosterEffects.Signals;
using System;
using System.Collections.Generic;
using Nukebox.Games.GameSaveSystem.Data;

public class TempleBoosterManager : MonoBehaviour
{
    [Header("Configs: ")]
    [SerializeField] private AartiConfigSO aartiConfig;
    public AartiConfigSO AartiConfigSO => aartiConfig;

    [SerializeField] private VIPDarshanConfigSO vipDarshanConfig;
    public VIPDarshanConfigSO VipDarshanConfigSO => vipDarshanConfig;

    [SerializeField] private BhajanConfigSO bhajanConfig;
    public BhajanConfigSO BhajanConfigSO => bhajanConfig;

    private IBooster aartiBooster;
    private IBooster vipDarshanBooster;
    private IBooster bhajanBooster;

    private BoosterFactory boosterFactory;
    private int playerDivinityLevel;

    private ISignalManager signalManager;

    [Header("Editor Variables: ")]
    [SerializeField] [EnableIf("IsInPlayMode")] private bool shouldBypassDivityCheck = false;
    private bool IsInPlayMode() => Application.isPlaying;

    [SerializeField] private BoosterMissionConfigSO missionConfig;

    private void Awake()
    {
        ServiceLocator.RegisterService(this);

        var punyaGenerator = ServiceLocator.GetService<IPunyaGenerator>();
        var prayerManager = ServiceLocator.GetService<IDevoteePrayerManager>();
        var devoteeSpawner = ServiceLocator.GetService<IDevoteeSpawner>();
        var timeProvider = new UnityTimeProvider();

        boosterFactory = new BoosterFactory(
            punyaGenerator,
            prayerManager,
            devoteeSpawner,
            timeProvider
        );

        InitializeBoosters();

        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(SetDivinityLevel);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDivinityLevelIncreased>(SetDivinityLevel);        
    }

    private void Start()
    {
        SetDivinityLevel();
        RestoreBoosterStates();

        missionConfig = Resources.Load<BoosterMissionConfigSO>("BoosterMissionConfigSO");
    }

    private void RestoreBoosterStates()
    {
        BoosterSaveData savedData = SaveSystemHelper.Boosters.Data;

        // If there's no saved data, return
        if (savedData == null)
            return;

        // Get elapsed time since the game was closed
        long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long elapsedSeconds = currentTime - savedData.saveTimestamp;

        // Handle Aarti state
        if (savedData.isAartiActive)
        {
            float remainingActiveTime = savedData.aartiRemainingActiveTime - elapsedSeconds;

            if (remainingActiveTime > 0)
            {
                // Continue the active state with reduced time
                (aartiBooster as BoosterBase).SetRemainingActiveTime(remainingActiveTime);
            }
            else
            {
                // Time has completely elapsed, start cooldown
                float cooldownTime = GetAartiCooldownTotalTime() + remainingActiveTime;
                if (cooldownTime > 0)
                    (aartiBooster as BoosterBase).SetCooldownTime(cooldownTime);
            }
        }
        else if (savedData.isAartiInCooldown)
        {
            float remainingCooldown = savedData.aartiRemainingCooldownTime - elapsedSeconds;

            if (remainingCooldown > 0)
            {
                // Continue cooldown with reduced time
                (aartiBooster as BoosterBase).SetCooldownTime(remainingCooldown);
            }
            // If cooldown elapsed, do nothing (booster will be ready)
        }

        // Handle VIP Darshan state
        if (savedData.isVIPDarshanActive)
        {
            float remainingActiveTime = savedData.vipDarshanRemainingActiveTime - elapsedSeconds;

            if (remainingActiveTime > 0)
            {
                (vipDarshanBooster as BoosterBase).SetRemainingActiveTime(remainingActiveTime);
            }
            else
            {
                float cooldownTime = GetVIPDarshanCooldownTotalTime() + remainingActiveTime;
                if (cooldownTime > 0)
                    (vipDarshanBooster as BoosterBase).SetCooldownTime(cooldownTime);
            }
        }
        else if (savedData.isVIPDarshanInCooldown)
        {
            float remainingCooldown = savedData.vipDarshanRemainingCooldownTime - elapsedSeconds;

            if (remainingCooldown > 0)
            {
                (vipDarshanBooster as BoosterBase).SetCooldownTime(remainingCooldown);
            }
        }

        // Handle Bhajan state
        if (savedData.isBhajanActive)
        {
            float remainingActiveTime = savedData.bhajanRemainingActiveTime - elapsedSeconds;

            if (remainingActiveTime > 0)
            {
                (bhajanBooster as BoosterBase).SetRemainingActiveTime(remainingActiveTime);
            }
            else
            {
                float cooldownTime = GetBhajanCooldownTotalTime() + remainingActiveTime;
                if (cooldownTime > 0)
                    (bhajanBooster as BoosterBase).SetCooldownTime(cooldownTime);
            }
        }
        else if (savedData.isBhajanInCooldown)
        {
            float remainingCooldown = savedData.bhajanRemainingCooldownTime - elapsedSeconds;

            if (remainingCooldown > 0)
            {
                (bhajanBooster as BoosterBase).SetCooldownTime(remainingCooldown);
            }
        }
    }

    private void SetDivinityLevel(OnDivinityLevelIncreased signal = null)
    {
        var divinitySaveData = SaveSystemHelper.GameData.Data;
        playerDivinityLevel = divinitySaveData.divinityLevel;
    }

    private void Update()
    {
        // Cast to BoosterBase to access Update method (or use a different approach)
        (aartiBooster as BoosterBase)?.Update();
        (vipDarshanBooster as BoosterBase)?.Update();
        (bhajanBooster as BoosterBase)?.Update();
    }

    private void InitializeBoosters()
    {
        aartiBooster = boosterFactory.CreateAartiBooster(aartiConfig);
        vipDarshanBooster = boosterFactory.CreateVIPDarshanBooster(vipDarshanConfig);
        bhajanBooster = boosterFactory.CreateBhajanBooster(bhajanConfig);

        AddAartiEventListeners();

        AddVipDarshanBoosterListeners();

        AddBhajanBoosterListeners();
    }

    #region Aarti Booster Methods

    private void AddAartiEventListeners()
    {
        // Subscribe to events
        aartiBooster.OnActivated += () =>
        {
            Debug.Log("Aarti activated");

            OnBoosterActivatedSignal signal = new()
            {
                booster = aartiBooster
            };

            signalManager.SendSignal(signal);
        };

        aartiBooster.OnDeactivated += () =>
        {
            Debug.Log("Aarti deactivated");
            OnBoosterDeactivatedSignal signal = new()
            {
                booster = aartiBooster
            };

            signalManager.SendSignal(signal);
        };

        aartiBooster.OnCooldownStarted += () =>
        {
            OnBoosterStateChanged signal = new()
            {
                booster = aartiBooster
            };

            signalManager.SendSignal(signal);
        };

        aartiBooster.OnCooldownEnded += () =>
        {
            OnBoosterStateChanged signal = new()
            {
                booster = aartiBooster
            };

            signalManager.SendSignal(signal);
        };

        aartiBooster.OnResumed += () =>
        {
            OnBoosterResumedSignal signal = new()
            {
                booster = aartiBooster
            };

            signalManager.SendSignal(signal);
        };
    }

    public bool CanActivateAarti()
    {
        return shouldBypassDivityCheck ? true : playerDivinityLevel >= aartiConfig.UnlockLevel && aartiBooster.CanActivate;
    }

    public void ActivateAarti()
    {
        if (CanActivateAarti())
        {
            aartiBooster.Activate();
            UpdateMissionTrackers(aartiBooster);
            SaveBoosterStates();
        }
    }

    public float GetAartiRemainingTime() => (aartiBooster as BoosterBase)?.GetRemainingActiveTime() ?? 0f;
    public float GetAartiTotalTime() => aartiConfig.ActiveTimerInSeconds;

    public float GetAartiCooldownRemainingTime() => (aartiBooster as BoosterBase)?.GetRemainingCooldownTime() ?? 0f;
    public float GetAartiCooldownTotalTime() => aartiConfig.CooldownTimeInSeconds;

    public bool IsAartiActive() => IsBoosterActive(aartiBooster);
    public bool IsAartiCoolDownActive() => IsBoosterCooldownActive(aartiBooster);

    #endregion

    #region VIP Darshan Booster Methods

    private void AddVipDarshanBoosterListeners()
    {
        vipDarshanBooster.OnActivated += () => {
            Debug.Log("VIP Darshan activated");

            OnBoosterActivatedSignal signal = new()
            {
                booster = vipDarshanBooster
            };

            signalManager.SendSignal(signal);
        };

        vipDarshanBooster.OnDeactivated += () =>
        {
            Debug.Log("VIP Darshan deactivated");

            OnBoosterDeactivatedSignal signal = new()
            {
                booster = vipDarshanBooster
            };

            signalManager.SendSignal(signal);
        };

        vipDarshanBooster.OnCooldownStarted += () =>
        {
            OnBoosterStateChanged signal = new()
            {
                booster = vipDarshanBooster
            };

            signalManager.SendSignal(signal);
        };

        vipDarshanBooster.OnCooldownEnded += () =>
        {
            OnBoosterStateChanged signal = new()
            {
                booster = vipDarshanBooster
            };

            signalManager.SendSignal(signal);
        };

        vipDarshanBooster.OnResumed += () =>
        {
            OnBoosterResumedSignal signal = new()
            {
                booster = vipDarshanBooster
            };

            signalManager.SendSignal(signal);
        };
    }

    public bool CanActivateVIPDarshan()
    {
        return shouldBypassDivityCheck ? true : playerDivinityLevel >= vipDarshanConfig.UnlockLevel && vipDarshanBooster.CanActivate;
    }


    public void ActivateVIPDarshan()
    {
        if (CanActivateVIPDarshan())
        {
            vipDarshanBooster.Activate();
            UpdateMissionTrackers(vipDarshanBooster);
            SaveBoosterStates();
        }
    }

    public float GetVIPDarshanRemainingTime() => (vipDarshanBooster as BoosterBase)?.GetRemainingActiveTime() ?? 0f;
    public float GetVIPDarshanTotalTime() => vipDarshanConfig.ActiveTimerInSeconds;

    public float GetVIPDarshanCooldownRemainingTime() => (vipDarshanBooster as BoosterBase)?.GetRemainingCooldownTime() ?? 0f;
    public float GetVIPDarshanCooldownTotalTime() => vipDarshanConfig.CooldownTimeInSeconds;

    public bool IsVipDarshanActive() => IsBoosterActive(vipDarshanBooster);
    public bool IsVipDarshanCoolDownActive() => IsBoosterCooldownActive(vipDarshanBooster);

    #endregion

    #region Bhajan Booster Methods

    private void AddBhajanBoosterListeners()
    {
        bhajanBooster.OnActivated += () => {
            Debug.Log("Bhajan activated");

            OnBoosterActivatedSignal signal = new()
            {
                booster = bhajanBooster
            };

            signalManager.SendSignal(signal);
        };

        bhajanBooster.OnDeactivated += () =>
        {
            Debug.Log("Bhajan deactivated");
            OnBoosterDeactivatedSignal signal = new()
            {
                booster = bhajanBooster
            };

            signalManager.SendSignal(signal);
        };

        bhajanBooster.OnCooldownStarted += () =>
        {
            OnBoosterStateChanged signal = new()
            {
                booster = bhajanBooster
            };

            signalManager.SendSignal(signal);
        };

        bhajanBooster.OnCooldownEnded += () =>
        {
            OnBoosterStateChanged signal = new()
            {
                booster = bhajanBooster
            };

            signalManager.SendSignal(signal);
        };

        bhajanBooster.OnResumed += () =>
        {
            OnBoosterResumedSignal signal = new()
            {
                booster = bhajanBooster
            };

            signalManager.SendSignal(signal);
        };
    }

    public bool CanActivateBhajan()
    {
        return shouldBypassDivityCheck ? true : playerDivinityLevel >= bhajanConfig.UnlockLevel && bhajanBooster.CanActivate;
    }

    public void ActivateBhajan()
    {
        if (CanActivateBhajan())
        {
            bhajanBooster.Activate();
            UpdateMissionTrackers(bhajanBooster);
            SaveBoosterStates();
        }
    }

    public float GetBhajanRemainingTime() => (bhajanBooster as BoosterBase)?.GetRemainingActiveTime() ?? 0f;
    public float GetBhajanTotalTime() => bhajanConfig.ActiveTimerInSeconds;

    public float GetBhajanCooldownRemainingTime() => (bhajanBooster as BoosterBase)?.GetRemainingCooldownTime() ?? 0f;
    public float GetBhajanCooldownTotalTime() => bhajanConfig.CooldownTimeInSeconds;

    public bool IsBhajanActive() => IsBoosterActive(bhajanBooster);
    public bool IsBhajanCoolDownActive() => IsBoosterCooldownActive(bhajanBooster);

    #endregion

    #region Booster Mission Tracker

    public Dictionary<int, string> AartiMissionIds = new Dictionary<int, string>()
    {
        { 2, "M022" },
        { 3, "M030" },
        { 5, "M031" },
        { 7, "M042" },
        { 10, "M053"  }
    };

    public Dictionary<int, string> DarshanMissionIDs = new Dictionary<int, string>()
    {
        { 3, "M044" },
        { 4, "M048" },
        { 6, "M060" },
        { 7, "M069" },
        { 8, "M122" },
        { 9, "M132" }
    };

    public Dictionary<int, string> BhajanMissionIDs = new Dictionary<int, string>()
    {
        { 8, "M128" },
        { 9, "M075" }
    };

    //private void UpdateMissionTrackers(IBooster booster)
    //{
    //    GameData gameData = SaveSystemHelper.GameData.Data;

    //    int currentDivinityLevel = gameData.divinityLevel;

    //    Dictionary<int, string> selectedMissionPair = booster switch
    //    {
    //        AartiBooster => AartiMissionIds,
    //        BhajanBooster => BhajanMissionIDs,
    //        VIPDarshanBooster => DarshanMissionIDs,
    //        _ => throw new NotImplementedException()
    //    };

    //    if (selectedMissionPair.TryGetValue(currentDivinityLevel, out string missionId))
    //    {
    //        MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
    //    }
    //}

    private void UpdateMissionTrackers(IBooster booster)
    {
        if (missionConfig == null)
        {
            Debug.LogWarning("BoosterMissionConfig not assigned!");
            return;
        }

        GameData gameData = SaveSystemHelper.GameData.Data;
        int currentDivinityLevel = gameData.divinityLevel;

        // Get booster type from the ScriptableObject helper method
        BoosterType boosterType = missionConfig.GetBoosterType(booster);

        // Get mission ID using ScriptableObject
        string missionId = missionConfig.GetMissionIdForBoosterAtLevel(boosterType, currentDivinityLevel);

        if (!string.IsNullOrEmpty(missionId))
        {
            MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
        }
        else
        {
            Debug.Log($"No mission found for {boosterType} at divinity level {currentDivinityLevel}");
        }
    }

    #endregion

    private void SaveBoosterStates()
    {
        BoosterSaveData boosterData = new BoosterSaveData
        {
            // Aarti
            isAartiActive = IsAartiActive(),
            isAartiInCooldown = IsAartiCoolDownActive(),
            aartiRemainingActiveTime = GetAartiRemainingTime(),
            aartiRemainingCooldownTime = GetAartiCooldownRemainingTime(),

            // VIP Darshan
            isVIPDarshanActive = IsVipDarshanActive(),
            isVIPDarshanInCooldown = IsVipDarshanCoolDownActive(),
            vipDarshanRemainingActiveTime = GetVIPDarshanRemainingTime(),
            vipDarshanRemainingCooldownTime = GetVIPDarshanCooldownRemainingTime(),

            // Bhajan
            isBhajanActive = IsBhajanActive(),
            isBhajanInCooldown = IsBhajanCoolDownActive(),
            bhajanRemainingActiveTime = GetBhajanRemainingTime(),
            bhajanRemainingCooldownTime = GetBhajanCooldownRemainingTime(),

            // Current timestamp
            saveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        // Save to the game save data
        SaveSystemHelper.Boosters.Data = boosterData;
        Save();
    }

    public int GetAarthiBoosterUnlock()
    {
        return aartiConfig.UnlockLevel;
    }

    private async void Save()
    {

    }

    private bool IsBoosterActive(object booster) => (booster as BoosterBase)?.IsActive ?? false;
    private bool IsBoosterCooldownActive(object booster) => (booster as BoosterBase)?.IsInCooldown ?? false;

    public List<BoosterUnlockData> GetBoosterUnlock()
    {
        List<BoosterUnlockData> boosterUnlockDatas = new List<BoosterUnlockData>
        {
            GetBoosterData(BoosterTypes.Aarthi),
            GetBoosterData(BoosterTypes.Bhajan),
            GetBoosterData(BoosterTypes.VipDarashan)
        };
        return boosterUnlockDatas;
    }

    public BoosterUnlockData GetBoosterData(BoosterTypes boosterType)
    {
        int divinityLevel = 0;
        switch (boosterType)
        {
            case BoosterTypes.Aarthi:
                divinityLevel = AartiConfigSO.UnlockLevel;
                break;
            case BoosterTypes.Bhajan:
                divinityLevel = BhajanConfigSO.UnlockLevel;
                break;
            case BoosterTypes.VipDarashan:
                divinityLevel = VipDarshanConfigSO.UnlockLevel;
                break;
        }
        return new BoosterUnlockData(boosterType, divinityLevel);
    }
}

public class OnBoosterActivatedSignal
{
    public IBooster booster;
}

public class OnBoosterStateChanged
{
    public IBooster booster;
}

public class OnBoosterDeactivatedSignal
{
    public IBooster booster;
}

public class OnBoosterResumedSignal
{
    public IBooster booster;
}