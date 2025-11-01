using Nukebox.Games.API.Core.Models;

namespace Nukebox.Games.API.Core.Interfaces
{
    public interface IApiErrorHandler
    {
        void HandleError(ApiError error);
        bool ShouldRetry(ApiError error);
    }
}
