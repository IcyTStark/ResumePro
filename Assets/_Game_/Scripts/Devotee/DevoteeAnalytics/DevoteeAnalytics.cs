using UnityEngine;

public static class DevoteeAnalytics
{
    // Circular buffer for lifetime tracking
    private static float[] lifetimeBuffer = new float[100];
    private static int bufferIndex = 0;
    private static int sampleCount = 0;
    private static float runningSum = 0f;
    private static int activeDevoteeCount = 0;

    // Rate tracking - use circular buffers for timestamps
    private static float[] spawnTimestamps = new float[60]; // Track last 60 spawns
    private static float[] despawnTimestamps = new float[60]; // Track last 60 despawns
    private static int spawnIndex = 0;
    private static int despawnIndex = 0;
    private static int spawnCount = 0;
    private static int despawnCount = 0;

    private static readonly float rateTimeWindow = 60f; // Calculate rate over last 60 seconds

    public static void RecordDevoteeSpawn()
    {
        activeDevoteeCount++;

        // Record spawn timestamp
        spawnTimestamps[spawnIndex] = Time.time;
        spawnIndex = (spawnIndex + 1) % spawnTimestamps.Length;
        if (spawnCount < spawnTimestamps.Length) spawnCount++;
    }

    public static void RecordDevoteeRelease(float lifetime)
    {
        activeDevoteeCount = Mathf.Max(0, activeDevoteeCount - 1);

        // Record despawn timestamp
        despawnTimestamps[despawnIndex] = Time.time;
        despawnIndex = (despawnIndex + 1) % despawnTimestamps.Length;
        if (despawnCount < despawnTimestamps.Length) despawnCount++;

        // Record lifetime (existing code)
        if (sampleCount == lifetimeBuffer.Length)
        {
            runningSum -= lifetimeBuffer[bufferIndex];
        }
        else
        {
            sampleCount++;
        }

        lifetimeBuffer[bufferIndex] = lifetime;
        runningSum += lifetime;
        bufferIndex = (bufferIndex + 1) % lifetimeBuffer.Length;
    }

    public static float GetSpawnRate()
    {
        if (spawnCount == 0) return 0f;

        float currentTime = Time.time;
        int validSpawns = 0;

        // Count spawns within the time window
        for (int i = 0; i < spawnCount; i++)
        {
            int index = (spawnIndex - 1 - i + spawnTimestamps.Length) % spawnTimestamps.Length;
            if (currentTime - spawnTimestamps[index] <= rateTimeWindow)
            {
                validSpawns++;
            }
            else
            {
                break; // Timestamps are in order, so we can break early
            }
        }

        return validSpawns / rateTimeWindow; // Spawns per second
    }

    public static float GetDespawnRate()
    {
        if (despawnCount == 0) return 0f;

        float currentTime = Time.time;
        int validDespawns = 0;

        // Count despawns within the time window
        for (int i = 0; i < despawnCount; i++)
        {
            int index = (despawnIndex - 1 - i + despawnTimestamps.Length) % despawnTimestamps.Length;
            if (currentTime - despawnTimestamps[index] <= rateTimeWindow)
            {
                validDespawns++;
            }
            else
            {
                break; // Timestamps are in order, so we can break early
            }
        }

        return validDespawns / rateTimeWindow; // Despawns per second
    }

    public static float GetSpawnDespawnRatio()
    {
        float spawnRate = GetSpawnRate();
        float despawnRate = GetDespawnRate();

        if (spawnRate == 0f && despawnRate == 0f) return 1f; // No activity = balanced
        if (spawnRate == 0f) return float.PositiveInfinity; // Only despawning
        if (despawnRate == 0f) return 0f; // Only spawning

        return despawnRate / spawnRate; // Ratio of despawn/spawn
    }

    public static string GetRateStatus()
    {
        float ratio = GetSpawnDespawnRatio();

        if (float.IsPositiveInfinity(ratio)) return "DRAINING";
        if (ratio > 1.1f) return "EFFICIENT"; // Despawning faster than spawning
        if (ratio >= 0.9f && ratio <= 1.1f) return "BALANCED"; // Roughly equal
        if (ratio > 0.5f) return "SLOW"; // Spawning faster, but manageable
        return "CONGESTED"; // Spawning much faster than despawning
    }

    public static int GetActiveDevoteeCount()
    {
        if (Time.frameCount % 60 == 0) // Check every ~1 second
        {
            var actualCount = Object.FindObjectsByType<Devotee>(FindObjectsSortMode.None).Length;
            if (Mathf.Abs(actualCount - activeDevoteeCount) > 5)
            {
                activeDevoteeCount = actualCount;
            }
        }
        return activeDevoteeCount;
    }

    public static float GetAverageLifetime()
    {
        if (sampleCount == 0) return 0f;
        return runningSum / sampleCount;
    }

    public static int GetTotalDevoteesProcessed()
    {
        return sampleCount >= lifetimeBuffer.Length ?
            bufferIndex + lifetimeBuffer.Length : sampleCount;
    }

    public static void ResetAnalytics()
    {
        // Reset lifetime tracking
        bufferIndex = 0;
        sampleCount = 0;
        runningSum = 0f;
        activeDevoteeCount = 0;

        // Reset rate tracking
        spawnIndex = 0;
        despawnIndex = 0;
        spawnCount = 0;
        despawnCount = 0;

        // Clear buffers
        for (int i = 0; i < lifetimeBuffer.Length; i++)
        {
            lifetimeBuffer[i] = 0f;
        }
        for (int i = 0; i < spawnTimestamps.Length; i++)
        {
            spawnTimestamps[i] = 0f;
            despawnTimestamps[i] = 0f;
        }
    }
}