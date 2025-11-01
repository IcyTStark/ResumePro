using System;
using Nukebox.Games.Playfab.Enum;
using Nukebox.Games.Playfab.Model;
using UnityEngine;
using static Nukebox.Games.Playfab.Interface.IAuthProvider;

namespace Nukebox.Games.Playfab.Interface
{
    /// <summary>
    /// Interface for authentication providers
    /// </summary>
    public interface IAuthProvider
    {
        /// <summary>
        /// Current authentication provider type
        /// </summary>
        AuthProvider ProviderType { get; }

        /// <summary>
        /// Check if user is currently authenticated
        /// </summary>
        bool IsAuthenticated { get; }

        /// <summary>
        /// Current PlayFab ID (if authenticated)
        /// </summary>
        string CurrentPlayFabId { get; }

        /// <summary>
        /// Login with this provider
        /// </summary>
        /// <param name="onComplete">Callback with result</param>
        void Login(Action<AuthResult> onComplete);

        /// <summary>
        /// Logout from current session
        /// </summary>
        void Logout();

        /// <summary>
        /// Check if this provider can be linked to current account
        /// </summary>
        /// <param name="targetProvider">Provider to link</param>
        /// <returns>True if linking is possible</returns>
        bool CanLinkTo(AuthProvider targetProvider);

        /// <summary>
        /// Link another account to current PlayFab account
        /// </summary>
        /// <param name="linkData">Account data to link</param>
        /// <param name="onComplete">Callback with result</param>
        void LinkAccount(LinkAccountData linkData, Action<AuthResult> onComplete);

        /// <summary>
        /// Event fired when authentication state changes
        /// </summary>
        event Action<AuthResult> OnAuthStateChanged;
    }
}
