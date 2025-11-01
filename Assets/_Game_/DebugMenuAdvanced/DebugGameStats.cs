using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NaughtyAttributes;
using UnityEngine.UI;
using TMPro;
using System;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.CustomYieldInstructions;

public class DebugGameStats : MonoBehaviour
{
    [BoxGroup("Economy Stats")][SerializeField] private TextMeshProUGUI punyaPerSecond;
    [BoxGroup("Economy Stats")][SerializeField] private TextMeshProUGUI devoteesPerSecondText;
    [BoxGroup("Economy Stats")][SerializeField] private TextMeshProUGUI totalDevoteesServedText;

    [BoxGroup("Game Progress")][SerializeField] private TextMeshProUGUI totalTimeSpentInGame;
    [BoxGroup("Game Progress")][SerializeField] private TextMeshProUGUI totalAdWatchCount;
    [BoxGroup("Game Progress")][SerializeField] private TextMeshProUGUI totalAratiCount;
    [BoxGroup("Game Progress")][SerializeField] private TextMeshProUGUI totalBhajanCount;
    [BoxGroup("Game Progress")][SerializeField] private TextMeshProUGUI totalVipCount;
    [BoxGroup("Game Progress")][SerializeField] private TextMeshProUGUI totalTempleVisitCount;
    [BoxGroup("Game Progress")][SerializeField] private TextMeshProUGUI totalDevoteesServedCount;

    [BoxGroup("Devotee Analytics")][SerializeField] private TextMeshProUGUI activeDevoteesText;
    [BoxGroup("Devotee Analytics")][SerializeField] private TextMeshProUGUI averageDevoteeLifetimeText;
    [BoxGroup("Devotee Analytics")][SerializeField] private TextMeshProUGUI totalDevoteesProcessedText;

    [BoxGroup("System Performance")][SerializeField] private TextMeshProUGUI spawnRateText;
    [BoxGroup("System Performance")][SerializeField] private TextMeshProUGUI despawnRateText;
    [BoxGroup("System Performance")][SerializeField] private TextMeshProUGUI ratioText;
    [BoxGroup("System Performance")][SerializeField] private TextMeshProUGUI systemStatusText;

    [BoxGroup("Analytics Controls")][SerializeField] private Button resetDevoteeAnalyticsButton;
    [BoxGroup("Analytics Controls")][SerializeField] private Button refreshStatsButton;
    [BoxGroup("Analytics Controls")][SerializeField] private TextMeshProUGUI refreshStatusText;

    [BoxGroup("Update Settings")][SerializeField] private float updateInterval = 2f;
    [BoxGroup("Update Settings")][SerializeField] private bool autoUpdate = true;
    [ReadOnly][SerializeField] private bool isUpdating = false;

    // Internal references
    private FacilityManager facilityManager;
    private DevoteeSpawnManager devoteeSpawnManager;
    private float totalDevoteesServed = 0f;
    private Coroutine updateRoutine;

    private void OnEnable()
    {
        Initialize();
        if (autoUpdate)
        {
            StartStatsUpdate();
        }
    }

    private void OnDisable()
    {
        Cleanup();
        StopStatsUpdate();
    }

    private void Initialize()
    {
        InitializeControls();
        InitializeReferences();
        UpdateRefreshStatusDisplay();
    }

    private void InitializeControls()
    {
        if (resetDevoteeAnalyticsButton != null)
        {
            resetDevoteeAnalyticsButton.onClick.AddListener(ResetDevoteeAnalytics);
        }

        if (refreshStatsButton != null)
        {
            refreshStatsButton.onClick.AddListener(RefreshStatsManually);
        }
    }

    private void InitializeReferences()
    {
        facilityManager ??= FindFirstObjectByType<FacilityManager>();
        devoteeSpawnManager ??= FindFirstObjectByType<DevoteeSpawnManager>();

        if (facilityManager == null)
        {
            Debug.LogWarning("FacilityManager not found in scene!");
        }

        if (devoteeSpawnManager == null)
        {
            Debug.LogWarning("DevoteeSpawnManager not found in scene!");
        }
    }

    private void Cleanup()
    {
        if (resetDevoteeAnalyticsButton != null)
        {
            resetDevoteeAnalyticsButton.onClick.RemoveListener(ResetDevoteeAnalytics);
        }

        if (refreshStatsButton != null)
        {
            refreshStatsButton.onClick.RemoveListener(RefreshStatsManually);
        }
    }

    #region Stats Update Management
    [Button("Start Auto Update")]
    public void StartStatsUpdate()
    {
        if (updateRoutine == null)
        {
            updateRoutine = StartCoroutine(UpdateStatsRoutine());
            isUpdating = true;
            autoUpdate = true;
            UpdateRefreshStatusDisplay();
        }
    }

    [Button("Stop Auto Update")]
    public void StopStatsUpdate()
    {
        if (updateRoutine != null)
        {
            StopCoroutine(updateRoutine);
            updateRoutine = null;
            isUpdating = false;
            //autoUpdate = false;
            UpdateRefreshStatusDisplay();
        }
    }

    [Button("Refresh Stats Now")]
    public void RefreshStatsManually()
    {
        UpdateAllStats();
        Debug.Log("Game stats refreshed manually");
    }

    private void UpdateRefreshStatusDisplay()
    {
        if (refreshStatusText != null)
        {
            if (isUpdating)
            {
                refreshStatusText.text = $"Auto Update: ON ({updateInterval}s)";
                refreshStatusText.color = Color.green;
            }
            else
            {
                refreshStatusText.text = "Auto Update: OFF";
                refreshStatusText.color = Color.red;
            }
        }
    }
    #endregion

    #region Main Update Routine
    private IEnumerator UpdateStatsRoutine()
    {
        while (autoUpdate)
        {
            try
            {
                UpdateAllStats();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }

            yield return YieldInstructionPool.WaitForSecondsPooled(updateInterval);
        }
    }

    private void UpdateAllStats()
    {
        UpdateEconomyStats();
        UpdateGameProgressStats();
        UpdateDevoteeAnalytics();
        UpdateSystemPerformance();
    }
    #endregion

    #region Economy Stats
    private void UpdateEconomyStats()
    {
        if (facilityManager == null || devoteeSpawnManager == null) return;

        // Calculate spawn time
        float spawnTime = (devoteeSpawnManager.DevoteeSpawnTime.MinSpawnTime +
                          devoteeSpawnManager.DevoteeSpawnTime.MaxSpawnTime) / 2f;

        float totalServeTime = 0f;
        float totalPunya = 0f;
        float totalDevoteesPerSecond = 0f;

        foreach (var facility in facilityManager.AvailableFacilities)
        {
            totalServeTime += facility.ServeTime;
            totalPunya += facility.punyaPerDevoteeServed;

            if (facility.ServeTime > 0)
            {
                totalDevoteesPerSecond += 1f / facility.ServeTime;
            }
        }

        totalDevoteesServed += totalDevoteesPerSecond * Time.deltaTime;

        float totalTime = spawnTime + totalServeTime;
        float punyaPerSecond = totalTime > 0 ? totalPunya / totalTime : 0f;

        // Update UI
        if (this.punyaPerSecond != null)
            this.punyaPerSecond.text = $"Punya/sec: {punyaPerSecond:F3}";

        if (devoteesPerSecondText != null)
            devoteesPerSecondText.text = $"Devotees Served/sec: {totalDevoteesPerSecond:F2}";

        if (totalDevoteesServedText != null)
            totalDevoteesServedText.text = $"Total Devotees Served: {totalDevoteesServed:F0}";
    }
    #endregion

    #region Game Progress Stats
    private void UpdateGameProgressStats()
    {
        try
        {
            var gameData = SaveSystemHelper.GameData.Data;
            var analyticsData = SaveSystemHelper.Analytics.Data;

            if (totalTimeSpentInGame != null && gameData != null)
            {
                double seconds = gameData.timeSpentInGame;
                TimeSpan time = TimeSpan.FromSeconds(seconds);
                totalTimeSpentInGame.text = $"Time Spent: {time:hh\\:mm\\:ss}";
            }

            if (analyticsData != null)
            {
                if (totalAdWatchCount != null)
                    totalAdWatchCount.text = $"Total Reward Ads Watched: {analyticsData.totalAdsPlayed}";

                if (totalAratiCount != null)
                    totalAratiCount.text = $"Total Arati Performed: {analyticsData.totalAartiPerformed}";

                if (totalBhajanCount != null)
                    totalBhajanCount.text = $"Total Bhajan Performed: {analyticsData.totalBhajanPerformed}";

                if (totalVipCount != null)
                    totalVipCount.text = $"Total Vip Ads Watched: {analyticsData.totalVIPDarshan}";

                if (totalTempleVisitCount != null)
                    totalTempleVisitCount.text = $"Total Temple Visits: {analyticsData.totalTempleVisits}";

                if (totalDevoteesServedCount != null)
                    totalDevoteesServedCount.text = $"Total Devotees Served: {analyticsData.totalDevoteesServed}";
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error updating game progress stats: {ex.Message}");
        }
    }
    #endregion

    #region Devotee Analytics
    private void UpdateDevoteeAnalytics()
    {
        if (activeDevoteesText != null)
            activeDevoteesText.text = $"Active Devotees: {DevoteeAnalytics.GetActiveDevoteeCount()}";

        if (averageDevoteeLifetimeText != null)
        {
            float avgLifetime = DevoteeAnalytics.GetAverageLifetime();
            averageDevoteeLifetimeText.text = $"Avg Devotee Lifetime: {avgLifetime:F1}s ({(avgLifetime / 60f):F1}m)";
        }

        if (totalDevoteesProcessedText != null)
            totalDevoteesProcessedText.text = $"Total Devotees Processed: {DevoteeAnalytics.GetTotalDevoteesProcessed()}";
    }

    [Button("Reset Devotee Analytics")]
    public void ResetDevoteeAnalytics()
    {
        DevoteeAnalytics.ResetAnalytics();
        totalDevoteesServed = 0f;
        Debug.Log("Devotee analytics reset");

        // Immediately refresh to show reset values
        UpdateDevoteeAnalytics();
    }
    #endregion

    #region System Performance
    private void UpdateSystemPerformance()
    {
        if (spawnRateText != null)
        {
            float spawnRate = DevoteeAnalytics.GetSpawnRate();
            spawnRateText.text = $"Spawn Rate: {spawnRate:F2}/s ({(spawnRate * 60f):F1}/min)";
        }

        if (despawnRateText != null)
        {
            float despawnRate = DevoteeAnalytics.GetDespawnRate();
            despawnRateText.text = $"Despawn Rate: {despawnRate:F2}/s ({(despawnRate * 60f):F1}/min)";
        }

        if (ratioText != null)
        {
            float ratio = DevoteeAnalytics.GetSpawnDespawnRatio();
            string ratioStr = float.IsPositiveInfinity(ratio) ? "∞" : ratio.ToString("F2");
            ratioText.text = $"Ratio (Out/In): {ratioStr}";
        }

        if (systemStatusText != null)
        {
            string status = DevoteeAnalytics.GetRateStatus();
            Color statusColor = status switch
            {
                "EFFICIENT" => Color.green,
                "BALANCED" => Color.yellow,
                "SLOW" => new Color(1f, 0.5f, 0f), // Orange
                "CONGESTED" => Color.red,
                "DRAINING" => Color.cyan,
                _ => Color.white
            };

            systemStatusText.text = $"System Status: {status}";
            systemStatusText.color = statusColor;
        }
    }
    #endregion

    #region Public API
    public void SetUpdateInterval(float interval)
    {
        updateInterval = Mathf.Max(0.1f, interval);
        UpdateRefreshStatusDisplay();
    }

    public void ToggleAutoUpdate()
    {
        if (isUpdating)
        {
            StopStatsUpdate();
        }
        else
        {
            StartStatsUpdate();
        }
    }

    public bool IsAutoUpdating()
    {
        return isUpdating;
    }

    public float GetCurrentUpdateInterval()
    {
        return updateInterval;
    }
    #endregion
}