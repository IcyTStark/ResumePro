using UnityEngine;
using UnityEngine.UI;

using TMPro;

using Utils.Signals;
using Utils.ServiceLocator;

using NaughtyAttributes;
using Nukebox.Games.GameSaveSystem.Data;

public abstract class UpgradeMenuHUDItemBase : MonoBehaviour
{
    [Header("UI Button References: ")]
    [SerializeField] protected Button watchAdButton;
    [SerializeField] protected GameObject coolDownButton;
    [SerializeField] protected GameObject coolDownDescription;

    [Header("Text References: ")]
    [SerializeField] protected TextMeshProUGUI progressDescriptionText;
    [SerializeField] protected TextMeshProUGUI coolDownTimeText;
    [SerializeField] protected TextMeshProUGUI progressTimeText;
    [SerializeField] protected TextMeshProUGUI boosterAdWatchDescription;

    [Header("Slider References: ")]
    [SerializeField] protected Slider progressSlider;

    //Cache References
    [Header("Read only variables: ")]
    [SerializeField] [ReadOnly] protected TempleBoosterManager templeBoosterManager;

    [SerializeField] [ReadOnly] protected float totalTime;
    [SerializeField] [ReadOnly] protected float remainingTime;

    protected ISignalManager signalManager;

    [SerializeField] protected GameObject disableObject;
    [SerializeField] protected TextMeshProUGUI disableBoosterUnlockText;

    protected int playerDivinityLevel;

    private void Awake()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        AddButtonListener();
    }

    private void Update()
    {
        if (gameObject.activeInHierarchy)
        {
            UpdateUIBasedOnState();
        }
    }

    protected virtual void AddButtonListener()
    {
        watchAdButton.onClick.AddListener(SetActionOnButtonClick);
    }

    protected abstract void SetActionOnButtonClick();

    protected abstract void UpdateUIBasedOnState();

    protected abstract void UpdateProgressTimerAndSlider();

    protected abstract void UpdateCoolDownTimer();

    public virtual void Initialize(OnBoosterStateChanged signal = null)
    {
        templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();

        var divinitySaveData = SaveSystemHelper.GameData.Data;
        playerDivinityLevel = divinitySaveData.divinityLevel;
    }
}