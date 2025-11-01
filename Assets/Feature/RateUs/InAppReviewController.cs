using nukebox.games.RateUs;
using Nukebox.Games.RemoteConfig;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class InAppReviewController : MonoBehaviour
{
    [SerializeField] private RateUsTriggerConfig rateUsTriggerConfig;
    private ISignalManager signalManager;
    private IInAppReviewManager inAppReviewManager;

    private void Start()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.AddListener<OnDivinityLevelIncreased>(OnDivinityIncreasedCheckRateUs);
#if UNITY_ANDROID
        inAppReviewManager = ServiceLocator.GetService<InAppReviewManager>() ?? FindFirstObjectByType<InAppReviewManager>();
#endif
    }

    private void OnDivinityIncreasedCheckRateUs(OnDivinityLevelIncreased data)
    {
#if UNITY_ANDROID
        inAppReviewManager ??= ServiceLocator.GetService<InAppReviewManager>() ?? FindFirstObjectByType<InAppReviewManager>();
#endif
        if (!rateUsTriggerConfig.IsEnabled) // return if killSwitch is enabled
            return;

        var shouldTriggerDivinity = rateUsTriggerConfig.TriggerDivinityValue.Contains(data.divinityLevel);
        Debug.Log($"[IAR] shouldTriggerDivinity -> {shouldTriggerDivinity}, divinity lvl : {data.divinityLevel}");

        if (shouldTriggerDivinity)
        {
#if UNITY_ANDROID
            Debug.Log($"[IAR] Requesting In App review");
            if (inAppReviewManager == null)
            {
                Debug.Log($"[IAR] inAppReviewManager in null");
            }
            inAppReviewManager.RequestInAppReview();
#endif
        }
    }

    private void OnDestroy()
    {
        signalManager.RemoveListener<OnDivinityLevelIncreased>(OnDivinityIncreasedCheckRateUs);
    }
}
