#if UNITY_ANDROID
using System;
using System.Collections;
using Google.Play.Review;
using Nukebox.Games.StaticCoroutineScheduler;
using UnityEngine;

using Utils.ServiceLocator;

namespace nukebox.games.RateUs
{
    public class InAppReviewManager : MonoBehaviour, IInAppReviewManager
    {
        private ReviewManager _reviewManager;

        private void Awake()
        {
            ServiceLocator.RegisterService(this);

            _reviewManager = new ReviewManager();
        }

        public void RequestInAppReview(Action<bool> onReviewComplete = null)
        {
            StaticCoroutineScheduler.Start(RequestAndShowAppReview(onReviewComplete));
        }

        private IEnumerator RequestAndShowAppReview(Action<bool> onReviewComplete = null)
        {
            Debug.Log("[IAR] Triggering RequestReviewFlow");
            var requestFlowOperation = _reviewManager.RequestReviewFlow();
            yield return requestFlowOperation;

            if (requestFlowOperation.Error != ReviewErrorCode.NoError)
            {
                Debug.LogError("[IAR] Request flow error: " + requestFlowOperation.Error.ToString());
                onReviewComplete?.Invoke(false);
                yield break;
            }
            var json = JsonUtility.ToJson(requestFlowOperation);
            Debug.Log($"[IAR] Review Request flow successful, review flow : {json}");


            PlayReviewInfo playReviewInfo = requestFlowOperation.GetResult();

            Debug.Log("[IAR] Triggering LaunchReviewFlow");

            var launchFlowOperation = _reviewManager.LaunchReviewFlow(playReviewInfo);
            yield return launchFlowOperation;

            bool success = launchFlowOperation.Error == ReviewErrorCode.NoError;

            if (!success)
            {
                Debug.LogError("[IAR] Launch flow error: " + launchFlowOperation.Error.ToString());
            }
            else
            {
                json = JsonUtility.ToJson(launchFlowOperation);
                Debug.Log($"[IAR] Launch flow successful with result : {json}");
            }

            onReviewComplete?.Invoke(success);

            // The flow has finished. The API does not indicate whether the user
            // reviewed or not, or even whether the review dialog was shown. Thus, no
            // matter the result, we continue our app flow.
        }
    }
}

#endif