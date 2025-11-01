using System.Collections.Generic;

namespace Nukebox.Games.API.Core.Interfaces
{
    public interface IAuthenticationProvider
    {
        Dictionary<string, string> GetAuthHeaders();
        void UpdateTokens(string accessToken, string refreshToken);
        bool IsAuthenticated { get; }
    }
}
