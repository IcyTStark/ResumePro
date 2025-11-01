using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DebugAppPerformance : MonoBehaviour
{
    [BoxGroup("Graphy Controls")][SerializeField] private GameObject graphy;
    [BoxGroup("Graphy Controls")][SerializeField] private Button toggleGraphyButton;
    [BoxGroup("Graphy Controls")][SerializeField] private TextMeshProUGUI graphyStatusText;

    [BoxGroup("In-Game Console Controls")][SerializeField] private GameObject inGameConsole;
    [BoxGroup("In-Game Console Controls")][SerializeField] private Button toggleInGameConsoleButton;
    [BoxGroup("In-Game Console Controls")][SerializeField] private TextMeshProUGUI inGameConsoleStatusText;

    [ReadOnly][SerializeField] private bool isGraphyOn = false;
    [ReadOnly][SerializeField] private bool isGameConsoleOn = false;

    private void OnEnable()
    {
        InitializeGraphy();
        InitializeInGameConsole();
    }

    private void OnDisable()
    {
        CleanupGraphy();
        CleanupInGameConsole();
    }

    #region Graphy Controls
    private void InitializeGraphy()
    {
        if (toggleGraphyButton != null)
        {
            toggleGraphyButton.onClick.AddListener(ToggleGraphy);
        }

        // Initialize Graphy state based on current GameObject state
        if (graphy != null)
        {
            isGraphyOn = graphy.activeInHierarchy;
        }
        UpdateGraphyStatusDisplay();
    }

    private void CleanupGraphy()
    {
        if (toggleGraphyButton != null)
        {
            toggleGraphyButton.onClick.RemoveListener(ToggleGraphy);
        }
    }

    [Button("Toggle Graphy")]
    public void ToggleGraphy()
    {
        if (graphy == null)
        {
            Debug.LogWarning("Graphy GameObject is not assigned!");
            return;
        }

        isGraphyOn = !isGraphyOn;
        graphy.SetActive(isGraphyOn);
        UpdateGraphyStatusDisplay();
        Debug.Log($"Graphy toggled: {(isGraphyOn ? "ON" : "OFF")}");
    }

    private void UpdateGraphyStatusDisplay()
    {
        if (graphyStatusText != null)
        {
            if (graphy == null)
            {
                graphyStatusText.text = "Graphy: Not Assigned";
                graphyStatusText.color = Color.gray;
                return;
            }

            if (isGraphyOn)
            {
                graphyStatusText.text = "Graphy: ON";
                graphyStatusText.color = Color.green;
            }
            else
            {
                graphyStatusText.text = "Graphy: OFF";
                graphyStatusText.color = Color.red;
            }
        }
    }

    // Public methods for external access
    public void EnableGraphy()
    {
        if (graphy != null && !isGraphyOn)
        {
            ToggleGraphy();
        }
    }

    public void DisableGraphy()
    {
        if (graphy != null && isGraphyOn)
        {
            ToggleGraphy();
        }
    }

    public bool IsGraphyActive()
    {
        return isGraphyOn && graphy != null && graphy.activeInHierarchy;
    }
    #endregion

    #region In-Game Console Controls
    private void InitializeInGameConsole()
    {
        if (toggleInGameConsoleButton != null)
        {
            toggleInGameConsoleButton.onClick.AddListener(ToggleInGameConsole);
        }

        // Initialize Console state based on current GameObject state
        if (inGameConsole != null)
        {
            isGameConsoleOn = inGameConsole.activeInHierarchy;
        }
        UpdateInGameConsoleStatusDisplay();
    }

    private void CleanupInGameConsole()
    {
        if (toggleInGameConsoleButton != null)
        {
            toggleInGameConsoleButton.onClick.RemoveListener(ToggleInGameConsole);
        }
    }

    [Button("Toggle In-Game Console")]
    public void ToggleInGameConsole()
    {
        if (inGameConsole == null)
        {
            Debug.LogWarning("In-Game Console GameObject is not assigned!");
            return;
        }

        isGameConsoleOn = !isGameConsoleOn;
        inGameConsole.SetActive(isGameConsoleOn);
        UpdateInGameConsoleStatusDisplay();
        Debug.Log($"In-Game Console toggled: {(isGameConsoleOn ? "ON" : "OFF")}");
    }

    private void UpdateInGameConsoleStatusDisplay()
    {
        if (inGameConsoleStatusText != null)
        {
            if (inGameConsole == null)
            {
                inGameConsoleStatusText.text = "Console: Not Assigned";
                inGameConsoleStatusText.color = Color.gray;
                return;
            }

            if (isGameConsoleOn)
            {
                inGameConsoleStatusText.text = "Console: ON";
                inGameConsoleStatusText.color = Color.green;
            }
            else
            {
                inGameConsoleStatusText.text = "Console: OFF";
                inGameConsoleStatusText.color = Color.red;
            }
        }
    }

    // Public methods for external access
    public void EnableInGameConsole()
    {
        if (inGameConsole != null && !isGameConsoleOn)
        {
            ToggleInGameConsole();
        }
    }

    public void DisableInGameConsole()
    {
        if (inGameConsole != null && isGameConsoleOn)
        {
            ToggleInGameConsole();
        }
    }

    public bool IsInGameConsoleActive()
    {
        return isGameConsoleOn && inGameConsole != null && inGameConsole.activeInHierarchy;
    }
    #endregion

    #region Keyboard Shortcuts
    private void Update()
    {
        // Check for keyboard shortcut: Ctrl + Shift + G for Graphy
        if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) &&
            (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) &&
            Input.GetKeyDown(KeyCode.G))
        {
            ToggleGraphy();
            Debug.Log($"[Debug] Graphy toggled via keyboard shortcut: {isGraphyOn}");
        }

        // Check for keyboard shortcut: Ctrl + Shift + C for Console
        if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) &&
            (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) &&
            Input.GetKeyDown(KeyCode.C))
        {
            ToggleInGameConsole();
            Debug.Log($"[Debug] In-Game Console toggled via keyboard shortcut: {isGameConsoleOn}");
        }

        // Alternative shortcut: F1 for Console (common debug console shortcut)
        if (Input.GetKeyDown(KeyCode.F1))
        {
            ToggleInGameConsole();
            Debug.Log($"[Debug] In-Game Console toggled via F1: {isGameConsoleOn}");
        }
    }
    #endregion

    #region Utility Methods
    [Button("Force Refresh All Status")]
    private void ForceRefreshAllStatus()
    {
        ForceRefreshGraphyStatus();
        ForceRefreshConsoleStatus();
    }

    [Button("Force Refresh Graphy Status")]
    private void ForceRefreshGraphyStatus()
    {
        if (graphy != null)
        {
            isGraphyOn = graphy.activeInHierarchy;
        }
        UpdateGraphyStatusDisplay();
    }

    [Button("Force Refresh Console Status")]
    private void ForceRefreshConsoleStatus()
    {
        if (inGameConsole != null)
        {
            isGameConsoleOn = inGameConsole.activeInHierarchy;
        }
        UpdateInGameConsoleStatusDisplay();
    }

    [Button("Enable All Debug Tools")]
    private void EnableAllDebugTools()
    {
        EnableGraphy();
        EnableInGameConsole();
        Debug.Log("[Debug] All debug tools enabled");
    }

    [Button("Disable All Debug Tools")]
    private void DisableAllDebugTools()
    {
        DisableGraphy();
        DisableInGameConsole();
        Debug.Log("[Debug] All debug tools disabled");
    }
    #endregion
}