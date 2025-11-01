namespace Nukebox.Games.SevaId.Data
{
    [System.Serializable]
    public class PlayerSummary
    {
        public bool IsSevaIdCreated;
        public string PlayerName;
        public string MobileNumber;
        public string NBID;
        public string PlayFabId;
        public bool IsAuthenticated;
        public bool WhatsAppUpdates;

        public override string ToString()
        {
            return $"Player: {PlayerName}, SevaId: {IsSevaIdCreated}, NBID: {NBID}, Auth: {IsAuthenticated}";
        }
    }
}
