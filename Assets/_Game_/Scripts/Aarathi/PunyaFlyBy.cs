using UnityEngine;

using TMPro;

public class PunyaFlyBy : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI punyaText;

    public void Initialize(string reward, bool canDestroy = true)
    {
        punyaText.text = reward;
        this.gameObject.SetActive(true);
        if (canDestroy)
            Destroy(this.gameObject, 2.1f);
    }
}
