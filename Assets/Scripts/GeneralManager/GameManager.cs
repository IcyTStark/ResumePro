using Utils.ServiceLocator;
using Utils.Signals;
using UnityEngine;

using NaughtyAttributes;
using System.Collections;
using Nukebox.Games.GameSaveSystem.Data;

public class GameManager : Singleton<GameManager>
{
    [SerializeField] [ReadOnly] private double timeSpentInGame;
    public double TimeSpenInGame => timeSpentInGame;

    public const int MAX_DIVNITY_LEVEL = 20;

    private ISignalManager signalManager;

    private readonly WaitForSecondsRealtime oneSecondWait = new WaitForSecondsRealtime(2f);

    private Coroutine timerCoroutine;

    protected override void Awake()
    {
        base.Awake();
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDataLoadedSignal>(StartTimerTicking);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDataLoadedSignal>(StartTimerTicking);
    }

    private void StartTimerTicking(OnDataLoadedSignal signal)
    {
        timeSpentInGame = SaveSystemHelper.GameData.Data.timeSpentInGame;

        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
        }

        timerCoroutine = StartCoroutine(TimerCoroutine());
    }

    private IEnumerator TimerCoroutine()
    {
        while (true)
        {
            yield return oneSecondWait;
            timeSpentInGame += 2;
            Save();
        }
    }  

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
    }

    public async void Save()
    {
        SaveSystemHelper.GameData.ModifyData(d => d.timeSpentInGame = timeSpentInGame);
    }
}

public class OnDivinityLevelIncreased
{
    public int divinityLevel;
}