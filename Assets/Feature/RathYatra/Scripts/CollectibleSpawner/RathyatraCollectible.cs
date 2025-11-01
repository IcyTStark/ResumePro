using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.CurrencySystem.Economy;
using UnityEngine;
using Utils.Signals;
using Utils.ServiceLocator;

public class RathyatraCollectible : MonoBehaviour
{
    [Header("Readonly Variables: ")]
    [SerializeField] private RathyatraConfig rathyatraConfig;

    [SerializeField] private CollectibleSpawnPoint assingedSpawnPoint;
    public CollectibleSpawnPoint AssignedSpawnPoint
    {
        get => assingedSpawnPoint;
        set => assingedSpawnPoint = value;
    }

    [SerializeField] private CollectableAnimator collectableAnimator; 

    [SerializeField] private bool isInteractable = false;


    [Header("Sound Details: ")]
    [SerializeField] private ProximitySoundPlayer tokenCollectProximity;

    private FeedbackManager feedbackManager;
    private CollectibleSpawnPointManager collectibleSpawnPointManager;

    public bool IsInteractable
    {
        get => isInteractable;
        set
        {
            isInteractable = value;

            if(value == true && collectableAnimator != null)
            {
                collectableAnimator.PlayIdleAnimation();
            }
        }
    }

    private ISignalManager signalManager;
    private OnOfferingCollectedSignal onOfferingCollectedSignal;

    private void Awake()
    {
        Initialize();

        feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        collectibleSpawnPointManager = ServiceLocator.GetService<CollectibleSpawnPointManager>();
    }

    private void OnEnable()
    {
    }

    public void Initialize()
    {
        rathyatraConfig ??= Resources.Load<RathyatraConfig>("RathyatraConfig");

        signalManager ??= ServiceLocator.GetService<ISignalManager>();
    }

    private void OnMouseUpAsButton()
    {
        collectibleSpawnPointManager ??= ServiceLocator.GetService<CollectibleSpawnPointManager>();
        if (collectibleSpawnPointManager == null || collectibleSpawnPointManager.shouldIgnoreTap)
            return;

        if (!isInteractable)
            return;

        signalManager.SendSignal(new OnRathIntroductionSignal());

        tokenCollectProximity.StartProximitySound();
        collectableAnimator.PlayCollectionAnimation();

        EconomyManager.Instance.AddOffering(rathyatraConfig.OfferingPerToken);

        //Send the signal
        onOfferingCollectedSignal ??= new OnOfferingCollectedSignal();
        signalManager.SendSignal(onOfferingCollectedSignal);

        isInteractable = false;
        //EconomyManager.Instance.AddCurrency(Nukebox.Games.CurrencySystem.Enum.CurrencyType.offering, rathyatraConfig.OfferingPerToken);
    }

    public void DespawnCollectible()
    {
        assingedSpawnPoint.IsPointFree = true;
        assingedSpawnPoint.AssignedCollectible = null;

        SimplePool.Despawn(this.gameObject);
    }

    private void PlaySfxOneShot(string sfxname)
    {
        feedbackManager ??= ServiceLocator.GetService<FeedbackManager>();
        if (feedbackManager != null)
            feedbackManager.PlayAudioClipOneShot(sfxname);
    }
}