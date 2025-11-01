using UnityEngine;

public class FrameRateManager : Singleton<FrameRateManager>
{
    protected override void Awake()
    {
        base.Awake();
        Initialize();
    }

    private void Initialize()
    {
        QualitySettings.vSyncCount = 0;
        var currentResolution = Screen.currentResolution;
        var refreshRateRatio = currentResolution.refreshRateRatio;

#if UNITY_EDITOR
        // Set high target frame rate for smooth editor performance
        Application.targetFrameRate = 240;

        // Adjust physics timestep for smoother physics at high frame rates
        // This prevents physics stuttering
        Time.fixedDeltaTime = 1f / 120f; // 120 Hz physics update
        Time.maximumDeltaTime = 1f / 60f; // Prevent spiral of death

        // Smooth interpolation
        QualitySettings.vSyncCount = 0; // Ensure VSync is off

        // Optional: Force good quality settings in editor
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

#else
		// Build settings
		int targetFPS = Mathf.Max(30, (int)refreshRateRatio.value);
		Application.targetFrameRate = targetFPS;
		
		// Match physics timestep to target frame rate
		// Use half the frame rate for physics to balance performance and smoothness
		//Time.fixedDeltaTime = 1f / Mathf.Min(60f, targetFPS / 2f);
		//Time.maximumDeltaTime = 1f / 30f;
#endif

        Application.runInBackground = true;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        Screen.sleepTimeout = SleepTimeout.SystemSetting;
    }
}