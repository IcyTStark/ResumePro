using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feedback
{
    public class FeedbackFormIcon :  MonoBehaviour
    {
        #region Methods
        public void OnIconClick()
        {
            FeedbackManager.Instance.PlayUIButtonSound();

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UiButtonClick, AnalyticsProviders.Firebase,
                new AnalyticsParameter("pop_up", "feedback_form"));

            FeedbackFormIconHandler.Instance.OpenFeedbackFormView();
        }
        #endregion
    }
}
