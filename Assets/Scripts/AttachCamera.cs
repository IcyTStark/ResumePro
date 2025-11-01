using UnityEngine;

public class AttachCamera : MonoBehaviour
{
    private Canvas canvas;

    private void Awake() => canvas ??= GetComponent<Canvas>();

    private void Start() => AttachCameraReferenceToCanvas();

    private void AttachCameraReferenceToCanvas()
    {
        var uiCamera = GameObject.Find("UICamera");

        if (uiCamera != null)
        {
            canvas.worldCamera = uiCamera.GetComponent<Camera>();
            return;
        }
        else
        {
            canvas.worldCamera = Camera.main;
            canvas.sortingLayerName = "UIPopup";
        }
    }
}
