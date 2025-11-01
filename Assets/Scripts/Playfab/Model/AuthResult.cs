using Nukebox.Games.Playfab.Enum;

namespace Nukebox.Games.Playfab.Model
{
    /// <summary>
    /// Authentication result data
    /// </summary>
    public class AuthResult
    {
        public bool IsSuccess { get; set; }
        public string PlayFabId { get; set; }
        public string DisplayName { get; set; }
        public bool IsNewlyCreated { get; set; }
        public string ErrorMessage { get; set; }
        public AuthProvider Provider { get; set; }

        public static AuthResult Success(string playFabId, AuthProvider provider, bool isNewlyCreated = false, string displayName = null)
        {
            return new AuthResult
            {
                IsSuccess = true,
                PlayFabId = playFabId,
                DisplayName = displayName,
                IsNewlyCreated = isNewlyCreated,
                Provider = provider
            };
        }

        public static AuthResult Failure(string error, AuthProvider provider)
        {
            return new AuthResult
            {
                IsSuccess = false,
                ErrorMessage = error,
                Provider = provider
            };
        }
    }
}
