using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Utils.ServiceLocator;
using Utils.Signals;
using System;

/// <summary>
/// Manages all donation boxes in the game
/// Optional manager for centralized control
/// </summary>
public class DonationBoxManager : MonoBehaviour
{
    [Header("Donation Boxes")]
    [SerializeField] private List<DonationBox> donationBoxes = new List<DonationBox>();

    [Header("Unlock Configuration")]
    [SerializeField] private DonationBoxUnlockConfigSO unlockConfig;

    private static DonationBoxManager _instance;
    private ISignalManager signalManager;

    public static DonationBoxManager Instance => _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        // Register with service locator (optional)
        ServiceLocator.RegisterService(this);
        signalManager = ServiceLocator.GetService<ISignalManager>();

        signalManager?.AddListener<OnDivinityLevelIncreased>(CheckDivinityCondition);

        InitializeManager();
    }

    private void OnDestroy()
    {
        signalManager?.RemoveListener<OnDivinityLevelIncreased>(CheckDivinityCondition);
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void CheckDivinityCondition(OnDivinityLevelIncreased increased)
    {
        CheckUnlockConditions();
    }

    private void InitializeManager()
    {
        // Find all donation boxes in scene
        FindAllDonationBoxes();

        // Check unlock conditions
        CheckUnlockConditions();

        Debug.Log($"[DonationBoxManager] Initialized with {donationBoxes.Count} donation boxes");
    }

    private void FindAllDonationBoxes()
    {
        // Find all donation boxes if not manually assigned
        if (donationBoxes == null || donationBoxes.Count == 0)
        {
            donationBoxes = FindObjectsByType<DonationBox>(FindObjectsSortMode.None).ToList();
            donationBoxes = donationBoxes.OrderBy(d => d.InstanceId).ToList();
        }
    }

    #region Unlock Management

    private void CheckUnlockConditions()
    {
        if (unlockConfig == null)
            return;

        foreach (var box in donationBoxes)
        {
            if (!box.IsUnlocked)
            {
                CheckAndUnlockBox(box);
            }
        }
    }

    private void CheckAndUnlockBox(DonationBox box)
    {
        if (unlockConfig == null)
            return;

        var condition = unlockConfig.GetUnlockCondition(box.InstanceId);

        if (condition != null && condition.IsUnlockConditionMet())
        {
            UnlockDonationBox(box.InstanceId);
        }
    }

    public void UnlockDonationBox(int instanceId)
    {
        var box = GetDonationBox(instanceId);

        if (box == null)
        {
            Debug.LogError($"[DonationBoxManager] Donation box {instanceId} not found!");
            return;
        }

        if (box.IsUnlocked)
        {
            Debug.LogWarning($"[DonationBoxManager] Donation box {instanceId} already unlocked!");
            return;
        }

        box.Unlock();

        Debug.Log($"[DonationBoxManager] Unlocked donation box {instanceId}");
    }

    #endregion

    #region Collection Management

    public void CollectAll()
    {
        int totalCollected = 0;

        foreach (var box in donationBoxes)
        {
            if (box.IsUnlocked && box.CurrentStoredPunya > 0)
            {
                long before = box.CurrentStoredPunya;
                box.CollectPunya();
                totalCollected++;

                Debug.Log($"[DonationBoxManager] Collected from box {box.InstanceId}: {before} punya");
            }
        }

        if (totalCollected > 0)
        {
            Debug.Log($"[DonationBoxManager] Collected from {totalCollected} donation boxes");
        }
    }

    public long GetTotalStoredPunya()
    {
        long total = 0;

        foreach (var box in donationBoxes)
        {
            if (box.IsUnlocked)
            {
                total += box.CurrentStoredPunya;
            }
        }

        return total;
    }

    #endregion

    #region Getters

    public DonationBox GetDonationBox(int instanceId)
    {
        return donationBoxes.Find(b => b.InstanceId == instanceId);
    }

    public List<DonationBox> GetAllDonationBoxes()
    {
        return donationBoxes;
    }

    public List<DonationBox> GetUnlockedDonationBoxes()
    {
        return donationBoxes.Where(b => b.IsUnlocked).ToList();
    }

    public int GetUnlockedCount()
    {
        return donationBoxes.Count(b => b.IsUnlocked);
    }

    public int GetTotalCount()
    {
        return donationBoxes.Count;
    }

    #endregion

    #region Statistics

    public float GetTotalGenerationRate()
    {
        float total = 0;

        foreach (var box in donationBoxes)
        {
            if (box.IsUnlocked)
            {
                total += box.PunyaPerMinute;
            }
        }

        return total;
    }

    public long GetTotalStorageCapacity()
    {
        long total = 0;

        foreach (var box in donationBoxes)
        {
            if (box.IsUnlocked)
            {
                total += box.StorageCapacity;
            }
        }

        return total;
    }

    public float GetTotalFillPercentage()
    {
        long totalStored = GetTotalStoredPunya();
        long totalCapacity = GetTotalStorageCapacity();

        if (totalCapacity == 0)
            return 0;

        return (float)totalStored / totalCapacity;
    }

    #endregion

    #region Debug

#if UNITY_EDITOR
    [ContextMenu("Debug - Show All Stats")]
    private void DebugShowAllStats()
    {
        Debug.Log("=== DONATION BOX MANAGER STATS ===");
        Debug.Log($"Total Boxes: {GetTotalCount()}");
        Debug.Log($"Unlocked: {GetUnlockedCount()}");
        Debug.Log($"Total Generation Rate: {GetTotalGenerationRate()}/min");
        Debug.Log($"Total Storage: {GetTotalStoredPunya()}/{GetTotalStorageCapacity()}");
        Debug.Log($"Fill Percentage: {GetTotalFillPercentage() * 100:F1}%");

        foreach (var box in donationBoxes)
        {
            Debug.Log($"\nBox {box.InstanceId}:");
            Debug.Log($"  Unlocked: {box.IsUnlocked}");
            Debug.Log($"  Level: {box.FacilityLevel}");
            Debug.Log($"  Stars: {box.StarRating}");
            Debug.Log($"  Generation: {box.PunyaPerMinute}/min");
            Debug.Log($"  Storage: {box.CurrentStoredPunya}/{box.StorageCapacity}");
        }
    }

    [ContextMenu("Debug - Unlock All")]
    private void DebugUnlockAll()
    {
        foreach (var box in donationBoxes)
        {
            if (!box.IsUnlocked)
            {
                box.Unlock();
            }
        }
        Debug.Log("[DonationBoxManager] Unlocked all donation boxes");
    }

    [ContextMenu("Debug - Collect All")]
    private void DebugCollectAll()
    {
        CollectAll();
    }
#endif

    #endregion
}