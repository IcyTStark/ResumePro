using UnityEngine;

using NaughtyAttributes;
using UnityEngine.UI;

public class DebugMenuController : Singleton<DebugMenuController>
{
    [Header("Object Reference: ")]
    [SerializeField] private GameObject debugMenuObject;

    [Header("Button Reference: ")]
    [SerializeField] private Button debugMenuTriggerButton;

    protected override void Awake()
    {
        base.Awake();
#if SANDBOX_BUILD

        debugMenuTriggerButton.onClick.AddListener(() => debugMenuObject.SetActive(!debugMenuObject.activeInHierarchy));
#endif
    }

    private void OnDestroy()
    {
        Debug.Log("Getting Destroyed");
    }
}