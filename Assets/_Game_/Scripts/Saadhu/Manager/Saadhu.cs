using System;
using DG.Tweening;
using Nukebox.Games.Ads;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Ads.Core.Tracking;
using UnityEngine;

using UnityEngine.EventSystems;
using Utils.ServiceLocator;
using Utils.Signals;

public class Saadhu : MonoBehaviour
{
    [Header("Devotee Component References: ")]
    [SerializeField] private SpriteRenderer devoteeAppearanceHolder;
    [SerializeField] private Animator animator;
    public Animator Animator => animator;

    [SerializeField] private Character character;
    public Character Character => character;

    private const string walkingAnimatorString = "isWalking";

    [Header("Point References: ")]
    [SerializeField] private Transform entryPoint;
    public Transform EntryPoint => entryPoint;

    [SerializeField] private Transform exitPoint;
    public Transform ExitPoint => exitPoint;

    private ISignalManager signalManager;

    [Header("VFX Reference: ")]
    [SerializeField] private GameObject characterDisappearVFX;
    public GameObject CharacterDisappearVFX => characterDisappearVFX;

    [SerializeField] private SaadhuWatchAdContent saadhuPopUpContent;

    [SerializeField] private GameObject glowObject;
    [SerializeField] private GameObject callToActionObject;
    [SerializeField] private GameObject flowerFront;
    [SerializeField] private GameObject flowerBack;
    [SerializeField] private GameObject butterflyFX;
	[SerializeField] private GameObject flowerFX;
	[SerializeField] private GameObject flowerPetalsFx;


	private bool hasClaimedSaadhuReward = false;
    
    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void DoOnAdAvailabilityChanged(AdAvailabilityChangedSignal data)
    {
        if (data.placementId != AdsPlacement.HomeScreen)
            return;

        HandleGlowState(data.isAvailable);
    }

    private void OnEnable()
    {
        //signalManager.AddListener<SaadhuAdWatchClaimed>(OnSaadhuWatchAdClaimed);
        AdAvailabilityTracker.OnAdAvailabilityChangedStatic += DoOnAdAvailabilityChanged;
        HandleGlowState(!hasClaimedSaadhuReward);
    }

    private void OnDisable()
    {
        //signalManager.RemoveListener<SaadhuAdWatchClaimed>(OnSaadhuWatchAdClaimed);
        AdAvailabilityTracker.OnAdAvailabilityChangedStatic -= DoOnAdAvailabilityChanged;
    }

    private void OnSaadhuWatchAdClaimed(SaadhuAdWatchClaimed signal)
    {
        hasClaimedSaadhuReward = true;

        //HandleGlowState(!hasClaimedSaadhuReward);
    }

    public void HandleGlowState(bool enableState)
    {
        var isAdAvailable = AdsManager.Instance.IsAdReady(AdsPlacement.HomeScreen);
        var shouldEnable = isAdAvailable && enableState; //&& !hasClaimedSaadhuReward;
        
        glowObject.SetActive(shouldEnable);
        callToActionObject.SetActive(shouldEnable);
    }

    public void ToggleIsWalkingAnimation(bool isWalkingState)
    {
        if (character.CharacterAnimator != null)
        {
            character.CharacterAnimator.SetBool(walkingAnimatorString, isWalkingState);
        }
    }

    public void ToggleCharacterFlipByDirection(bool isGoingTowardsTemple)
    {
        //devoteeAppearanceHolder.flipX = isGoingTowardsTemple;
    }

    public void SetTransformPoint(Transform entryPoint, Transform exitPoint)
    {
        this.entryPoint = entryPoint;
        this.exitPoint = exitPoint;
    }

    private void OnMouseDown()
    {
        if (EventSystemExtension.IsPointerOverUIObject(EventSystem.current))
            return;

        if (hasClaimedSaadhuReward)
            return;

        OpenWatchAdUISignal signal = new()
        {
            openType = OpenType.SAADHU,
            popUpContent = saadhuPopUpContent.SaadhuAdContent
        };

        signalManager.SendSignal(signal);
    }

    public void FadeSaadhu(bool isEnteringAFacility, Action onComplete = null)
    {
        character.CharacterShadow.SetActive(!isEnteringAFacility);
        flowerFront.SetActive(!isEnteringAFacility);
        flowerBack.SetActive(!isEnteringAFacility);
        flowerFX.SetActive(!isEnteringAFacility);
        butterflyFX.SetActive(!isEnteringAFacility);
		flowerPetalsFx.SetActive(!isEnteringAFacility);

        HandleGlowState(!isEnteringAFacility);

        Sequence characterFadeSequence = DOTween.Sequence();

        characterFadeSequence.Join(character.FrontSprite.DOFade(isEnteringAFacility ? 0 : 1, 0.35f)
            .SetEase(Ease.Flash));

        characterFadeSequence.Join(character.BackSprite.DOFade(isEnteringAFacility ? 0 : 1, 0.35f)
            .SetEase(Ease.Flash));

        characterFadeSequence.OnComplete(() =>
        {
            onComplete?.Invoke();
        });

        characterFadeSequence.Play();
    }

    public void DeactivateSaadhu()
    {
        this.gameObject.SetActive(false);
        this.gameObject.transform.position = entryPoint.transform.position;

        hasClaimedSaadhuReward = false;

        signalManager.SendSignal(new OnSaadhuTrailCompletedSignal());
    }
}

public class SaadhuAdWatchClaimed
{

}
