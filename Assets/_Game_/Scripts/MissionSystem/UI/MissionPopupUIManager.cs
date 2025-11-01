using System.Collections.Generic;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.MissionSystem;
using System.Linq;
using DG.Tweening;
using System.Collections;
using System;

public class MissionPopupUIManager : MonoBehaviour
{
    [Header("Mission Items")]
    [SerializeField] private MissionPopupItem[] missionItems = new MissionPopupItem[3];

    [Header("Position Anchors - Match Hierarchy")]
    [SerializeField] private RectTransform topBufferAnchor;     // MissionPosition_4
    [SerializeField] private RectTransform missionAnchor3;      // MissionPosition_3 (top visible)
    [SerializeField] private RectTransform missionAnchor2;      // MissionPosition_2 (middle visible) 
    [SerializeField] private RectTransform missionAnchor1;      // MissionPosition_1 (bottom visible)
    [SerializeField] private RectTransform bottomBufferAnchor;  // MissionPosition_0

    [SerializeField] private Transform missionContainer;        // MissionsParent
    [SerializeField] private MissionPopupItem missionItemPrefab;

    [Header("Animation Settings")]
    [SerializeField] private float animationDuration = 0.3f;
    [SerializeField] private Ease slideEase = Ease.InOutCubic;
    [SerializeField] private float slideOutDistance = 300f;

    // Array for easy access to visible anchors
    private RectTransform[] visibleAnchors = new RectTransform[3];

    private List<IMission<long>> currentMissions = new List<IMission<long>>();
    private List<IMission<long>> availableMissions = new List<IMission<long>>();
    private Queue<IMission<long>> missionQueue = new Queue<IMission<long>>();

    private ISignalManager signalManager;
    private GameMissionListener missionListener;
    private bool isAnimating = false;

    // Track which mission items are "frozen" and shouldn't be updated
    private HashSet<MissionPopupItem> frozenItems = new HashSet<MissionPopupItem>();

    public static bool IsAnyMissionClaimable()
    {
        try
        {
            // Try to get currently displayed missions from UI
            var uiManager = FindFirstObjectByType<MissionPopupUIManager>(FindObjectsInactive.Include);
            var displayedMissions = uiManager?.currentMissions;

            // If UI is available and has missions, check them directly
            if (displayedMissions != null)
            {
                return displayedMissions.Any(m => m.IsCompleted && !m.IsClaimed);
            }

            // Otherwise, check the top 3 unclaimed missions from mission manager
            var missionManager = GameMissionListener.Instance?.MissionManagerLong;
            if (missionManager == null)
                return false;

            var allMissions = new List<IMission<long>>();

            if (missionManager.ActiveMissions is { } activeMissions)
                allMissions.AddRange(activeMissions);

            if (missionManager.SpecialMission is { } specialMission)
                allMissions.Add(specialMission);

            return allMissions
                .Where(m => !m.IsClaimed)
                .Take(3)
                .Any(m => m.IsCompleted);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[MissionPopupUIManager] Error checking claimable missions: {ex.Message}");
            return false;
        }
    }

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        missionListener = GameMissionListener.Instance;

        SetupAnchorReferences();
        InitializeMissionItems();
    }

    private void SetupAnchorReferences()
    {
        // Map the visible anchors for easy indexing (top to bottom)
        visibleAnchors[0] = missionAnchor3;  // Top visible slot
        visibleAnchors[1] = missionAnchor2;  // Middle visible slot  
        visibleAnchors[2] = missionAnchor1;  // Bottom visible slot
    }

    private void OnEnable()
    {
        signalManager?.AddListener<OnMissionCompleteSignal>(OnMissionStatusChanged);
        signalManager?.AddListener<OnDivinityLevelIncreased>(OnMissionStatusChanged);

        Initialize();
    }

    private void OnDisable()
    {
        signalManager?.RemoveListener<OnMissionCompleteSignal>(OnMissionStatusChanged);
        signalManager?.RemoveListener<OnDivinityLevelIncreased>(OnMissionStatusChanged);
    }

    public void Initialize()
    {
        LoadAvailableMissions();
        SetupMissionDisplay();
    }

    private void InitializeMissionItems()
    {
        // Create mission items if not assigned
        if (missionItems[0] == null && missionItemPrefab != null)
        {
            for (int i = 0; i < 3; i++)
            {
                // Create the mission item as child of the appropriate anchor
                var itemGO = Instantiate(missionItemPrefab, visibleAnchors[i]);
                missionItems[i] = itemGO.GetComponent<MissionPopupItem>();

                // Set to center of anchor (0,0 since it's a direct child)
                var rectTransform = itemGO.GetComponent<RectTransform>();
                rectTransform.anchoredPosition = Vector2.zero;
                rectTransform.localScale = Vector3.one;

                // Subscribe to claim events
                int index = i; // Capture for closure
                missionItems[i].OnMissionClaimed += (claimedIndex) => OnMissionClaimed(claimedIndex);
            }
        }
    }

    private void LoadAvailableMissions()
    {
        availableMissions.Clear();
        missionQueue.Clear();

        if (missionListener?.MissionManagerLong == null) return;

        // Get active missions
        var activeMissions = missionListener.MissionManagerLong.ActiveMissions.ToList();
        availableMissions.AddRange(activeMissions);

        // Add special mission if available
        //var specialMission = missionListener.MissionManagerLong.SpecialMission;
        //if (specialMission != null && !specialMission.IsClaimed)
        //{
        //    availableMissions.Add(specialMission);
        //}

        // Filter out claimed missions
        availableMissions = availableMissions.Where(m => !m.IsClaimed).ToList();

        // Setup current missions (first 3) and queue (remaining)
        currentMissions.Clear();
        missionQueue.Clear();

        foreach (var mission in availableMissions)
        {
            if (currentMissions.Count < 3)
                currentMissions.Add(mission);
            else
                missionQueue.Enqueue(mission);
        }
    }

    private void SetupMissionDisplay()
    {
        for (int i = 0; i < missionItems.Length; i++)
        {
            if (i < currentMissions.Count)
            {
                // Only update if item is not frozen
                if (!frozenItems.Contains(missionItems[i]))
                {
                    missionItems[i].Initialize(currentMissions[i], i);
                    missionItems[i].gameObject.SetActive(true);
                    EnsureProperItemSetup(i);
                }
            }
            else
            {
                // Only hide if item is not frozen (frozen items will be hidden after animation)
                if (!frozenItems.Contains(missionItems[i]))
                {
                    missionItems[i].gameObject.SetActive(false);
                }
            }
        }
    }

    private void EnsureProperItemSetup(int index)
    {
        var item = missionItems[index];
        var rectTransform = item.GetComponent<RectTransform>();

        // Ensure it's parented to the correct anchor
        if (rectTransform.parent != visibleAnchors[index])
        {
            rectTransform.SetParent(visibleAnchors[index], false);
        }

        // Reset position and scale
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.localScale = Vector3.one;
    }

    private void OnMissionClaimed(int claimedIndex)
    {
        if (isAnimating)
        {
            Debug.LogWarning("[MissionPopupUIManager] Animation already in progress, ignoring extra claim.");
            return;
        }

        isAnimating = true;
        StartCoroutine(HandleSimpleClaimAnimation(claimedIndex));
    }

    private IEnumerator HandleSimpleClaimAnimation(int claimedIndex)
    {
        // Kill any existing tweens
        for (int i = 0; i < missionItems.Length; i++)
        {
            missionItems[i].GetComponent<RectTransform>().DOKill();
        }

        var claimedItem = missionItems[claimedIndex];

        // STEP 1: Immediately freeze the claiming mission's visual state
        frozenItems.Add(claimedItem);
        Debug.Log($"[Animation] Freezing mission at index {claimedIndex}");

        // STEP 2: Update the data structure (but frozen item won't be affected)
        if (claimedIndex < currentMissions.Count)
        {
            currentMissions.RemoveAt(claimedIndex);
        }

        // STEP 3: Animate the claiming mission out (fade + slide)
        yield return StartCoroutine(AnimateClaimingMissionOut(claimedItem));

        // STEP 4: Now that claiming mission is gone, prepare remaining missions for slide up
        yield return StartCoroutine(PrepareAndAnimateSlideUp(claimedIndex));

        // STEP 5: Rearrange mission items array
        RearrangeMissionItems(claimedIndex, claimedItem);

        // STEP 6: Animate new mission in if available
        yield return StartCoroutine(AnimateNewMissionIn());

        // STEP 7: Unfreeze the reused item and reset it
        frozenItems.Remove(claimedItem);

        isAnimating = false;
    }

    private IEnumerator AnimateClaimingMissionOut(MissionPopupItem claimedItem)
    {
        var rectTransform = claimedItem.GetComponent<RectTransform>();

        // Create exit animation (fade out + slide right)
        var canvasGroup = claimedItem.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = claimedItem.gameObject.AddComponent<CanvasGroup>();

        Sequence exitSequence = DOTween.Sequence();
        exitSequence.Join(canvasGroup.DOFade(0f, animationDuration).SetEase(slideEase));
        exitSequence.Join(rectTransform.DOAnchorPos(new Vector2(slideOutDistance, 0), animationDuration).SetEase(slideEase));
        exitSequence.Join(rectTransform.DOScale(0.8f, animationDuration).SetEase(slideEase));

        yield return exitSequence.WaitForCompletion();

        // Hide the claimed item
        claimedItem.gameObject.SetActive(false);

        // Reset for future use
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.localScale = Vector3.one;
        canvasGroup.alpha = 1f;
    }

    private IEnumerator PrepareAndAnimateSlideUp(int claimedIndex)
    {
        // First, update the content of missions that will slide up
        List<MissionPopupItem> itemsToSlide = new List<MissionPopupItem>();

        for (int i = claimedIndex + 1; i < missionItems.Length; i++)
        {
            if (i - 1 < currentMissions.Count)
            {
                var item = missionItems[i];
                if (!frozenItems.Contains(item))
                {
                    // Update content to the new mission it should display
                    item.Initialize(currentMissions[i - 1], i - 1);
                    itemsToSlide.Add(item);
                }
            }
        }

        // Now animate them sliding up
        if (itemsToSlide.Count > 0)
        {
            Sequence slideSequence = DOTween.Sequence();

            foreach (var item in itemsToSlide)
            {
                int currentIndex = System.Array.IndexOf(missionItems, item);
                int targetIndex = currentIndex - 1;

                if (targetIndex >= 0)
                {
                    var rectTransform = item.GetComponent<RectTransform>();
                    var targetAnchor = visibleAnchors[targetIndex];

                    // Calculate target position in current parent's coordinate system
                    Vector2 targetWorldPos = targetAnchor.position;
                    Vector2 targetLocalPos;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        rectTransform.parent as RectTransform,
                        targetWorldPos,
                        null,
                        out targetLocalPos
                    );

                    slideSequence.Join(rectTransform.DOAnchorPos(targetLocalPos, animationDuration).SetEase(slideEase));
                }
            }

            yield return slideSequence.WaitForCompletion();

            // After animation, reparent items to their correct anchors
            foreach (var item in itemsToSlide)
            {
                int currentIndex = System.Array.IndexOf(missionItems, item);
                int targetIndex = currentIndex - 1;

                if (targetIndex >= 0)
                {
                    var rectTransform = item.GetComponent<RectTransform>();
                    rectTransform.SetParent(visibleAnchors[targetIndex], false);
                    rectTransform.anchoredPosition = Vector2.zero;
                }
            }
        }
    }

    private void RearrangeMissionItems(int claimedIndex, MissionPopupItem claimedItem)
    {
        // Shift mission items array to match new positions
        for (int i = claimedIndex; i < missionItems.Length - 1; i++)
        {
            missionItems[i] = missionItems[i + 1];
        }

        // Put claimed item at the end for potential reuse
        missionItems[missionItems.Length - 1] = claimedItem;
    }

    private IEnumerator AnimateNewMissionIn()
    {
        // Try to get next mission from queue
        IMission<long> newMission = GetNextMissionFromQueue();

        if (newMission != null && currentMissions.Count < 3)
        {
            currentMissions.Add(newMission);
            int targetSlot = currentMissions.Count - 1;

            var newMissionItem = missionItems[targetSlot];

            // Ensure item is not frozen
            frozenItems.Remove(newMissionItem);

            // Initialize with new mission data
            newMissionItem.Initialize(newMission, targetSlot);

            // Setup for slide-in animation from bottom
            var rectTransform = newMissionItem.GetComponent<RectTransform>();
            rectTransform.SetParent(bottomBufferAnchor, false);
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.localScale = Vector3.one;

            var canvasGroup = newMissionItem.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = newMissionItem.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;

            newMissionItem.gameObject.SetActive(true);

            // Calculate target position
            Vector2 targetWorldPos = visibleAnchors[targetSlot].position;
            Vector2 targetLocalPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                bottomBufferAnchor,
                targetWorldPos,
                null,
                out targetLocalPos
            );

            // Animate sliding up
            Sequence slideInSequence = DOTween.Sequence();
            slideInSequence.Append(rectTransform.DOAnchorPos(targetLocalPos, animationDuration).SetEase(Ease.OutBack));
            slideInSequence.Join(rectTransform.DOScale(1f, animationDuration).SetEase(Ease.OutBack));

            yield return slideInSequence.WaitForCompletion();

            // Reparent to correct anchor
            rectTransform.SetParent(visibleAnchors[targetSlot], false);
            rectTransform.anchoredPosition = Vector2.zero;
        }
    }

    private IMission<long> GetNextMissionFromQueue()
    {
        while (missionQueue.Count > 0)
        {
            var nextMission = missionQueue.Dequeue();
            if (!currentMissions.Any(m => m.Id == nextMission.Id))
            {
                return nextMission;
            }
        }
        return null;
    }

    private void UpdateMissionItemsInstant()
    {
        for (int i = 0; i < missionItems.Length; i++)
        {
            if (i < currentMissions.Count)
            {
                // Only update if item is not frozen
                if (!frozenItems.Contains(missionItems[i]))
                {
                    missionItems[i].Initialize(currentMissions[i], i);
                    missionItems[i].gameObject.SetActive(true);
                    EnsureProperItemSetup(i);
                }
            }
            else
            {
                // Only hide if item is not frozen
                if (!frozenItems.Contains(missionItems[i]))
                {
                    missionItems[i].gameObject.SetActive(false);
                }
            }
        }
    }

    private void OnMissionStatusChanged<T>(T signal)
    {
        RefreshMissionsInstant();
    }

    private void RefreshMissionsInstant()
    {
        // Don't refresh during animation to avoid interfering with frozen items
        if (!isAnimating)
        {
            LoadAvailableMissions();
            SetupMissionDisplay();
        }
    }

    // Public methods for external control
    public void RefreshMissions()
    {
        if (!isAnimating)
        {
            LoadAvailableMissions();
            SetupMissionDisplay();
        }
    }

    public void ForceRefresh()
    {
        // Kill all active tweens
        for (int i = 0; i < missionItems.Length; i++)
        {
            if (missionItems[i] != null)
            {
                missionItems[i].GetComponent<RectTransform>().DOKill();
            }
        }

        StopAllCoroutines();
        isAnimating = false;
        frozenItems.Clear(); // Clear all frozen states
        LoadAvailableMissions();
        SetupMissionDisplay();
    }

    public bool HasMissions()
    {
        return availableMissions.Count > 0;
    }

    public int GetClaimableMissionsCount()
    {
        return availableMissions.Count(m => m.IsCompleted && !m.IsClaimed);
    }

    public int GetTotalMissionsCount()
    {
        return availableMissions.Count;
    }

    // Debug methods
    [ContextMenu("Debug: Print Mission Status")]
    public void DebugPrintMissionStatus()
    {
        Debug.Log($"=== Mission Status Debug ===");
        Debug.Log($"Available Missions: {availableMissions.Count}");
        Debug.Log($"Current Missions: {currentMissions.Count}");
        Debug.Log($"Queued Missions: {missionQueue.Count}");
        Debug.Log($"Is Animating: {isAnimating}");
        Debug.Log($"Frozen Items: {frozenItems.Count}");

        for (int i = 0; i < currentMissions.Count; i++)
        {
            var mission = currentMissions[i];
            Debug.Log($"Mission {i}: {mission.Name} | Completed: {mission.IsCompleted} | Claimed: {mission.IsClaimed}");
        }
    }

    [ContextMenu("Debug: Force Complete First Mission")]
    public void DebugForceCompleteFirstMission()
    {
        if (currentMissions.Count > 0)
        {
            var firstMission = currentMissions[0];
            if (!firstMission.IsCompleted)
            {
                missionListener.MissionManagerLong.ForceCompleteSpecificMission(firstMission);
            }
        }
    }

    [ContextMenu("Debug: Clear Frozen Items")]
    public void DebugClearFrozenItems()
    {
        frozenItems.Clear();
        Debug.Log("All frozen items cleared");
    }
}