namespace Nukebox.Games.Playfab.Model
{
    /// <summary>
    /// Result of a PlayFab operation
    /// </summary>
    public class PlayFabResult<T>
    {
        public bool IsSuccess { get; set; }
        public T Data { get; set; }
        public string ErrorMessage { get; set; }

        public static PlayFabResult<T> Success(T data) => new PlayFabResult<T> { IsSuccess = true, Data = data };
        public static PlayFabResult<T> Failure(string error) => new PlayFabResult<T> { IsSuccess = false, ErrorMessage = error };
    }
}
