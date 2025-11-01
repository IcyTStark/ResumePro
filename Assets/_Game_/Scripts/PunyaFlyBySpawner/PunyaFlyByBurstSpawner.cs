using System.Collections;
using UnityEngine;
using NaughtyAttributes;
using Nukebox.Games.Aarathi;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CustomYieldInstructions;

public class PunyaFlyByBurstSpawner : AartiEffectHandler
{
    [SerializeField] private PunyaFlyByWorld punyaflyby;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private bool startOnAwake = true;
    [SerializeField] private float burstInterval = 1f;
    [SerializeField] private float particleDespawnTime = 1f;

    [SerializeField] private EconomyConfig economyConfig;

    private Coroutine burstCoroutine;

    private MantissaExponent cost;

    private void Awake()
    {
        cost = new MantissaExponent();

        PrePopulatePunyaFlyBy();
    }

    private void Start()
    {
        if (startOnAwake)
        {
            StartBursting();
        }
    }

    public override void StartEffect()
    {
        StartBursting();
    }

    public override void EndEffect()
    {
        StopBursting();
    }

    private void PrePopulatePunyaFlyBy()
    {
        // Calculate pool size with a safety buffer for timing overlaps
        // Formula: (particles per burst) * (lifetime / interval) + safety buffer
        int particlesPerBurst = spawnPoints.Length;
        float overlapRatio = particleDespawnTime / burstInterval;
        int poolSize = Mathf.CeilToInt(particlesPerBurst * overlapRatio) + particlesPerBurst;

        SimplePool.Preload(punyaflyby.gameObject, poolSize, this.transform);

        Debug.Log($"Pool initialized with {poolSize} particles for {particlesPerBurst} spawn points");
    }

    [Button]
    public void StartBursting()
    {
        if (burstCoroutine == null)
        {
            burstCoroutine = StartCoroutine(BurstCoroutine());
        }
    }

    [Button]
    public void StopBursting()
    {
        if (burstCoroutine != null)
        {
            StopCoroutine(burstCoroutine);
            burstCoroutine = null;
        }
    }

    private IEnumerator BurstCoroutine()
    {
        while (true)
        {
            BurstPunyaFlyBy();
            yield return YieldInstructionPool.WaitForSecondsPooled(burstInterval);
        }
    }

    private void BurstPunyaFlyBy()
    {
        int totalReward = economyConfig.ReturnAartiReward();
        EconomyManager.Instance?.AddCurrency(Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya, totalReward);

        int rewardPerPoint = totalReward / spawnPoints.Length;

        var cost = new MantissaExponent(rewardPerPoint, 0);

        string formattedAmount = NumberFormatter.Format(cost, NumberFormatMode.Indian);

        PunyaFlyByWorld punyaComponent;

        // Spawn one particle at each spawn point
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] != null)
            {
                GameObject spawnedParticle = SimplePool.Spawn(
                    punyaflyby.gameObject,
                    spawnPoints[i].position,
                    spawnPoints[i].rotation,
                    this.transform
                );

                // Initialize the spawned particle with random reward text and lifetime
                punyaComponent = spawnedParticle.GetComponent<PunyaFlyByWorld>();
                punyaComponent.Initialize(formattedAmount, particleDespawnTime);
            }
        }
    }

    [ContextMenu("Trigger Burst")]
    public void TriggerSingleBurst()
    {
        BurstPunyaFlyBy();
    }

    // Helper method to adjust timing at runtime
    [Button]
    public void SetBurstInterval(float newInterval)
    {
        burstInterval = newInterval;
        if (burstCoroutine != null)
        {
            StopBursting();
            StartBursting();
        }
    }
}