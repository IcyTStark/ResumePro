using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System;
using UnityEngine.EventSystems;
using Utils.Signals;
using Utils.ServiceLocator;
using NaughtyAttributes;
using Random = UnityEngine.Random;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.GameSaveSystem.Data;

enum PublicBoardState
{
    PREPARING,
    DISPLAYING_NOTICE,
    COOLDOWN
}

public class PublicBoardManager : MonoBehaviour
{
    [SerializeField] private PublicBoardWatchAdContent publicBoardAdContent;
    [SerializeField] private PublicBoardTimingConfig boardConfig;
    [SerializeField] [ReadOnly] private PublicBoardState currentBoardStatus;
    [SerializeField] private WatchAdPopUpContent currentPopUpContent;
    [SerializeField] private GameData gameData;

    [Header("Component References: ")]
    [SerializeField] private BoxCollider2D touchCollider;
    [SerializeField] private GameObject publicBoardSprite;

    [SerializeField] private SpriteRenderer alertIcon;

    float remainingTime = 0;

    private ISignalManager signalManager;
    private Coroutine displayNoticesCoroutine;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        gameData = SaveSystemHelper.GameData.Data;
    }

    private void SetPublicBoardState(PublicBoardState publicBoardState)
    {
        currentBoardStatus = publicBoardState;
        Debug.Log($"Public Board State changed to: {publicBoardState}");
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(CheckIfPublicBoardCanBeDisplayed);
        signalManager.AddListener<OnPublicBoardAdClaimed>(OnPublicBoardClaimed);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDivinityLevelIncreased>(CheckIfPublicBoardCanBeDisplayed);
        signalManager.RemoveListener<OnPublicBoardAdClaimed>(OnPublicBoardClaimed);
    }

    private void Start()
    {
        CheckIfPublicBoardCanBeDisplayed();
    }

    private void CheckIfPublicBoardCanBeDisplayed(OnDivinityLevelIncreased signal = null)
    {
        bool canShowPublicBoard = gameData.divinityLevel >= boardConfig.UnlockLevel;

        HandlePublicBoardActiveState(canShowPublicBoard);

        if(canShowPublicBoard)
        {
            DisplayPublicBoard();
        }
    }

    private void HandlePublicBoardActiveState(bool inActiveState)
    {
        touchCollider.enabled = inActiveState;
        publicBoardSprite.SetActive(inActiveState);
    }

    private void DisplayPublicBoard()
    {
        if (displayNoticesCoroutine != null)
        {
            StopCoroutine(displayNoticesCoroutine);
        }

        displayNoticesCoroutine = StartCoroutine(StartDisplayingNotices());
    }

    private void SetAlertIconStatus()
    {
        if (alertIcon != null)
        {
            alertIcon.gameObject.SetActive(currentBoardStatus == PublicBoardState.DISPLAYING_NOTICE);
        }
    }

    private IEnumerator StartDisplayingNotices()
    {
        if (publicBoardAdContent == null ||
            publicBoardAdContent.PublicBoardAdContent == null ||
            publicBoardAdContent.PublicBoardAdContent.Count == 0)
        {
            Debug.LogWarning("No public board ad content available.");
            yield break;
        }

        //SetPublicBoardState(PublicBoardState.PREPARING);
        //SetAlertIconStatus();
        //yield return YieldInstructionPool.WaitForSecondsPooled(boardConfig.DelayedStartTime);

        List<WatchAdPopUpContent> availableMessages = new List<WatchAdPopUpContent>(publicBoardAdContent.PublicBoardAdContent);

        while (true)
        {
            SetPublicBoardState(PublicBoardState.DISPLAYING_NOTICE);
            SetAlertIconStatus();
            if (availableMessages.Count == 0)
            {
                availableMessages = new List<WatchAdPopUpContent>(publicBoardAdContent.PublicBoardAdContent);
            }

            remainingTime = 0;

            int randomIndex = Random.Range(0, availableMessages.Count);
            currentPopUpContent = availableMessages[randomIndex];
            availableMessages.RemoveAt(randomIndex);

            remainingTime = currentPopUpContent.TimeInSeconds;
            while (remainingTime > 0)
            {
                remainingTime -= Time.deltaTime;
                yield return null;
            }

            //SetPublicBoardState(PublicBoardState.COOLDOWN);
            remainingTime = 0;
            //SetAlertIconStatus();
            //yield return YieldInstructionPool.WaitForSecondsPooled(boardConfig.CoolDownTime);
        }
    }

    private void OnPublicBoardClaimed(OnPublicBoardAdClaimed signal)
    {
        remainingTime = 0;
    }

    #region OnClick Functionality
    void OnMouseDown()
    {
        if (EventSystemExtension.IsPointerOverUIObject(EventSystem.current))
            return;

        if (currentBoardStatus == PublicBoardState.DISPLAYING_NOTICE)
        {
            OpenWatchAdUISignal signal = new OpenWatchAdUISignal()
            {
                openType = OpenType.PUBLIC_BOARD,
                popUpContent = currentPopUpContent
            };
            signalManager.SendSignal(signal);
        }
    }
    #endregion
}

public class OnPublicBoardAdClaimed
{

}