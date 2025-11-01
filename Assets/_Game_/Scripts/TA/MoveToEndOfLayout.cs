using System.Collections;
using UnityEngine;

public class MoveToEndOfLayout : MonoBehaviour
{
    private void Start()
    {
        StopAllCoroutines();
        StartCoroutine(MoveAfterDelay());
    }
    private IEnumerator MoveAfterDelay()
    {
        yield return null;
        //RectTransform rectTransform = GetComponent<RectTransform>();
        //float offset = (float)((transform.parent.childCount-2)*rectTransform.rect.width);
        //yield return null;

        //rectTransform.anchoredPosition = new Vector2(offset, 0.0f);

        transform.SetAsLastSibling();
    }
}
