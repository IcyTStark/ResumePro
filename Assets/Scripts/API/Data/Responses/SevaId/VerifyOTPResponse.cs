namespace Nukebox.Games.API.Data.Responses.SevaId
{
    [System.Serializable]
    public class VerifyOTPResponse
    {
        public string message;
        public long timestamp;
        public string status;
        public string access_token;
        public string token_type;
        public string refresh_token;
        public string expires_in;
        public string scope;
        public string nbid;
    }
}
