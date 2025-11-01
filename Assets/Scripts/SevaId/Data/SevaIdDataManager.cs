using Nukebox.Games.API.Data.Responses.SevaId;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

namespace Nukebox.Games.SevaId.Data
{
    public static class SevaIdDataManager
    {
        private static GameData GameData => SaveSystemHelper.GameData.Data;
        private static SevaIdData Data => GameData.SevaIdData;

        // Save Seva ID data after successful OTP verification
        public static void SaveSevaIdData(VerifyOTPResponse response)
        {
            Data.AccessToken = response.access_token ?? "";
            Data.RefreshToken = response.refresh_token ?? "";
            Data.NBID = response.nbid ?? "";
            Data.IsSevaIdCreated = true;

            SaveChanges();
            Debug.Log($"[DataManager] Seva ID data saved. NBID: {response.nbid}");
        }

        // Check if Seva ID is created
        public static bool IsSevaIdCreated()
        {
            return Data.IsSevaIdCreated;
        }

        // Get access token
        public static string GetAccessToken()
        {
            return Data.AccessToken ?? "";
        }

        // Get refresh token
        public static string GetRefreshToken()
        {
            return Data.RefreshToken ?? "";
        }

        // Get NBID
        public static string GetNBID()
        {
            return Data.NBID ?? "";
        }

        // Save player name
        public static void SavePlayerName(string playerName)
        {
            Data.PlayerName = playerName;
            SaveChanges();
            Debug.Log($"[DataManager] Player name saved: {playerName}");
        }

        // Get player name (returns default if not set)
        public static string GetPlayerName()
        {
            string savedName = Data.PlayerName;
            if (string.IsNullOrEmpty(savedName))
            {
                // Generate default name: DEVOTEE + last 5 digits of PlayFab ID
                string playfabId = GetPlayFabId();
                if (!string.IsNullOrEmpty(playfabId) && playfabId.Length >= 5)
                {
                    string last5Digits = playfabId.Substring(playfabId.Length - 5);
                    return $"DEVOTEE{last5Digits}";
                }
                return "DEVOTEE00000"; // fallback
            }
            return savedName;
        }

        // Save mobile number (for reference)
        public static void SaveMobileNumber(string mobileNumber)
        {
            Data.MobileNumber = mobileNumber;
            SaveChanges();
        }

        // Get saved mobile number
        public static string GetMobileNumber()
        {
            return Data.MobileNumber ?? "";
        }

        // Save WhatsApp updates preference
        public static void SaveWhatsAppUpdatesPreference(bool enabled)
        {
            Data.WhatsAppUpdates = enabled;
            SaveChanges();
        }

        // Get WhatsApp updates preference
        public static bool GetWhatsAppUpdatesPreference()
        {
            return Data.WhatsAppUpdates;
        }

        // Get PlayFab ID
        private static string GetPlayFabId()
        {
            // Option 1: If you have PlayFab SDK integrated
#if PLAYFAB_SDK
            return PlayFab.ClientModels.PlayFabSettings.staticPlayer?.PlayFabId ?? "";
#else
            // Option 2: Get from SevaIdData
            return Data.PlayFabId ?? "";
#endif
        }

        // Set PlayFab ID (call this after PlayFab login)
        public static void SetPlayFabId(string playfabId)
        {
            Data.PlayFabId = playfabId;
            SaveChanges();
        }

        // Check if user has valid authentication
        public static bool IsAuthenticated()
        {
            return !string.IsNullOrEmpty(GetAccessToken()) && IsSevaIdCreated();
        }

        // Get user info summary
        public static PlayerSummary GetPlayerSummary()
        {
            return new PlayerSummary
            {
                IsSevaIdCreated = IsSevaIdCreated(),
                PlayerName = GetPlayerName(),
                MobileNumber = GetMobileNumber(),
                NBID = GetNBID(),
                PlayFabId = GetPlayFabId(),
                IsAuthenticated = IsAuthenticated(),
                WhatsAppUpdates = GetWhatsAppUpdatesPreference()
            };
        }

        // Clear all Seva ID data (for logout)
        public static void ClearSevaIdData()
        {
            Data.AccessToken = "";
            Data.RefreshToken = "";
            Data.NBID = "";
            Data.IsSevaIdCreated = false;
            Data.MobileNumber = "";
            Data.WhatsAppUpdates = false;
            Data.PlayerName = "";
            Data.PlayFabId = "";

            SaveChanges();
            Debug.Log("[DataManager] All Seva ID data cleared");
        }

        // Update tokens (for token refresh)
        public static void UpdateTokens(string accessToken, string refreshToken)
        {
            Data.AccessToken = accessToken;
            Data.RefreshToken = refreshToken;
            SaveChanges();

            Debug.Log("[DataManager] Tokens updated");
        }

        // Helper method to save changes
        private static void SaveChanges()
        {
            SaveSystemHelper.GameData.Data = GameData;
        }
    }
}