using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

using NaughtyAttributes;
using Nukebox.Games.Localization.Mono;
using UnityEngine.UI;
using Nukebox.Games.UI;
using Nukebox.Games.Mission.Manager;

public class RathyatraConversionPopUp : MonoBehaviour, IAndroidBackButtonReceiver
{
    [Header("Button References: ")]
    [SerializeField] private Button continueButton;

    private void Awake()
    {
        
    }

    private void OnEnable()
    {
        BackButtonDispatcher.Instance?.AddReceiver(this);

        //Button Listeners
        continueButton.onClick.AddListener(CloseUI);


        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal<HideHandTap>(null);
    }

    private void OnDisable()
    {
        if (BackButtonDispatcher.Instance)
        {
            BackButtonDispatcher.Instance.RemoveReceiver(this);
        }

        //Button Listeners
        continueButton.onClick.RemoveListener(CloseUI);
    }

    public void SetupUI()
    {
        gameObject.SetActive(true);
    }

    private void CloseUI()
    {
        gameObject.SetActive(false);
    }

    public void OnBackKeyPressed()
    {
        CloseUI();
    }

    private void OnDestroy()
    {
        
    }
}

public class OpenRathyatraConversionPopUpSignal
{

}