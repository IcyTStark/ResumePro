using NaughtyAttributes;
using UnityEngine;

public class RescaleToFitScreen : MonoBehaviour
{
    private Camera _camera;

    private void Awake()
    {
        if (_camera == null)
            _camera = Camera.main;
    }
    private void Start()
    {
        Rescale();
    }

    private void OnEnable()
    {
        Rescale();
    }
    [Button]
    void Rescale()
    {
        var rect = GetComponent<RectTransform>();

        Vector2 size = new Vector2();
        size.x = transform.parent.parent.gameObject.GetComponent<RectTransform>().rect.width;
        size.y = transform.parent.parent.gameObject.GetComponent<RectTransform>().rect.height;
        rect.sizeDelta = size;
    }
}
