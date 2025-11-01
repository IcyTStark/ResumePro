using Nukebox.Games.API.Data.Entities;

namespace Nukebox.Games.API.Data.Requests.SevaId
{
    [System.Serializable]
    public class VerifyOTPRequest
    {
        public PlayfabBean[] playfabBean;
        public string otp;
        public string referenceId;
    }
}
