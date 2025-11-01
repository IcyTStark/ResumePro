using Nukebox.Games.API.Data.Entities;

namespace Nukebox.Games.API.Data.Requests.SevaId
{
    [System.Serializable]
    public class RegisterCustomerRequest
    {
        public PlayfabBean[] playfabBean;
        public long fbId;
        public long appleId;
        public string mobileNumber;
        public string emailId;
        public string firstName;
        public string lastName;
        public string gender;
        public string deviceToken;
        public string referenceId;
        public string source;
    }
}
