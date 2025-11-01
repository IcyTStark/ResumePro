using System.Collections.Generic;
using Nukebox.Games.API.Core.Interfaces;
using UnityEngine;

namespace Nukebox.Games.API.Implementation.Authentication
{
    public class SevaIdAuthenticationProvider : IAuthenticationProvider
    {
        private const string ACCESS_TOKEN_KEY = "SevaId_AccessToken";
        private const string REFRESH_TOKEN_KEY = "SevaId_RefreshToken";

        public bool IsAuthenticated => !string.IsNullOrEmpty(GetAccessToken());

        public Dictionary<string, string> GetAuthHeaders()
        {
            var headers = new Dictionary<string, string>();

            if (IsAuthenticated)
            {
                headers["Authorization"] = $"Bearer {GetAccessToken()}";
            }

            return headers;
        }

        public void UpdateTokens(string accessToken, string refreshToken)
        {
            PlayerPrefs.SetString(ACCESS_TOKEN_KEY, accessToken);
            PlayerPrefs.SetString(REFRESH_TOKEN_KEY, refreshToken);
            PlayerPrefs.Save();
        }

        private string GetAccessToken()
        {
            return PlayerPrefs.GetString(ACCESS_TOKEN_KEY, "");
        }

        private string GetRefreshToken()
        {
            return PlayerPrefs.GetString(REFRESH_TOKEN_KEY, "");
        }

        public void ClearTokens()
        {
            PlayerPrefs.DeleteKey(ACCESS_TOKEN_KEY);
            PlayerPrefs.DeleteKey(REFRESH_TOKEN_KEY);
            PlayerPrefs.Save();
        }
    }
}
