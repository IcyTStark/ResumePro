using System;
using System.Collections.Generic;
using Nukebox.Games.Playfab.Model;

namespace Nukebox.Games.Playfab.Interface
{
    /// <summary>
    /// Interface for PlayFab cloud data operations
    /// </summary>
    public interface IPlayFabSyncService
    {
        /// <summary>
        /// Initialize the service
        /// </summary>
        /// <param name="onComplete">Callback when initialization is complete</param>
        void Initialize(Action<bool> onComplete = null);

        /// <summary>
        /// Check if user is logged in and service is ready
        /// </summary>
        bool IsReady { get; }

        /// <summary>
        /// Get user data for specific keys
        /// </summary>
        /// <param name="keys">Keys to retrieve</param>
        /// <param name="onComplete">Callback with result</param>
        void GetUserData(List<string> keys, Action<PlayFabResult<Dictionary<string, UserDataRecord>>> onComplete);

        /// <summary>
        /// Update user data for specific keys
        /// </summary>
        /// <param name="data">Key-value pairs to update</param>
        /// <param name="onComplete">Callback with result</param>
        void UpdateUserData(Dictionary<string, string> data, Action<PlayFabResult<bool>> onComplete);

        /// <summary>
        /// Event fired when login state changes
        /// </summary>
        event Action<bool> OnLoginStateChanged;
    }
}
