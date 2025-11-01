using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using NaughtyAttributes;
using Nukebox.Games.MissionSystem;

using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.Core;
using PrimaryMeta;
using UnityEngine.EventSystems;
using Nukebox.Games.CurrencySystem.Economy;
using System;
using Nukebox.Input;
using Nukebox.Games.View.Time;
using Nukebox.Games.Utils;
using System.Threading.Tasks;
using System.Linq;
using Nukebox.Games.StaticCoroutineScheduler;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;

public class Rathyatra : MonoBehaviour
{
    [Header("Read only Variables: ")]
    [ReadOnly][SerializeField] private RathyatraConfig rathyatraConfig;

    [Header("Editor Only Variables: ")]
    [SerializeField] private string editorMissionID;
    [SerializeField] private bool rathStarted;

    [Header("Mouse Details: ")]
    [SerializeField][ReadOnly] private Vector3 _mouseDownPosition;
    [SerializeField][ReadOnly] private float _clickThreshold = 10f;

    private ISignalManager signalManager;

    [SerializeField] private string ftueSequenceID;

    [SerializeField] private RathyatraManager rathyatraManager;
    [SerializeField] private RathyatraAnimator rathyatraAnimator;

    [SerializeField] private int rathyatraLevel = 0; //Default 0. 1 -> Upgraded
    public int RathyatraLevel => rathyatraLevel;

    [SerializeField] private Transform cameraFocusPoint;

    [Header("Sound Details: ")]
    [SerializeField] private List<ProximitySoundPlayer> chantSoundProximity;
    //[SerializeField] private ProximitySoundPlayer rathSoundProximity;
    [SerializeField] private string rathUpgradeSfxName;

    private FeedbackManager feedbackManager;
    private int currentSoundIdx = 0;
    private Coroutine chantRoutine = null;
    [SerializeField] private bool isRathMoving = false;

    [SerializeField] private int rathCirclesCompleted = 0;
    public int RathCirclesCompleted => rathCirclesCompleted;

    private void Awake()
    {
        ServiceLocator.RegisterService(this);

        rathyatraConfig ??= Resources.Load<RathyatraConfig>("RathyatraConfig");

        signalManager = ServiceLocator.GetService<ISignalManager>();

        signalManager?.AddListener<OnMissionCompleteSignal>(HandleVisibility);

        feedbackManager = ServiceLocator.GetService<FeedbackManager>();

        LoadData();
    }

    private void LoadData()
    {        
        rathyatraLevel = SaveSystemHelper.Rathyatra.Data.rathyatraLevel;

        rathCirclesCompleted = SaveSystemHelper.Rathyatra.Data.rathCirclesCompleted;
    }

    private void Start()
    {
        Initialize();
        FTUEManager.SignalBus += OnClickRath;
    }

    private void Initialize()
    {
        HandleVisibility();
    }

    private void OnEnable()
    {
        EventTimerManager.OnEventEnded += OnEventEnded;
        signalManager.AddListener<OnRathMoveStatus>(OnRathMoveStatusUpdated);

        isRathMoving = false;
    }

    private void OnClickRath(string obj)
    {
        if (obj == "ClickedOnSprite_Rath")
        {
            OnRathyatraClicked();
        }
    }

    private void OnRathMoveStatusUpdated(OnRathMoveStatus status)
    {
        isRathMoving = status.isMoving;
    }

    private void OnEventEnded(EventTimerManager manager)
    {
        HandleVisibility();
    }

    private void OnDisable()
    {
        EventTimerManager.OnEventEnded -= OnEventEnded;
        signalManager.RemoveListener<OnRathMoveStatus>(OnRathMoveStatusUpdated);
    }

    private void HandleVisibility(OnMissionCompleteSignal signal = null)
    {
        bool isEventActive = rathyatraConfig.IsEventActive;

        bool isSpecifiedMissionClaimed = GameMissionListener.Instance.MissionManagerLong.IsMissionIDClaimed(rathyatraConfig.UnlockMissionID);

        var isRathUnlocked = isEventActive && isSpecifiedMissionClaimed && EventTimerManager.Instance.Timer.IsGlobalEventActive;

        transform.parent.gameObject.SetActive(isRathUnlocked);

        if (isRathUnlocked)
        {
            HandleRathVisuals();
            StaticCoroutineScheduler.Schedule(() =>
            {
                PlayFTUE();
            }, 0.1f);
        }
    }

    private async Task PlayFTUE()
    {
        signalManager.SendSignal(new OnRathIntroductionSignal());

        var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        if (EventTimerManager.Instance.HasUserStarted && EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds > 0)
        {
            await _ftueManager.StartSequenceAsync("sequence20");
            await _ftueManager.StartSequenceAsync("sequence21");
            await _ftueManager.StartSequenceAsync("sequence22");
        }
    }

    public void FocusCamera(Action onComplete = null)
    {
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        var isFtueSequenceCompleted = !ftueManager.IsSequenceCompleted(ftueSequenceID ?? "sequence20");

        if (!isFtueSequenceCompleted)
            return;

        var camera = ServiceLocator.GetService<CameraMovement>();

        //Show HUD
        // signalManager.SendSignal(new ShowRathytraHUDSignal());

        camera.PanCameraToTargetDestination(
            target: cameraFocusPoint,
            zoomLevel: 35,
            shouldLockCamera: false,
            onComplete);
    }

    public void UpgradeRathYatra()
    {
        PlafSfxOneShot(rathUpgradeSfxName);

        rathyatraAnimator.UpgradeRathyatra();

        rathyatraLevel += 1;

        GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);

        SaveData();

        //To Update HUD to show total offering collected from Build Divine Rath
        var onOfferingCollectedSignal = new OnOfferingCollectedSignal();
        signalManager.SendSignal(onOfferingCollectedSignal);

        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.RathUpgrade, AnalyticsProviders.Firebase, new AnalyticsParameter("#", rathyatraLevel));
    }

    private void HandleRathVisuals()
    {
        rathyatraAnimator.HandleRathVisualBasedOnLevel(rathyatraLevel);
    }

    private async void SaveData()
    {
        SaveSystemHelper.Rathyatra.ModifyData(d => d.rathyatraLevel = rathyatraLevel);
    }

    #region Input Detection
    private void OnMouseDown()
    {
        _mouseDownPosition = Input.mousePosition;
    }

    private void OnMouseUpAsButton()
    {
        if (EventSystemExtension.IsPointerOverUIObject(EventSystem.current))
            return;

        float distance = Vector3.Distance(_mouseDownPosition, Input.mousePosition);
        if (distance > _clickThreshold)
            return;

        OnRathyatraClicked();
    }

    private void OnRathyatraClicked()
    {
        rathyatraManager ??= ServiceLocator.GetService<RathyatraManager>();

        if (rathyatraAnimator == null)
        {
            rathyatraAnimator = GetComponent<RathyatraAnimator>();
        }

        if (rathyatraLevel == 1 || (EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds <= 0))
        {
            if (chantRoutine == null)
                chantRoutine = StartCoroutine(PlayChantSfx());

            if (!isRathMoving)
            {
                var camera = ServiceLocator.GetService<CameraMovement>();
                camera.PanCameraToTargetDestination(this.transform, 35, true, () =>
                {
                    signalManager.SendSignal(new OpenRathyatraBottomHUDSignal());
                }); 
            }
        }
        else
        {
            signalManager.SendSignal(new OpenRathYatraPopUpSignal());
        }
    }
    #endregion

    public void MoveRath()
    {
        if (isRathMoving)
            return;

        isRathMoving = true;

        rathyatraAnimator.PlayRathyatraMoveAnimation();
    }

    private void OnDestroy()
    {
        signalManager?.RemoveListener<OnMissionCompleteSignal>(HandleVisibility);
        FTUEManager.SignalBus -= OnClickRath;
    }

    public void OpenRathRewardScreen()
    {
        Debug.Log("OpenRathRewardScreen ");
        signalManager.SendSignal(new OpenRathYatraRewardPopUpSignal());
    }

    private IEnumerator PlayChantSfx()
    {
        var chantSfx = GetRandomChantSound();
        if (chantSfx != null)
        {
            var clip = feedbackManager.GetSfxAudioClip(chantSfx.AudioClipName);
            chantSfx.StartProximitySound();
            if (clip != null)
                yield return new WaitForSecondsRealtime(clip.length);
        }
        chantRoutine = null;
    }

    private void PlafSfxOneShot(string sfxname)
    {
        feedbackManager ??= ServiceLocator.GetService<FeedbackManager>();
        if (feedbackManager != null)
            feedbackManager.PlayAudioClipOneShot(sfxname);
    }

    public ProximitySoundPlayer GetRandomChantSound()
    {
        if (chantSoundProximity == null || chantSoundProximity.Count == 0)
            return null;

        if (chantSoundProximity.Count == 1)
        {
            currentSoundIdx = 0;
            return chantSoundProximity[0];
        }

        var availableIndices = Enumerable.Range(0, chantSoundProximity.Count)
            .Where(i => i != currentSoundIdx)
            .ToList();

        currentSoundIdx = availableIndices[UnityEngine.Random.Range(0, availableIndices.Count)];
        return chantSoundProximity[currentSoundIdx];
    }

    public void IncrementCount()
    {
        if (isRathMoving)
        {
            rathCirclesCompleted += 1;

            //Save
            var rathyatraSaveData = SaveSystemHelper.Rathyatra.Data;
            rathyatraSaveData.rathCirclesCompleted = rathCirclesCompleted;

            isRathMoving = false;

            if (rathCirclesCompleted == rathyatraConfig.NumberOfRounds)
            {
                //Force End Event;
                EventTimerManager.Instance.Timer.ForceExpireEventTimer();
            }

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.RathCycles, AnalyticsProviders.Firebase, new AnalyticsParameter("#", rathCirclesCompleted));

        }
    }
}