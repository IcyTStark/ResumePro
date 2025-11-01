using Nukebox.Games.UI;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

using NaughtyAttributes;
using UnityEngine.UI;
using TMPro;
using Nukebox.Games;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Input;
using Nukebox.Games.StaticCoroutineScheduler;

public class RathyatraRewardPopUp : MonoBehaviour, IAndroidBackButtonReceiver
{
    [Header("EventEnd PopUp Reference: ")]
    [SerializeField] private TextMeshProUGUI rewardText;

    [Header("Button References: ")]
    [SerializeField] private Button closeButton;

    [Header("Read only Variables: ")]
    [ReadOnly][SerializeField] private RathyatraConfig rathyatraConfig;

    private ISignalManager signalManager;
    private Coroutine interactionRoutine;
    private void Awake()
    {
        
    }

    #region Listeners And Management
    private void OnEnable()
    {
        //Button Listeners
        closeButton.onClick.AddListener(CloseUI);

        BackButtonDispatcher.Instance?.AddReceiver(this);

        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal<HideHandTap>(null);
        StopInteractionCorutine();
        interactionRoutine = StaticCoroutineScheduler.Schedule(() => GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false), 0.5f);
        PlayerPrefs.SetInt("rath_reward_screen_shown", 1);
    }

    private void StopInteractionCorutine()
    {
        if (interactionRoutine != null)
            StaticCoroutineScheduler.Stop(interactionRoutine);
    }

    private void OnDisable()
    {
        //Button Listeners
        closeButton.onClick.RemoveListener(CloseUI);

        if (BackButtonDispatcher.Instance)
        {
            BackButtonDispatcher.Instance.RemoveReceiver(this);
        }
        StopInteractionCorutine();
    }
    #endregion

    private void Initialize()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        rathyatraConfig ??= Resources.Load<RathyatraConfig>("RathyatraConfig");
    }

    public void SetupUI()
    {
        Initialize();

        //Assign reward text
        int reward = rathyatraConfig.ReturnRewardValue((int)rathyatraConfig.EventTargetValue);

        string amount = NumberFormatter.Format(reward, NumberFormatMode.Indian);

        rewardText.text = $"{amount}";

        gameObject.SetActive(true);
    }

    #region UI Closure
    /// <summary>
    /// Close the UI.
    /// </summary>
    private void CloseUI()
    {
        GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);
        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal(new ShowTrailEvent
        {
            callback = () =>
            {
                int reward = rathyatraConfig.ReturnRewardValue((int)rathyatraConfig.EventTargetValue);
                EconomyManager.Instance.AddCurrency(Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya, reward);

                //Open the popup again
                signalManager.SendSignal(new OpenRathYatraPopUpSignal());
                signalManager.SendSignal(new OnOfferingCollectedSignal());
            }
        });

        gameObject.SetActive(false);
    }

    public void OnBackKeyPressed()
    {
        CloseUI();
    }
    #endregion

    private void OnDestroy()
    {
        
    }
}