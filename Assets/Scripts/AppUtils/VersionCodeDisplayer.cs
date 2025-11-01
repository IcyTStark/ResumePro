using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using TMPro;

public class VersionCodeDisplayer : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI versionCodeText;

    private void Awake()
    {
        TryGetComponent(out versionCodeText);

        if (versionCodeText)
            versionCodeText.text = $"v{AppUtils.GetVersion()}";
    }
}