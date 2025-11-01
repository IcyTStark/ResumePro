using System.Collections;
using Nukebox.Games.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using Utils.ServiceLocator;

namespace Nukebox.Games.Aarathi
{
    public class AratiThaliController : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
    {
        #region Variables
        [Header("References")]
        public RectTransform thaliRect;
        public RectTransform dragArea;
        public GameObject leaveButton;
        public GameObject ftueHand;

        private Vector2 centerPoint;
        private Vector2 defaultAnchoredPos;
        private bool isFirstTimeAaratiDone;
        private bool shouldIgnoreInput;
        private Coroutine moveCoroutine;
        private Vector2 dragOffset;
        #endregion

        #region Unity Methods
        private void Awake()
        {
            defaultAnchoredPos = thaliRect.anchoredPosition;

            isFirstTimeAaratiDone = PlayerPrefs.HasKey("firstTimeAarati");

            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            if (!ftueManager.IsSequenceCompleted("sequence4") && isFirstTimeAaratiDone)
            {
                isFirstTimeAaratiDone = false;
                PlayerPrefs.DeleteKey("firstTimeAarati");
            }
        }

        private void OnEnable()
        {
            thaliRect.anchoredPosition = defaultAnchoredPos;
        }

        private void Start()
        {
            ftueHand.SetActive(!isFirstTimeAaratiDone);
            leaveButton.SetActive(isFirstTimeAaratiDone);
        }
        #endregion

        #region Drag Handlers
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (shouldIgnoreInput)
                return;

            // Center of drag area in local space
            centerPoint = dragArea.rect.center;

            // Convert pointer to local space of dragArea
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragArea, eventData.position, eventData.pressEventCamera, out Vector2 localPointerPos);

            // Offset between pointer and current thali position
            dragOffset = (Vector2)thaliRect.anchoredPosition - localPointerPos;
        }


        public void OnDrag(PointerEventData eventData)
        {
            if (shouldIgnoreInput)
                return;

            // Convert pointer position to local space of dragArea
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragArea, eventData.position, eventData.pressEventCamera, out Vector2 localPointerPos);

            // Apply offset so it sticks to pointer correctly
            Vector2 targetPos = localPointerPos + dragOffset;

            // Direction from center
            Vector2 direction = targetPos - centerPoint;

            // Clamp inside radius of drag area
            Vector2 clampedPos = centerPoint + Vector2.ClampMagnitude(direction, dragArea.rect.width / 2f);

            // Move thali
            thaliRect.anchoredPosition = clampedPos;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (shouldIgnoreInput)
                return;

            if (moveCoroutine != null)
                StopCoroutine(moveCoroutine);

            moveCoroutine = StartCoroutine(MoveToDefault());

            if (!isFirstTimeAaratiDone)
            {
                PlayerPrefs.SetInt("firstTimeAarati", 1);
                ftueHand.SetActive(false);
                leaveButton.SetActive(true);
                FTUEManager.SignalBus?.Invoke("AaratiCompleted");
            }
        }
        #endregion

        #region Helpers
        private IEnumerator MoveToDefault()
        {
            float duration = 0.3f;
            float time = 0f;
            Vector2 start = thaliRect.anchoredPosition;

            while (time < duration)
            {
                thaliRect.anchoredPosition = Vector2.Lerp(start, defaultAnchoredPos, time / duration);
                time += Time.deltaTime;
                yield return null;
            }

            thaliRect.anchoredPosition = defaultAnchoredPos;
            moveCoroutine = null;
        }

        public void SetThaliInteraction(bool val)
        {
            shouldIgnoreInput = val;
        }
        #endregion
    }
}
