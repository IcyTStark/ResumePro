using Nukebox.Games.MissionSystem;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

using NaughtyAttributes;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.View.Time;
using Nukebox.Games.Core;
using System;
using Nukebox.Games.Utils;
using System.Threading.Tasks;
using Nukebox.Games.GameSaveSystem.Data;

public class RathyatraManager : MonoBehaviour
{
    private ISignalManager signalManager;

    [Header("Readonly Variables: ")]
    [SerializeField][ReadOnly] private RathyatraConfig rathyatraConfig;

    [Header("Editor Only Variables: ")]
    [SerializeField] private bool hasEventStarted;
    [SerializeField] private int offeringCountPerDevotee;
    [SerializeField] private string editorMissionID;

    [SerializeField][ReadOnly] private Temple temple;
    private RathyatraSpawner rathyatraSpawner;
    private CollectiblePoolManager collectiblePoolManager;

    [ReadOnly][SerializeField] private RathyatraState currentYatraState;
    public RathyatraState CurrentRathyatraState => currentYatraState;

    [SerializeField][ReadOnly] private int currentDevoteeEntered;

    [SerializeField] private bool isRathUpgraded = false;
    public bool IsRathUpgraded => isRathUpgraded;

    private void Awake()
    {
        rathyatraConfig ??= Resources.Load<RathyatraConfig>("RathyatraConfig");
        ServiceLocator.RegisterService(this);
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void Start()
    {
        Initialize();

        ManageRathyatraState();

        ShowEventEndPopUpIfNotShown();

        EventTimerManager.OnUserParticipationEnded += OnParticipationEnded;

        if (PlayerPrefs.GetInt("rath_reward_screen_shown", 0) == 1 && PlayerPrefs.GetInt("rath_congrates_screen_shown", 0) == 0)
        {
            PlayerPrefs.SetInt("rath_congrates_screen_shown", 1);
            signalManager.SendSignal(new OpenRathYatraPopUpSignal());
        }

        if (PlayerPrefs.GetInt("rath_congrates_screen_shown", 0) == 1)
        {
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            var isFtueSequenceCompleted = ftueManager.IsSequenceCompleted("sequence24");

            PlayFtue();

        }
    }

    private async Task PlayFtue()
    {
        var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        await _ftueManager.StartSequenceAsync("sequence24");
        await _ftueManager.StartSequenceAsync("sequence25");
    }

    private void ShowEventEndPopUpIfNotShown()
    {
        var isEventEndPopUpShown = SaveSystemHelper.Rathyatra.Data.isEventEndPopUpShown;

        if (!isEventEndPopUpShown && EventTimerManager.Instance.HasUserStarted && EventTimerManager.Instance.IsEventExpired)
        {
            signalManager.SendSignal(new OpenRathYatraPopUpSignal());
        }
    }

    private void OnParticipationEnded(EventTimerManager manager)
    {
        currentYatraState = RathyatraState.ActiveEvent;

        signalManager.SendSignal(new ShowRathytraHUDSignal());
    }

    private void ManageRathyatraState(OnOfferingCollectedSignal signal = null)
    {
        if (rathyatraConfig.IsEventActive && EventTimerManager.Instance.Timer.IsGlobalEventActive)
        {
            var currentOffering = EconomyManager.Instance.GetOfferingAmount();
            var maxOffering = rathyatraConfig.EventTargetValue;

            if (EventTimerManager.Instance.HasUserStarted && EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds > 0)
            {
                currentYatraState = (currentOffering < maxOffering) ? RathyatraState.Introduction : RathyatraState.ActiveEvent;
            }
            else if (EventTimerManager.Instance.HasUserStarted && EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds <= 0)
            {
                currentYatraState = RathyatraState.ActiveEvent;
            }

            if (currentYatraState == RathyatraState.ActiveEvent)
            {
                if (EventTimerManager.Instance.HasUserStarted && EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds > 0)
                {
                    PlayFtueAsync();
                }
            }
        }
        else
        {
            currentYatraState = RathyatraState.EventEnded;
        }
    }

    private async Task PlayFtueAsync()
    {
        var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        await _ftueManager.StartSequenceAsync("sequence23");
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(OnDivinityLevelChanged);
        signalManager.AddListener<OnOfferingCollectedSignal>(ManageRathyatraState);
        signalManager.AddListener<OnDevoteeExitedFromTemple>(CheckForCollectibleSpawn);

        signalManager.AddListener<OnMissionCompleteSignal>(OnMissionCompleted);
        FTUEManager.SignalBus += OnCollectableFtueStarted;

        EventTimerManager.OnEventEnded += OnEventEnded;
    }

    private void OnEventEnded(EventTimerManager manager)
    {
        currentYatraState = RathyatraState.EventEnded;
        //RewardPlayer();
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelChanged);
        signalManager.RemoveListener<OnOfferingCollectedSignal>(ManageRathyatraState);
        signalManager.RemoveListener<OnDevoteeExitedFromTemple>(CheckForCollectibleSpawn);

        signalManager.RemoveListener<OnMissionCompleteSignal>(OnMissionCompleted);

        EventTimerManager.OnEventEnded -= OnEventEnded;
    }

    private void OnCollectableFtueStarted(string signalName)
    {
        if (signalName == "SpawnCollectable")
        {
            FTUEManager.SignalBus -= OnCollectableFtueStarted;
            SpawnCollectible(true);
        }
    }

    private void Initialize()
    {
        if (!rathyatraConfig.IsEventActive)
            return;

        InitializeRathyatra();
    }

    private void InitializeRathyatra()
    {
        // Initialize spawner first
        rathyatraSpawner = ServiceLocator.GetService<RathyatraSpawner>();
        if (rathyatraSpawner == null)
        {
            Debug.LogWarning("RathyatraSpawner not found in ServiceLocator");
            return;
        }

        // Initialize event status
        HandleEventStartStatus();

        // Get initial offering count
        GetOfferingCountToProduceOffering();

        // Initialize systems if event should start
        //if (hasEventStarted)
        {
            rathyatraSpawner.SpawnRathyatraSystem();
            collectiblePoolManager = ServiceLocator.GetService<CollectiblePoolManager>();
        }
    }

    private void HandleEventStartStatus()
    {
        bool isEventActive = rathyatraConfig.IsEventActive;
        bool isSpecifiedMissionClaimed = GameMissionListener.Instance.MissionManagerLong.IsMissionIDClaimed(rathyatraConfig.UnlockMissionID);

        hasEventStarted = isEventActive && isSpecifiedMissionClaimed && EventTimerManager.Instance.Timer.IsGlobalEventActive;

        if (isEventActive && isSpecifiedMissionClaimed)
            EventTimerManager.Instance.TryStartUserParticipation();
    }

    private void GetOfferingCountToProduceOffering()
    {
        if (rathyatraConfig.IsEventActive && EventTimerManager.Instance.Timer.IsGlobalEventActive)
        {
            offeringCountPerDevotee = rathyatraConfig.ReturnDevoteeVisitCountBasedOnDivinityLevel();
        }
    }

    private void OnDivinityLevelChanged(OnDivinityLevelIncreased signal)
    {
        GetOfferingCountToProduceOffering();
    }

    private void OnMissionCompleted(OnMissionCompleteSignal signal)
    {
        // Re-check if event should start after mission completion
        //bool wasEventStarted = hasEventStarted;
        HandleEventStartStatus();

        // If event just started, initialize the systems
        //if (!wasEventStarted && hasEventStarted)
        //{
        //    if (rathyatraSpawner != null)
        //    {
        //        rathyatraSpawner.SpawnRathyatraSystem();
        //        collectiblePoolManager = ServiceLocator.GetService<CollectiblePoolManager>();
        //    }
        //}
    }

    private void CheckForCollectibleSpawn(OnDevoteeExitedFromTemple signal = null)
    {
        if (!EventTimerManager.Instance.Timer.IsGlobalEventActive)
            return;

        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        var isFtueSequenceCompleted = ftueManager.IsSequenceCompleted("sequence21");

        if (!isFtueSequenceCompleted)
            return;

        currentDevoteeEntered++;

        if (currentDevoteeEntered >= offeringCountPerDevotee)
        {
            SpawnCollectible();
            currentDevoteeEntered = 0; //Reset it
        }
    }

    [Button("Simulate Collectible")]
    // Public method for other systems to spawn collectibles
    private void SpawnCollectible(bool ftueRunning = false)
    {
        if (!hasEventStarted || collectiblePoolManager == null)
            return;

        temple ??= ServiceLocator.GetService<Temple>();
        if (temple == null)
            return;

        GameObject collectable = collectiblePoolManager.SpawnCollectible(temple.transform.position);
        if (ftueRunning)
        {
            //var ftueIdentifier = collectable.AddComponent(typeof(FTUEIdentifier)).GetComponent<FTUEIdentifier>();
            //ftueIdentifier.ElementId = "collectable";
        }
    }

    // Public getters for other systems
    public bool IsEventActive => hasEventStarted;
    public int OfferingCountPerDevotee => offeringCountPerDevotee;

    public void RewardPlayer()
    {
        if (EventTimerManager.Instance.HasUserStarted && EventTimerManager.Instance.IsEventExpired)
        {
            var offeringCollected = SaveSystemHelper.Currency.Data.GetOffering();
            var offeringToPunya = rathyatraConfig.ReturnRewardValue((int)offeringCollected);

            EconomyManager.Instance.AddCurrency(Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya, offeringToPunya);

            SaveSystemHelper.Currency.ModifyData(d => d.offering = 0);
        }
    }
}