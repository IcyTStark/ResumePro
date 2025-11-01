using Cysharp.Threading.Tasks;
using Nukebox.Games.API.Core.Models;
using System.Threading;

namespace Nukebox.Games.API.Core.Interfaces
{
    public interface IHttpClient
    {
        UniTask<ApiResponse<TResponse>> SendRequest<TRequest, TResponse>(
        ApiRequest<TRequest> request,
        CancellationToken cancellationToken = default
    ) where TRequest : class where TResponse : class;
    }
}
