using Nukebox.Games.API.Core.Interfaces;
using Nukebox.Games.API.Core.Models;
using Nukebox.Games.API.Core.Models.Enums;
using UnityEngine;

namespace Nukebox.Games.API.Implementation.ErrorHandling
{
    public class DefaultApiErrorHandler : IApiErrorHandler
    {
        public void HandleError(ApiError error)
        {
            Debug.LogError($"API Error: {error.Type} - {error.Message}");

            switch (error.Type)
            {
                case ErrorType.Network:
                    // Show network error message to user
                    break;
                case ErrorType.Authentication:
                    // Handle auth errors, maybe redirect to login
                    break;
                case ErrorType.Validation:
                    // Show validation errors to user
                    break;
                default:
                    // Generic error handling
                    break;
            }
        }

        public bool ShouldRetry(ApiError error)
        {
            return error.Type == ErrorType.Network || error.Type == ErrorType.Timeout;
        }
    }
}
