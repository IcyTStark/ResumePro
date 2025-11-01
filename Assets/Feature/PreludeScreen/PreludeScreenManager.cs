using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using NaughtyAttributes;

using DG.Tweening;
using TMPro;
using Nukebox.Games.Localization.Mono;
using System;
using Nukebox.Games.Prelude;
using UnityEngine.SceneManagement;
using Nukebox.Games.GameSaveSystem.Data;

public class PreludeScreenManager : MonoBehaviour
{
    [SerializeField] private PreludeDataSO preludeDataSO;
    [SerializeField] private PreludePageViewer preludePage;
    [SerializeField] private Transform pageContainer;

    [SerializeField] private List<RectTransform> preludePages;
    [SerializeField] private GameObject preludeEndBtn;

    [Header("Page Controllers")]
    [SerializeField] private int startingPage = 2;

    [SerializeField] private RectTransform parentRectTransform;

    [Header("UI Elements")]
    [SerializeField] private Slider progressSlider;
    [SerializeField] private float sliderAnimationDuration = 0.3f;
    [SerializeField] private Ease sliderAnimationEase = Ease.OutQuad;

    [ReadOnly][SerializeField] private int previousPageNumber = 0;
    [ReadOnly][SerializeField] private bool initializePage = false;
    [ReadOnly][SerializeField] private int currentActivePage = 0;
    [ReadOnly][SerializeField] private float screenWidth = 0;

    [SerializeField] private bool isSwipingVertical = false;
    [SerializeField] private Vector2 touchStartPos;
    [SerializeField] private float touchStartTime;

    // Mouse input tracking variables
    [SerializeField] private Vector2 mouseStartPos;
    [SerializeField] private float mouseStartTime;
    [SerializeField] private bool isMouseDragging = false;

    [Header("Flick Controllers")]
    [SerializeField] private float maxFlickTime = 0.5f;
    [SerializeField] private float flickThreshold = 100f;

    [Header("Swipe Controllers")]
    [SerializeField] private float swipeThreshold = 50;

    [Header("Tap Controllers")]
    [SerializeField] private float maxTapTime = 0.3f;
    [SerializeField] private float tapThreshold = 30f;

    [Header("Auto-Advance Controllers")]
    [SerializeField] private bool enableAutoAdvance = true;
    [SerializeField] private float autoAdvanceTime = 5f;
    [SerializeField] private bool loopAtEnd = true;
    [ReadOnly][SerializeField] private float autoAdvanceTimer = 0f;
    [ReadOnly][SerializeField] private bool isPlayerInteracting = false;
    [ReadOnly][SerializeField] private bool isSlideshowCompleted = false;

    [Header("Timer-Based Progress")]
    [SerializeField] private bool enableTimerBasedProgress = true;
    [ReadOnly][SerializeField] private float currentPageBaseProgress = 0f;
    [ReadOnly][SerializeField] private float nextPageBaseProgress = 0f;

    [SerializeField] private float pageMoveXTweenDuration = 0.1f;
    [SerializeField] private Ease pageMoveXEase = Ease.Linear;

    [SerializeField] private bool proceedingToScene = false;

    private void Awake()
    {
        InitializePages();
    }

    public void Start()
    {
        InitializeMenuAndSetDefaultValues();
    }

    private void InitializePages()
    {
        preludePages ??= new List<RectTransform>();
        preludePages.Clear();
        var preludeData = preludeDataSO.GetPreludeData();
        foreach (var item in preludeData)
        {
            var pageinfo = Instantiate(preludePage, pageContainer);
            pageinfo.InitializeData(item);
            preludePages.Add(pageinfo.transform as RectTransform);
        }
    }

    public void InitializeMenuAndSetDefaultValues()
    {
        currentActivePage = startingPage;

        screenWidth = parentRectTransform.rect.width;

        for (int i = 0; i < preludePages.Count; i++)
        {
            preludePages[i].sizeDelta = new Vector2(parentRectTransform.rect.width, parentRectTransform.rect.height);
        }

        // Initialize auto-advance timer and reset completion flag
        ResetAutoAdvanceTimer();

        // Initialize slider
        UpdateProgressSlider();
        CalculatePageProgressValues();
    }

    void Update()
    {
        if (proceedingToScene)
            return;

        // Handle auto-advance when enabled, player is not interacting, and slideshow is not completed
        if (enableAutoAdvance && !isPlayerInteracting && !isSlideshowCompleted)
        {
            autoAdvanceTimer += Time.deltaTime;

            // Update timer-based progress slider
            if (enableTimerBasedProgress)
            {
                UpdateTimerBasedProgressSlider();
            }

            if (autoAdvanceTimer >= autoAdvanceTime)
            {
                // Check if we're on the last page and not looping
                if (currentActivePage >= preludePages.Count - 1 && !loopAtEnd)
                {
                    // Mark slideshow as completed and ensure slider stays at 1.0
                    isSlideshowCompleted = true;
                    if (progressSlider != null)
                    {
                        progressSlider.value = 1.0f;
                    }
                }
                else
                {
                    // Normal auto-advance
                    HandleAutoAdvance();
                    ResetAutoAdvanceTimer();
                }
            }
        }

        // Handle touch input
        

#if UNITY_EDITOR
        // Handle mouse input
        HandleMouseInput();
#elif UNITY_ANDROID || UNITY_IOS
        HandleTouchInput();
#else
        HandleMouseInput();
#endif
    
    }

    void HandleTouchInput()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    HandleInputBegan(touch.position);
                    break;

                case TouchPhase.Moved:
                    HandleInputMoved(touch.deltaPosition);
                    break;

                case TouchPhase.Ended:
                    HandleInputEnded(touch.position);
                    break;
            }
        }
    }

    void HandleMouseInput()
    {
        // Mouse button down
        if (Input.GetMouseButtonDown(0))
        {
            HandleInputBegan(Input.mousePosition);
            isMouseDragging = true;
        }

        // Mouse drag
        if (Input.GetMouseButton(0) && isMouseDragging)
        {
            Vector2 currentMousePos = Input.mousePosition;
            Vector2 frameDelta = currentMousePos - mouseStartPos;
            mouseStartPos = currentMousePos;

            HandleInputMoved(frameDelta);
        }

        // Mouse button up
        if (Input.GetMouseButtonUp(0) && isMouseDragging)
        {
            HandleInputEnded(Input.mousePosition);
            isMouseDragging = false;
        }
    }

    void HandleInputBegan(Vector2 inputPosition)
    {
        // Player started interacting - reset completion if needed
        isPlayerInteracting = true;
        if (isSlideshowCompleted)
        {
            isSlideshowCompleted = false;
        }
        ResetAutoAdvanceTimer();

        if (isSwipingVertical)
        {
            return;
        }

        touchStartPos = inputPosition;
        mouseStartPos = inputPosition;
        touchStartTime = Time.time;
        mouseStartTime = Time.time;
    }

    //void HandleInputMoved(Vector2 deltaPosition)
    //{
    //    if (isSwipingVertical)
    //    {
    //        return;
    //    }

    //    float displacedDistanceX = deltaPosition.x;
    //    float displacedDistanceY = deltaPosition.y;

    //    if (Mathf.Abs(displacedDistanceY) < Mathf.Abs(displacedDistanceX))
    //    {
    //        parentRectTransform.anchoredPosition = new Vector2(parentRectTransform.anchoredPosition.x + displacedDistanceX, parentRectTransform.anchoredPosition.y);

    //        // Update slider during swipe for real-time feedback
    //        UpdateSliderDuringSwipe();
    //    }
    //    else
    //    {
    //        //isSwipingVertical = true;
    //    }
    //}

    void HandleInputMoved(Vector2 deltaPosition)
    {
        if (isSwipingVertical)
        {
            return;
        }

        float displacedDistanceX = deltaPosition.x;
        float displacedDistanceY = deltaPosition.y;

        if (Mathf.Abs(displacedDistanceY) < Mathf.Abs(displacedDistanceX))
        {
            // Calculate the new potential position
            float newPositionX = parentRectTransform.anchoredPosition.x + displacedDistanceX;

            // Define boundaries
            float firstPagePosition = 0f; // First page (index 0) is at x = 0
            float lastPagePosition = -(screenWidth * (preludePages.Count - 1)); // Last page position

            // Clamp the new position within boundaries
            newPositionX = Mathf.Clamp(newPositionX, lastPagePosition, firstPagePosition);

            // Only update position if it's different from current position
            if (newPositionX != parentRectTransform.anchoredPosition.x)
            {
                parentRectTransform.anchoredPosition = new Vector2(newPositionX, parentRectTransform.anchoredPosition.y);

                // Update slider during swipe for real-time feedback
                UpdateSliderDuringSwipe();
            }
        }
        else
        {
            //isSwipingVertical = true;
        }
    }

    void HandleInputEnded(Vector2 inputPosition)
    {
        // Player finished interacting
        isPlayerInteracting = false;
        ResetAutoAdvanceTimer();

        isSwipingVertical = false;

        float inputDuration = Time.time - touchStartTime;
        float inputDistance = (inputPosition - touchStartPos).magnitude;

        // Check if the input is a simple tap/click
        if (inputDuration < maxTapTime && inputDistance < tapThreshold)
        {
            HandleTapNavigation(inputPosition);
        }
        // Check if the input meets the flick criteria
        else if (inputDuration < maxFlickTime && inputDistance > flickThreshold)
        {
            // Calculate flick direction and speed
            Vector2 flickDirection = (inputPosition - touchStartPos).normalized;

            // Call a method to handle the flick
            if (Mathf.Abs(flickDirection.x) > Mathf.Abs(flickDirection.y))
            {
                HandlePageMovement(flickDirection);
            }
        }
        else
        {
            //Handle Swipe
            if (inputDistance >= swipeThreshold)
            {
                float currentPositionX = parentRectTransform.anchoredPosition.x;

                int closestPageIndex = Mathf.RoundToInt(currentPositionX / screenWidth);

                closestPageIndex = Mathf.Clamp(closestPageIndex, -4, 0);

                HandleNavigationClick(Mathf.Abs(closestPageIndex));
            }
        }

        if (parentRectTransform.rect.x != -(screenWidth * previousPageNumber))
        {
            parentRectTransform.DOAnchorPos(new Vector2(-(screenWidth * previousPageNumber), parentRectTransform.anchoredPosition.y), pageMoveXTweenDuration).SetEase(pageMoveXEase);
        }
    }

    void HandleTapNavigation(Vector2 tapPosition)
    {
        // Get screen center X position
        float screenCenterX = Screen.width * 0.5f;

        // Determine if tap is on left or right side of screen
        if (tapPosition.x < screenCenterX)
        {
            // Tap on left side - go to previous page
            int previousPage = currentActivePage - 1;
            previousPage = Mathf.Clamp(previousPage, 0, preludePages.Count - 1);
            HandleNavigationClick(previousPage);
        }
        else
        {
            // Tap on right side - go to next page
            int nextPage = currentActivePage + 1;
            nextPage = Mathf.Clamp(nextPage, 0, preludePages.Count - 1);
            HandleNavigationClick(nextPage);
        }
    }

    void HandlePageMovement(Vector2 direction)
    {
        float horizontalDirection = direction.x;

        // Calculate the potential new value for currentActivePage
        int potentialPage = horizontalDirection > 0 ? currentActivePage - 1 : currentActivePage + 1;

        // Clamp the potentialPage value within the valid range
        potentialPage = Mathf.Clamp(potentialPage, 0, preludePages.Count - 1);

        if (currentActivePage >= 0 && currentActivePage < preludePages.Count)
        {
            HandleNavigationClick(potentialPage);
        }
    }

    public void HandleNavigationClick(int newScreenNumber)
    {
        preludeEndBtn.SetActive(newScreenNumber >= preludePages.Count - 1);

        if (newScreenNumber != previousPageNumber)
        {
            currentActivePage = newScreenNumber;

            parentRectTransform.DOAnchorPos(new Vector2(-(screenWidth * newScreenNumber), parentRectTransform.anchoredPosition.y), pageMoveXTweenDuration).SetEase(pageMoveXEase);

            previousPageNumber = newScreenNumber;
            UpdateProgressSlider();
            CalculatePageProgressValues();
        }
        else
        {
            if (parentRectTransform.rect.x != -(screenWidth * previousPageNumber))
            {
                parentRectTransform.DOAnchorPos(new Vector2(-(screenWidth * previousPageNumber), parentRectTransform.anchoredPosition.y), pageMoveXTweenDuration).SetEase(pageMoveXEase);
            }
        }
    }

    void ResetAutoAdvanceTimer()
    {
        autoAdvanceTimer = 0f;
        // Don't reset completion flag here - let it be handled by user interaction
    }

    void HandleAutoAdvance()
    {
        int nextPage = currentActivePage + 1;

        // Check if we've reached the end
        if (nextPage >= preludePages.Count)
        {
            if (loopAtEnd)
            {
                // Loop back to the first page
                nextPage = 0;
            }
            else
            {
                // Stop auto-advance at the last page
                return;
            }
        }

        HandleNavigationClick(nextPage);
    }

    // Public methods to control auto-advance from external scripts
    public void EnableAutoAdvance(bool enable)
    {
        enableAutoAdvance = enable;
        if (enable)
        {
            ResetAutoAdvanceTimer();
            isSlideshowCompleted = false;
        }
    }

    public void SetAutoAdvanceTime(float time)
    {
        autoAdvanceTime = Mathf.Max(0.1f, time); // Minimum 0.1 seconds
        ResetAutoAdvanceTimer();
    }

    public void SetLoopAtEnd(bool loop)
    {
        loopAtEnd = loop;
        // Reset completion if we enable looping
        if (loop)
        {
            isSlideshowCompleted = false;
        }
    }

    // Check if slideshow has completed (reached end and timer finished)
    public bool IsSlideshowCompleted()
    {
        return isSlideshowCompleted;
    }

    // Restart slideshow from beginning
    public void RestartSlideshow()
    {
        isSlideshowCompleted = false;
        HandleNavigationClick(0);
        ResetAutoAdvanceTimer();
    }

    void CalculatePageProgressValues()
    {
        if (preludePages.Count == 0)
            return;

        // Calculate current page base progress (starts from 0)
        currentPageBaseProgress = (float)currentActivePage / preludePages.Count;

        // Calculate next page base progress
        if (currentActivePage >= preludePages.Count - 1)
        {
            // We're on the last page - next progress is 1.0 (100%)
            nextPageBaseProgress = 1.0f;
        }
        else
        {
            // Normal case: next page progress
            nextPageBaseProgress = (float)(currentActivePage + 1) / preludePages.Count;
        }
    }

    void UpdateTimerBasedProgressSlider()
    {
        if (progressSlider == null || preludePages.Count == 0)
            return;

        // Don't update if slideshow is completed
        if (isSlideshowCompleted)
        {
            progressSlider.value = 1.0f;
            return;
        }

        // Calculate timer progress (0 to 1)
        float timerProgress = Mathf.Clamp01(autoAdvanceTimer / autoAdvanceTime);

        // Interpolate between current and next page progress
        float interpolatedValue = Mathf.Lerp(currentPageBaseProgress, nextPageBaseProgress, timerProgress);
        progressSlider.value = Mathf.Clamp01(interpolatedValue);
    }

    void UpdateProgressSlider()
    {
        if (progressSlider == null || preludePages.Count == 0)
            return;

        // If slideshow is completed, keep at 1.0
        if (isSlideshowCompleted)
        {
            progressSlider.value = 1.0f;
            return;
        }

        // Only animate slider if timer-based progress is disabled or player is interacting
        if (!enableTimerBasedProgress || isPlayerInteracting)
        {
            // Calculate slider value based on current page (starts from 0)
            float targetValue = (float)currentActivePage / preludePages.Count;

            // Clamp to ensure value is between 0 and 1
            targetValue = Mathf.Clamp01(targetValue);

            // Animate slider to new value
            progressSlider.DOValue(targetValue, sliderAnimationDuration).SetEase(sliderAnimationEase);
        }
    }

    // Public method to manually update slider (useful for external calls)
    public void RefreshProgressSlider()
    {
        UpdateProgressSlider();
    }

    // Public method to get current progress value
    public float GetCurrentProgress()
    {
        if (preludePages.Count == 0)
            return 0f;

        // If slideshow is completed, return 1.0
        if (isSlideshowCompleted)
            return 1.0f;

        if (enableTimerBasedProgress && enableAutoAdvance && !isPlayerInteracting)
        {
            // Timer-based progress
            float timerProgress = Mathf.Clamp01(autoAdvanceTimer / autoAdvanceTime);
            return Mathf.Lerp(currentPageBaseProgress, nextPageBaseProgress, timerProgress);
        }
        else
        {
            // Return the discrete page progress (starts from 0)
            return (float)currentActivePage / preludePages.Count;
        }
    }

    void UpdateSliderDuringSwipe()
    {
        if (progressSlider == null || preludePages.Count == 0)
            return;

        // Calculate the current visual position based on parent transform
        float currentPositionX = parentRectTransform.anchoredPosition.x;

        // Convert position to page index (can be fractional during swipe)
        float currentPageFloat = -currentPositionX / screenWidth;

        // Clamp to valid page range
        currentPageFloat = Mathf.Clamp(currentPageFloat, 0f, preludePages.Count - 1f);

        // Calculate slider value: currentPage / totalPages (starts from 0)
        float sliderValue = currentPageFloat / preludePages.Count;

        // Clamp to ensure value is between 0 and 1
        sliderValue = Mathf.Clamp01(sliderValue);

        // Set slider value directly (no animation during swipe for immediate feedback)
        progressSlider.value = sliderValue;
    }

    // Public methods to control timer-based progress
    public void EnableTimerBasedProgress(bool enable)
    {
        enableTimerBasedProgress = enable;
        if (!enable)
        {
            // Update to discrete page progress
            UpdateProgressSlider();
        }
        else
        {
            // Recalculate page progress values
            CalculatePageProgressValues();
        }
    }

    public void LoadGameScene()
    {
        proceedingToScene = true;

        var potentialPage = preludePages.Count - 1;

        parentRectTransform.DOAnchorPos(new Vector2(-(screenWidth * potentialPage), parentRectTransform.anchoredPosition.y), pageMoveXTweenDuration).SetEase(pageMoveXEase);

        SaveSystemHelper.Preferences.ModifyData(d => d.isFirstTimeUser = false);

        SaveSystemHelper.SaveAllDataAsync();

        SceneManager.LoadScene("GameScene");
    }
}