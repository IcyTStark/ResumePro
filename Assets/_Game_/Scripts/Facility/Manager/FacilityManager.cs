using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Nukebox.Games.Feature.Environment;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class FacilityManager : MonoBehaviour
{
    [SerializeField] private CurrentWorldFacilities currentWorldFacilities;

    [Header("Cached References: ")]
    [SerializeField] private FacilitySpawnSystem facilitySpawnSystem;
    [SerializeField] private FacilityUnlockSystem facilityUnlockSystem;
    [SerializeField] private FacilityUpgradeSystem facilityUpgradeSystem;

    public FacilitySpawnSystem FacilitySpawnSystem => facilitySpawnSystem;
    public FacilityUnlockSystem FacilityUnlockSystem => facilityUnlockSystem;
    public FacilityUpgradeSystem FacilityUpgradeSystem => facilityUpgradeSystem;

    private Dictionary<FacilityTypes, Facility> enumMappedDictionary = new();
    public Dictionary<FacilityTypes, Facility> EnumMappedDictionary => enumMappedDictionary;

    [Header("List References: ")]
    [SerializeField] private List<Facility> availableFacilities = new();
    public List<Facility> AvailableFacilities => availableFacilities;

    private Dictionary<FacilityTypes, List<Facility>> facilityDictionary = new();
    public Dictionary<FacilityTypes, List<Facility>> FacilityDictionary => facilityDictionary;

    private ISignalManager signalManager;

    [Header("Editor Variables: ")]
    [SerializeField] private bool shouldFireFacilitiesReadySignal;

    private void Awake()
    {
        ServiceLocator.RegisterService(this);
        signalManager = ServiceLocator.GetService<ISignalManager>();

        Debug.Log($"Building facility dictionary. Total facilities: {currentWorldFacilities.Facilities.Count}");

        foreach (var facility in currentWorldFacilities.Facilities)
        {
            if (facility != null)
            {
                Debug.Log($"[FM] Adding facility: Type={facility.FacilityType}, Name={facility.name}");
                enumMappedDictionary[facility.FacilityType] = facility;
            }
            else
            {
                Debug.LogWarning("Null facility found in currentWorldFacilities.Facilities list!");
            }
        }

        Debug.Log($"[FM] Dictionary built. Total entries: {enumMappedDictionary.Count}");
        Debug.Log($"[FM] Dictionary keys: {string.Join(", ", enumMappedDictionary.Keys)}");

        facilitySpawnSystem ??= GetComponent<FacilitySpawnSystem>();
        facilityUnlockSystem ??= GetComponent<FacilityUnlockSystem>();
        facilityUpgradeSystem ??= GetComponent<FacilityUpgradeSystem>();

        StartCoroutine(RegisterAllExistingFacilities());
    }

    private void OnDestroy()
    {
        //signalManager.RemoveListener<StartRegisteringFacilitiesSignal>(RegisterFacilities); //Disabled Night Mode
    }

    private void RegisterFacilities(StartRegisteringFacilitiesSignal signal)
    {
        

        StartCoroutine(RegisterAllExistingFacilities());
    }

    private IEnumerator RegisterAllExistingFacilities()
    {
        yield return null;

        var facilities = FindObjectsByType<Facility>(FindObjectsSortMode.None);

        foreach (var facility in facilities)
        {
            RegisterFacility(facility);
        }

        OnFacilitiesReady();
    }

    private void OnFacilitiesReady()
    {
#if UNITY_EDITOR
        if (shouldFireFacilitiesReadySignal)
#endif
        {
            FireFacilitiesReadySignal();
        }
    }

    private void FireFacilitiesReadySignal()
    {
        OnFacilitiesRegisteredSignal signal = new();
        signalManager.SendSignal(signal);
    }

    public void RegisterFacility(Facility facility)
    {
        if (facility == null) return;

        if (!availableFacilities.Contains(facility))
        {
            availableFacilities.Add(facility);
            SetPriorityOrder();
        }
    }

    public void UnregisterFacility(Facility facility)
    {
        if (facility != null)
        {
            availableFacilities.Remove(facility);
            SetPriorityOrder();
        }
    }

    private void SetPriorityOrder()
    {
        availableFacilities = availableFacilities
            .OrderBy(facility => facility.PriorityVisitOrder)
            .ToList();
    }

    public Facility GetFacilityByEnumType(FacilityTypes facilityType)
    {
        if (enumMappedDictionary.TryGetValue(facilityType, out Facility facility))
        {
            return facility;
        }
        else
        {
            Debug.LogError($"Facility of type {facilityType} not found in dictionary.");
            return null;
        }
    }
}