using UnityEngine;
using Utils.Signals;
using Utils.ServiceLocator;
using UnityEngine.Pool;
using System;

using DG.Tweening;
using UnityEngine.TextCore.Text;

public class Devotee : MonoBehaviour
{
    [Header("Devotee Data Holder: ")]
    [SerializeField] private DevoteeData devoteeData;
    public DevoteeData DevoteeData => devoteeData;

    [Header("Devotee Component References: ")]
    [SerializeField] private Character character;
    public Character Character => character;

    private Transform spawnPoint;
    public Transform SpawnPoint => spawnPoint;

    private Transform exitPoint;
    public Transform ExitPoint => exitPoint;

    [Header("Cached References: ")]
    [SerializeField] private DevoteeStateManager devoteeStateManager;

    [Header("Object Pool References: ")]
    private IObjectPool<Devotee> objectPool;

    public IObjectPool<Devotee> ObjectPool { set => objectPool = value; }

    private ISignalManager signalManager;

    private GameObject currentCharacter;

    private const string walkingAnimatorString = "isWalking";

    [Header("VFX Reference: ")]
    [SerializeField] private GameObject characterDisappearVFX;
    public GameObject CharacterDisappearVFX => characterDisappearVFX;

    private float spawnTime;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDevoteeMovementStateChangedSignal>(UpdateDevoteeStates);
    }

    private void OnDisable()
    {
        signalManager.AddListener<OnDevoteeMovementStateChangedSignal>(UpdateDevoteeStates);
    }

    #region Update Movement State
    private void UpdateDevoteeStates(OnDevoteeMovementStateChangedSignal onDevoteeMovementStateChangedSignal)
    {
        if (onDevoteeMovementStateChangedSignal.InstanceID != devoteeData.devoteeID)
            return;

        devoteeData.devoteeMovementState = ReturnEnumBasedOnState(onDevoteeMovementStateChangedSignal.CurrentState);
    }

    private DevoteeMovementState ReturnEnumBasedOnState(IState state)
    {
        return state switch
        {
            SpawnState => DevoteeMovementState.SPAWN,
            WalkState => DevoteeMovementState.WALKING,
            ProcessingState => DevoteeMovementState.PROCESSING,
            WaitingState => DevoteeMovementState.WAITING,
            _ => throw new ArgumentException("Unknown state type", nameof(state))
        };
    }
    #endregion

    public void Initialize(DevoteeData devoteeData)
    {
        this.devoteeData = devoteeData;

        spawnPoint = this.devoteeData.devoteeSpawnPoint;

        exitPoint = this.devoteeData.devoteeExitPoint;

        spawnTime = Time.time;
        DevoteeAnalytics.RecordDevoteeSpawn();

        UpdateAppearance();

        UpdateCharacterSpeed();

        devoteeStateManager.Initialize();
    }

    private void UpdateAppearance()
    {
        currentCharacter = currentCharacter != null ? currentCharacter : Instantiate(devoteeData.devoteeAppearance, this.transform);
        character = character != null ? character : currentCharacter.GetComponent<Character>();
    }

    private void UpdateCharacterSpeed()
    {
        OnDevoteeInitializedSignal signal = new OnDevoteeInitializedSignal
        {
            InstanceID = devoteeData.devoteeID,
            SpeedValue = devoteeData.movementSpeed
        };

        signalManager.SendSignal(signal);
    }

    public void ToggleIsWalkingAnimation(bool isWalkingState)
    {
        if(character.CharacterAnimator != null)
        {
            character.CharacterAnimator.SetBool(walkingAnimatorString, isWalkingState);
        }
    }

    public void ToggleCharacterFlipByDirection(bool isGoingTowardsTemple)
    {
        //devoteeAppearanceHolder.flipX = isGoingTowardsTemple;
    }

    public void FadeDevotee(bool isEnteringAFacility, Action onComplete = null)
    {
        character.CharacterShadow.SetActive(!isEnteringAFacility);

        Sequence characterFadeSequence = DOTween.Sequence();

        characterFadeSequence.Join(character.FrontSprite.DOFade(isEnteringAFacility ? 0 : 1, 0.35f)
            .SetEase(Ease.Flash));

        characterFadeSequence.Join(character.BackSprite.DOFade(isEnteringAFacility ? 0 : 1, 0.35f)
            .SetEase(Ease.Flash));

        characterFadeSequence.OnComplete(() =>
        {
            if(!isEnteringAFacility)
                PlayOmAnimation();

            onComplete?.Invoke();
        });

        characterFadeSequence.Play();
    }

    public void PlayOmAnimation()
    {
        character.CharacterAnimator.SetTrigger("Om");
    }

    public void ReleaseDevotee()
    {
        float lifetime = Time.time - spawnTime;
        DevoteeAnalytics.RecordDevoteeRelease(lifetime);

        objectPool.Release(this);

        //Destroy(currentCharacter);
    }
}
