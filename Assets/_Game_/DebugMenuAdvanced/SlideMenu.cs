using DG.Tweening;
using UnityEngine;
using NaughtyAttributes;

public class SlideMenu : MonoBehaviour
{
    [Header("Page Controllers")]
    [SerializeField] private int startingPage = 2;
    [SerializeField] private float pageMoveXTweenDuration = 0.3f;
    [SerializeField] private Ease pageMoveXEase = Ease.OutQuart;

    [ReadOnly][SerializeField] private int currentActivePage = 0;
    [ReadOnly][SerializeField] private float screenWidth = 0;

    [Space(10)]
    [SerializeField] private RectTransform parentRectTransform;
    [SerializeField] private RectTransform[] slidingMenuPages;

    [Header("Touch/Mouse Controls")]
    [SerializeField] private Vector2 inputStartPos;
    [SerializeField] private float inputStartTime;
    [ReadOnly][SerializeField] private bool isScrollingVertical = false;
    [ReadOnly][SerializeField] private bool isInputActive = false;

    [Header("Swipe Detection")]
    [SerializeField] private float horizontalThreshold = 30f;
    [SerializeField] private float verticalThreshold = 50f;
    [SerializeField] private float minHorizontalDistance = 80f;
    [SerializeField] private float maxInputTime = 1f;

    [Header("Flick Detection")]
    [SerializeField] private float flickThreshold = 100f;
    [SerializeField] private float maxFlickTime = 0.5f;

    private Vector2 lastInputPosition;
    private bool gestureStarted = false;

    public void Awake()
    {
        InitializeMenuAndSetDefaultValues();
    }

    private void Start()
    {
        // Move to starting page
        MoveTo(startingPage, false);
    }

    public void InitializeMenuAndSetDefaultValues()
    {
        currentActivePage = startingPage;
        screenWidth = parentRectTransform.rect.width;

        // Set up page sizes
        for (int i = 0; i < slidingMenuPages.Length; i++)
        {
            slidingMenuPages[i].sizeDelta = new Vector2(parentRectTransform.rect.width, parentRectTransform.rect.height);
        }
    }

    void Update()
    {
#if UNITY_EDITOR
        HandleMouseInput();
#else
        HandleTouchInput();
#endif
    }

#if UNITY_EDITOR
    void HandleMouseInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            OnInputBegan(Input.mousePosition);
        }
        else if (Input.GetMouseButton(0) && isInputActive)
        {
            OnInputMoved(Input.mousePosition);
        }
        else if (Input.GetMouseButtonUp(0) && isInputActive)
        {
            OnInputEnded(Input.mousePosition);
        }
    }
#endif

    void HandleTouchInput()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    OnInputBegan(touch.position);
                    break;

                case TouchPhase.Moved:
                    if (isInputActive)
                        OnInputMoved(touch.position);
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (isInputActive)
                        OnInputEnded(touch.position);
                    break;
            }
        }
    }

    void OnInputBegan(Vector2 inputPosition)
    {
        if (isScrollingVertical) return;

        inputStartPos = inputPosition;
        lastInputPosition = inputPosition;
        inputStartTime = Time.time;
        isInputActive = true;
        gestureStarted = false;
        isScrollingVertical = false;
    }

    void OnInputMoved(Vector2 inputPosition)
    {
        if (isScrollingVertical) return;

        Vector2 deltaPosition = inputPosition - lastInputPosition;
        Vector2 totalDelta = inputPosition - inputStartPos;

        // Determine gesture direction if not yet determined
        if (!gestureStarted)
        {
            float horizontalDistance = Mathf.Abs(totalDelta.x);
            float verticalDistance = Mathf.Abs(totalDelta.y);

            if (horizontalDistance > horizontalThreshold || verticalDistance > verticalThreshold)
            {
                if (verticalDistance > horizontalDistance)
                {
                    // This is a vertical gesture - let scroll views handle it
                    isScrollingVertical = true;
                    return;
                }
                else
                {
                    // This is a horizontal gesture - we handle it
                    gestureStarted = true;
                }
            }
        }

        // Handle horizontal movement
        if (gestureStarted)
        {
            float newX = parentRectTransform.anchoredPosition.x + deltaPosition.x;

            // Apply some resistance at the edges
            float targetX = -(screenWidth * currentActivePage);
            float maxLeftX = -(screenWidth * (slidingMenuPages.Length - 1));
            float maxRightX = 0;

            if (newX > maxRightX)
            {
                newX = maxRightX + (newX - maxRightX) * 0.3f; // Resistance
            }
            else if (newX < maxLeftX)
            {
                newX = maxLeftX + (newX - maxLeftX) * 0.3f; // Resistance
            }

            parentRectTransform.anchoredPosition = new Vector2(newX, parentRectTransform.anchoredPosition.y);
        }

        lastInputPosition = inputPosition;
    }

    void OnInputEnded(Vector2 inputPosition)
    {
        if (!isInputActive) return;

        isInputActive = false;
        isScrollingVertical = false;

        if (!gestureStarted)
        {
            // No meaningful gesture was made
            return;
        }

        float inputDuration = Time.time - inputStartTime;
        Vector2 totalDelta = inputPosition - inputStartPos;
        float totalDistance = totalDelta.magnitude;

        // Check for flick gesture
        if (inputDuration < maxFlickTime && totalDistance > flickThreshold)
        {
            Vector2 flickDirection = totalDelta.normalized;

            if (Mathf.Abs(flickDirection.x) > Mathf.Abs(flickDirection.y))
            {
                HandleFlick(flickDirection);
                return;
            }
        }

        // Handle swipe or snap back
        if (totalDistance >= minHorizontalDistance)
        {
            HandleSwipe(totalDelta);
        }
        else
        {
            // Snap back to current page
            MoveTo(currentActivePage, true);
        }
    }

    void HandleFlick(Vector2 direction)
    {
        int targetPage = direction.x > 0 ? currentActivePage - 1 : currentActivePage + 1;
        targetPage = Mathf.Clamp(targetPage, 0, slidingMenuPages.Length - 1);

        MoveTo(targetPage, true);
    }

    void HandleSwipe(Vector2 totalDelta)
    {
        float currentPositionX = parentRectTransform.anchoredPosition.x;

        // Determine closest page based on current position and swipe direction
        int targetPage = Mathf.RoundToInt(-currentPositionX / screenWidth);

        // If swiped significantly in one direction, move to that page
        if (Mathf.Abs(totalDelta.x) > minHorizontalDistance)
        {
            if (totalDelta.x > 0) // Swiped right
            {
                targetPage = Mathf.Max(0, currentActivePage - 1);
            }
            else // Swiped left
            {
                targetPage = Mathf.Min(slidingMenuPages.Length - 1, currentActivePage + 1);
            }
        }

        targetPage = Mathf.Clamp(targetPage, 0, slidingMenuPages.Length - 1);
        MoveTo(targetPage, true);
    }

    public void MoveTo(int pageIndex, bool animate = true)
    {
        pageIndex = Mathf.Clamp(pageIndex, 0, slidingMenuPages.Length - 1);
        currentActivePage = pageIndex;

        Vector2 targetPosition = new Vector2(-(screenWidth * pageIndex), parentRectTransform.anchoredPosition.y);

        if (animate)
        {
            parentRectTransform.DOAnchorPos(targetPosition, pageMoveXTweenDuration).SetEase(pageMoveXEase);
        }
        else
        {
            parentRectTransform.anchoredPosition = targetPosition;
        }
    }

    // Public method to programmatically change pages
    public void GoToPage(int pageIndex)
    {
        MoveTo(pageIndex, true);
    }

    // Public method to go to next page
    public void NextPage()
    {
        MoveTo(currentActivePage + 1, true);
    }

    // Public method to go to previous page
    public void PreviousPage()
    {
        MoveTo(currentActivePage - 1, true);
    }

    // Get current active page
    public int GetCurrentPage()
    {
        return currentActivePage;
    }

    // Get total number of pages
    public int GetTotalPages()
    {
        return slidingMenuPages.Length;
    }
}