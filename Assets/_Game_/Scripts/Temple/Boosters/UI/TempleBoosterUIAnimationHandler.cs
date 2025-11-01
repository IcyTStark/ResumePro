using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Utils.Signals;
using Utils.ServiceLocator;

public class TempleBoosterUIAnimationHandler : MonoBehaviour
{
    [SerializeField] private BoosterPopInObject boosterPopIn;

    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();    
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnBoosterAdWatchCompletedSignal>(PlayAnimationAndActivateBooster);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnBoosterAdWatchCompletedSignal>(PlayAnimationAndActivateBooster);
    }

    private void PlayAnimationAndActivateBooster(OnBoosterAdWatchCompletedSignal signal)
    {
        if (signal != null && boosterPopIn != null)
        {
            var boosterPopInObject = Instantiate(boosterPopIn, this.transform);
            boosterPopInObject.Initialize(signal.booster);
        }
    }
}

public class OnBoosterAdWatchCompletedSignal
{
    public IBooster booster;
}