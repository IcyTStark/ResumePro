namespace Nukebox.Games.Firebase.RemoteConfig.FirebaseCore
{
    public interface IFirebaseData
    {
        #region Properties
        bool IsSyncedWithServer { get; }
        #endregion

        #region Methods
        void OnFirebaseDataFetched();
        #endregion
    }
}