using UnityEngine;

// TimeScaleController.cs
// Attach this script to any GameObject in your scene to control time scale from the inspector
// Works during runtime and requires the companion editor script to be in an Editor folder

public class TimeScaleController : MonoBehaviour
{
    [Range(0f, 10f)]
    [SerializeField] private float timeScale = 1f;
    
    [Tooltip("Enable to apply the timeScale value immediately on change")]
    [SerializeField] private bool applyImmediately = true;
    
    [Header("Preset Time Scales")]
    [SerializeField] private float[] presetTimeScales = new float[] { 0f, 0.5f, 1f, 2f, 5f };
    
    // Previous value to detect changes in the inspector
    private float previousTimeScale;

    private void Start()
    {
        // Initialize with the current value
        timeScale = Time.timeScale;
        previousTimeScale = timeScale;
    }

    private void Update()
    {
        // Check if the value was changed in the inspector
        if (timeScale != previousTimeScale)
        {
            if (applyImmediately)
            {
                ApplyTimeScale();
            }
            previousTimeScale = timeScale;
        }
    }

    public void ApplyTimeScale()
    {
        Time.timeScale = timeScale;
        Debug.Log($"Time.timeScale set to: {Time.timeScale}");
    }

    public void SetTimeScale(float newTimeScale)
    {
        timeScale = newTimeScale;
        ApplyTimeScale();
    }

    // This ensures our inspector changes are saved when we exit play mode
    private void OnValidate()
    {
        if (Application.isPlaying && applyImmediately)
        {
            ApplyTimeScale();
        }
    }
}