using System;

namespace nukebox.games.RateUs
{
    public interface IInAppReviewManager
    {
        public void RequestInAppReview(Action<bool> onReviewComplete = null);
    }
}