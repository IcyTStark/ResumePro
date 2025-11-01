using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Facilities.Facilities;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.RemoteConfig;
using System.Collections.Generic;
using System.Collections;

public class Karthikeya : Facility
{
    [SerializeField] private KarthikeyaUpgradeMissionConfig karthikeyaUpgradeConfigSO;

    private IDevoteePrayerManager devoteeVisitMultiplier;
    private Dictionary<IVisitor, Coroutine> activeVisitors = new Dictionary<IVisitor, Coroutine>();

    protected override void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        ServiceLocator.RegisterService(this);

        devoteeVisitMultiplier = ServiceLocator.GetService<IDevoteePrayerManager>();
    }

    public override void OnVisitorEntered(IVisitor visitor)
    {
        Coroutine visitorCoroutine = StartCoroutine(ProcessVisitor(visitor));
        activeVisitors[visitor] = visitorCoroutine;

        currentCapacityCount++;
        facilityWorldUIHandler?.UpdateCapacityUI();
    }

    private IEnumerator ProcessVisitor(IVisitor visitor)
    {
        float prayerTime = serveTime * devoteeVisitMultiplier.GetPrayerTimeMultiplier();
        float elapsedTime = 0f;

        while (elapsedTime < prayerTime)
        {
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        currentCapacityCount--;
        facilityWorldUIHandler?.UpdateCapacityUI();

        activeVisitors.Remove(visitor);

        signalManager ??= ServiceLocator.GetService<ISignalManager>();
        GenerateRevenue();

        if (visitor is DevoteeStateManager devotee)
        {
            OnDevoteeProcessingSignal signal = new()
            {
                devotee = devotee,
                exitPointTransform = facilityExitPoint
            };
            signalManager.SendSignal(signal);
        }
        else if (visitor is SaadhuStateManager saadhu)
        {
            OnSaadhuProcessingSignal signal = new()
            {
                saadhu = saadhu,
                exitPointTransform = facilityExitPoint
            };
            signalManager.SendSignal(signal);
        }
    }

    private void OnEnable()
    {
        signalManager?.AddListener<OnSpecialMandirTimerCompleted>(HandleTimerCompleted);
    }

    private void OnDisable()
    {
        signalManager?.RemoveListener<OnSpecialMandirTimerCompleted>(HandleTimerCompleted);
    }

    // FIX: Check facility type before updating
    private void HandleTimerCompleted(OnSpecialMandirTimerCompleted signal)
    {
        if (signal.facility == FacilityTypes.KARTHIKEYA)
        {
            UpdateBuilding();
		}
    }

    private void UpdateMissions()
    {
		if (karthikeyaUpgradeConfigSO == null) {
			Debug.LogWarning("BoosterMissionConfig not assigned!");
			return;
		}

		GameData gameData = SaveSystemHelper.GameData.Data;
		int currentDivinityLevel = gameData.divinityLevel;

        string missionId = karthikeyaUpgradeConfigSO.GetKarthikeyaUpgradeMissionForLevel(facilityLevel);

        if (!string.IsNullOrEmpty(missionId))
        {
            MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
        }
    }

    public override bool IsSpaceAvailableInFacility()
    {
        return facilityLevel == 5;
    }

    protected override void OpenUpgradeMenu()
    {
        
    }

    public override void Initialize(Vector3 position, FacilityDirections direction, int count)
    {
        base.Initialize(position, direction, count);

        UpdateBuilding(onSpawn: true);
    }

    private void UpdateBuilding(bool onSpawn = false)
    {
        Sprite selectedFacilityBasedOnDirection = null;

        if (onSpawn)
        {
            UpdateMissions();

            selectedFacilityBasedOnDirection = facilityPrefabsBasedOnFacing
                .GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

            if (selectedFacilityBasedOnDirection != null)
            {
                facilitySprite.sprite = selectedFacilityBasedOnDirection;
            }

            return;
        }

        facilityLevel++;

        facilityAnimator?.UpgradeFacility();

        var saveData = SaveSystemHelper.KarthikeyaSaveData.Data;
        if (saveData != null)
        {
            saveData.karthikeyaLevel = facilityLevel;
            SaveSystemHelper.KarthikeyaSaveData.MarkAsDirty();
            _ = SaveSystemHelper.SaveAllDataAsync();
        }

        signalManager?.SendSignal(new OnKarthikeyaBuildingUpdatedSignal());

        selectedFacilityBasedOnDirection = facilityPrefabsBasedOnFacing
                .GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

        if (selectedFacilityBasedOnDirection != null)
        {
            facilitySprite.sprite = selectedFacilityBasedOnDirection;
        }

        Debug.Log($"[Karthikeya] Building upgraded to level {facilityLevel}");

        UpdateMissions();
    }

    protected override void LoadData()
    {
        KarthikeyaSaveData saveData = SaveSystemHelper.KarthikeyaSaveData?.Data;

        if (saveData == null)
        {
            Debug.LogWarning("[Karthikeya] Save data is null, using defaults");
            return;
        }

        facilityLevel = saveData.karthikeyaLevel;
        isUnlocked = saveData.isKarthikeyaUnlocked;

        Debug.Log($"[Karthikeya] Loaded data - Level: {facilityLevel}, Unlocked: {isUnlocked}");
    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        if (signal == null && facilityPrefabsBasedOnFacing != null && facilitySprite != null)
        {
            
        }
    }
}

public class OnKarthikeyaBuildingUpdatedSignal
{

}