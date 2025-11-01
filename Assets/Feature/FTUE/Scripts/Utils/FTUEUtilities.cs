using Cysharp.Threading.Tasks;
using Nukebox.Games.Core;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.Utils
{
    public class FTUEUtilities : MonoBehaviour
    {
        #region Variables
        [SerializeField] private int _highlightCanvasSortingOrder = 100;
        [SerializeField] private GameObject _handTapPrefab;

        private Dictionary<GameObject, CanvasGroup> _temporaryCanvasGroups = new Dictionary<GameObject, CanvasGroup>();
        #endregion

        #region Methods
        public GameObject FindElementById(string elementId)
        {
            // First try to find by tag
            GameObject obj = null;

            // If not found by tag, try to find by name
            if (obj == null)
            {
                obj = GameObject.Find(elementId);
            }

            // If still not found, look for elements with a FTUEIdentifier component
            if (obj == null)
            {
                FTUEIdentifier[] identifiers = Resources.FindObjectsOfTypeAll<FTUEIdentifier>();
                foreach (var identifier in identifiers)
                {
                    if (identifier.ElementId == elementId)
                    {
                        obj = identifier.gameObject;
                        break;
                    }
                }
            }

            return obj;
        }

        public Canvas EnsureCanvas(GameObject obj, int? sortingOrder = null)
        {
            Canvas canvas = obj.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = obj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                // Add a GraphicRaycaster so that it can receive input events
                if (obj.GetComponent<GraphicRaycaster>() == null)
                {
                    obj.AddComponent<GraphicRaycaster>();
                }
            }

            if (sortingOrder.HasValue)
            {
                canvas.sortingOrder = sortingOrder.Value;
            }

            return canvas;
        }

        public void BringToFront(GameObject obj)
        {
            Canvas canvas = EnsureCanvas(obj, _highlightCanvasSortingOrder);

            // Remember original sorting order
            obj.gameObject.AddComponent<OriginalSortingOrderKeeper>().OriginalSortingOrder = canvas.sortingOrder;
        }

        // Restore the original canvas sorting order
        public void RestoreOriginalOrder(GameObject obj)
        {
            Canvas canvas = obj.GetComponent<Canvas>();
            if (canvas != null)
            {
                var keeper = obj.GetComponent<OriginalSortingOrderKeeper>();
                if (keeper != null)
                {
                    canvas.sortingOrder = keeper.OriginalSortingOrder;
                    Destroy(keeper);
                }
            }
        }

        // Creates a hand tap animation at the specified position
        public GameObject CreateHandTap(GameObject targetElement, Vector2 offset, bool setLocalPos = false, bool spawnUnderTargetElement = true)
        {
            if (_handTapPrefab == null)
            {
                Debug.LogError("FTUE: Hand tap prefab is not assigned!");
                return null;
            }

            GameObject handTap = Instantiate(_handTapPrefab, spawnUnderTargetElement ? targetElement.transform : transform);
            //_handTapPrefab.SetActive(true);
            if (!setLocalPos)
                handTap.transform.GetChild(0).GetChild(0).position = new Vector3(handTap.transform.GetChild(0).GetChild(0).position.x + offset.x, handTap.transform.GetChild(0).GetChild(0).position.y + offset.y, 0);
            else
                handTap.transform.GetChild(0).GetChild(0).localPosition = new Vector3(handTap.transform.GetChild(0).GetChild(0).localPosition.x + offset.x,
                    handTap.transform.GetChild(0).GetChild(0).localPosition.y + offset.y, 0);

            // Make sure it's visible on top
            //Canvas canvas = EnsureCanvas(handTap, _highlightCanvasSortingOrder + 1);
            if (handTap.TryGetComponent(out Image imageComponent))
            {
                imageComponent.raycastTarget = spawnUnderTargetElement;
            }
            return handTap;
        }

        // Wait for a tap on a specific UI element
        public async UniTask WaitForTapOnElement(GameObject element, CancellationToken cancellationToken = default, bool isUI = false, string colliderTag = null)
        {
            var tcs = new UniTaskCompletionSource();

            if (!isUI)
            {
                var spriteObject = GameObject.FindGameObjectWithTag(colliderTag);
                if (spriteObject == null)
                {
                    Debug.LogError($"Could not find GameObject with tag: {colliderTag}");
                    tcs.TrySetResult(); // Complete the task even if we can't find the object
                    await tcs.Task;
                }

                var listener = spriteObject.GetComponent<SpriteClickListener>();
                if (listener == null)
                    listener = spriteObject.AddComponent<SpriteClickListener>();

                // Store original callback if there is one
                var originalCallback = listener.OnClick;

                // Set new callback
                listener.OnClick = () =>
                {
                    Debug.Log("Sprite was clicked!");

                    // Restore original callback if there was one
                    listener.OnClick = originalCallback;

                    // Invoke the signal
                    FTUEManager.SignalBus?.Invoke($"ClickedOnSprite_{colliderTag}");

                    // Complete the task
                    tcs.TrySetResult();
                };

                // Register cancellation
                cancellationToken.Register(() =>
                {
                    listener.OnClick = originalCallback; // Restore original callback
                    tcs.TrySetCanceled();
                });

            }
            else
            {
                // Add a temporary button component if needed
                Button button = element.GetComponent<Button>();
                bool tempButton = false;

                if (button == null)
                {
                    // Check if it already has another UI component we can use
                    if (element.GetComponent<Selectable>() == null)
                    {
                        button = element.AddComponent<Button>();
                        tempButton = true;
                    }
                    else
                    {
                        // Convert the selectable to a button
                        var selectable = element.GetComponent<Selectable>();
                        button = element.AddComponent<Button>();
                        button.targetGraphic = selectable.targetGraphic;
                        Destroy(selectable);
                        tempButton = true;
                    }
                }

                // Create a one-time event listener
                void OnClick()
                {
                    button.onClick.RemoveListener(OnClick);
                    FTUEManager.SignalBus -= OnOtherAction;

                    tcs.TrySetResult();

                    // Clean up temporary button
                    if (tempButton)
                    {
                        Destroy(button);
                    }
                }

                button.onClick.AddListener(OnClick);

                void OnOtherAction(string id)
                {
                    if (id == "HandTapOtherActionDone")
                    {
                        // Remove listeners
                        button.onClick.RemoveListener(OnClick);
                        FTUEManager.SignalBus -= OnOtherAction;

                        tcs.TrySetResult();

                        // Clean up temporary button
                        if (tempButton)
                        {
                            Destroy(button);
                        }
                    }
                }

                FTUEManager.SignalBus += OnOtherAction;

                // Register cancellation
                cancellationToken.Register(() => tcs.TrySetCanceled());

            }
            await tcs.Task;
        }

        // Creates a temporary highlight overlay for a UI element
        public GameObject CreateHighlightOverlay(GameObject target, Color highlightColor)
        {
            RectTransform targetRect = target.GetComponent<RectTransform>();
            if (targetRect == null)
            {
                Debug.LogError("FTUE: Target element must have a RectTransform component!");
                return null;
            }

            // Create highlight object
            GameObject highlight = new GameObject("FTUE_Highlight");
            highlight.transform.SetParent(transform);

            // Add RectTransform
            RectTransform highlightRect = highlight.AddComponent<RectTransform>();
            highlightRect.position = targetRect.position;
            highlightRect.sizeDelta = targetRect.sizeDelta;
            highlightRect.anchorMin = targetRect.anchorMin;
            highlightRect.anchorMax = targetRect.anchorMax;

            // Add Image component
            Image image = highlight.AddComponent<Image>();
            image.color = highlightColor;

            // Ensure it's on top
            Canvas canvas = EnsureCanvas(highlight, _highlightCanvasSortingOrder - 1);

            return highlight;
        }

        // Show/hide all UI except for specific elements
        public void SetUIVisibility(bool visible, params GameObject[] exceptions)
        {
            Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);

            foreach (var canvas in allCanvases)
            {
                bool isException = false;
                foreach (var exception in exceptions)
                {
                    if (canvas.gameObject == exception || canvas.transform.IsChildOf(exception.transform))
                    {
                        isException = true;
                        break;
                    }
                }

                if (!isException && canvas.gameObject != gameObject)
                {
                    // Use CanvasGroup to control visibility
                    CanvasGroup group = canvas.GetComponent<CanvasGroup>();
                    bool tempGroup = false;

                    if (group == null)
                    {
                        group = canvas.gameObject.AddComponent<CanvasGroup>();
                        tempGroup = true;
                        _temporaryCanvasGroups[canvas.gameObject] = group;
                    }

                    group.alpha = visible ? 1f : 0.3f;
                    group.interactable = visible;
                    group.blocksRaycasts = visible;

                    // Clean up temporary groups if making visible again
                    if (visible && tempGroup && _temporaryCanvasGroups.ContainsKey(canvas.gameObject))
                    {
                        Destroy(group);
                        _temporaryCanvasGroups.Remove(canvas.gameObject);
                    }
                }
            }
        }

        internal GameObject CreateHandTap(GameObject targetButton, object value, bool setLocalPos, bool spawnUnderTargetElement)
        {
            throw new NotImplementedException();
        }
        #endregion
    }
}
