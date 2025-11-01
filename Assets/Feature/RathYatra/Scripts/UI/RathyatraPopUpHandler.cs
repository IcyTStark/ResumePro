using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

using NaughtyAttributes;

public class RathyatraPopUpHandler : MonoBehaviour
{
    [Header("PopUp References: ")]
    [SerializeField] private RathyatraPopUp rathyatraPopUp;
    [SerializeField] private RathyatraRewardPopUp rathyatraRewardPopUp;
    [SerializeField] private RathyatraConversionPopUp rathyatraConversionPopUp;

    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        //Signal Listeners
        signalManager.AddListener<OpenRathYatraPopUpSignal>(OpenRathYatraPopUp);
        signalManager.AddListener<OpenRathYatraRewardPopUpSignal>(OpenRathYatraRewardPopUp);
        signalManager.AddListener<OpenRathyatraConversionPopUpSignal>(OpenRathYatraCompletionPopUp);
    }

    private void OnDisable()
    {
        //Signal Listeners
        signalManager.RemoveListener<OpenRathYatraPopUpSignal>(OpenRathYatraPopUp);
        signalManager.RemoveListener<OpenRathYatraRewardPopUpSignal>(OpenRathYatraRewardPopUp);
        signalManager.RemoveListener<OpenRathyatraConversionPopUpSignal>(OpenRathYatraCompletionPopUp);

    }

    private void OpenRathYatraPopUp(OpenRathYatraPopUpSignal signal = null)
    {
        rathyatraPopUp.SetupUI();
    }

    private void OpenRathYatraRewardPopUp(OpenRathYatraRewardPopUpSignal signal = null)
    {
        rathyatraRewardPopUp.SetupUI();
    }

    private void OpenRathYatraCompletionPopUp(OpenRathyatraConversionPopUpSignal signal = null)
    {
        rathyatraConversionPopUp.SetupUI();
    }
}
