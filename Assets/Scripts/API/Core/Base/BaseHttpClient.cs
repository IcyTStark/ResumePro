using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Nukebox.Games.API.Core.Interfaces;
using System.Threading;
using Nukebox.Games.API.Core.Models;
using Nukebox.Games.API.Core.Models.Enums;
using Nukebox.Games.API.Core.Exceptions;

namespace Nukebox.Games.API.Core.Base
{
    public abstract class BaseHttpClient : IHttpClient
    {
        protected readonly IApiConfig config;
        protected readonly ISerializer serializer;
        protected readonly IAuthenticationProvider authProvider;
        protected readonly IApiErrorHandler errorHandler;

        protected BaseHttpClient(
            IApiConfig config,
            ISerializer serializer,
            IAuthenticationProvider authProvider,
            IApiErrorHandler errorHandler)
        {
            this.config = config;
            this.serializer = serializer;
            this.authProvider = authProvider;
            this.errorHandler = errorHandler;
        }

        public abstract UniTask<ApiResponse<TResponse>> SendRequest<TRequest, TResponse>(
         ApiRequest<TRequest> request,
         CancellationToken cancellationToken = default
     ) where TRequest : class where TResponse : class;

        protected virtual Dictionary<string, string> BuildHeaders<T>(ApiRequest<T> request) where T : class
        {
            var headers = new Dictionary<string, string>(config.DefaultHeaders);

            // Add auth headers
            foreach (var authHeader in authProvider.GetAuthHeaders())
            {
                headers[authHeader.Key] = authHeader.Value;
            }

            // Add custom headers
            foreach (var customHeader in request?.Headers)
            {
                headers[customHeader.Key] = customHeader.Value;
            }

            return headers;
        }

        protected virtual ApiException CreateApiException(string message, ErrorType type, int statusCode = 0, Exception innerException = null)
        {
            return new ApiException(message, type, statusCode, innerException);
        }
    }
}
