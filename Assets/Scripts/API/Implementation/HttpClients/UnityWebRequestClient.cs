using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nukebox.Games.API.Core.Base;
using Nukebox.Games.API.Core.Exceptions;
using Nukebox.Games.API.Core.Interfaces;
using Nukebox.Games.API.Core.Models;
using Nukebox.Games.API.Core.Models.Enums;
using UnityEngine;

namespace Nukebox.Games.API.Implementation.HttpClients
{
    public class UnityWebRequestClient : BaseHttpClient
    {
        public UnityWebRequestClient(
       IApiConfig config,
       ISerializer serializer,
       IAuthenticationProvider authProvider,
       IApiErrorHandler errorHandler)
       : base(config, serializer, authProvider, errorHandler) { }

        public override async UniTask<ApiResponse<TResponse>> SendRequest<TRequest, TResponse>(
            ApiRequest<TRequest> request,
            CancellationToken cancellationToken = default)
        {
            return await SendRequestWithRetry<TRequest, TResponse>(request, config.MaxRetryAttempts, cancellationToken);
        }

        private async UniTask<ApiResponse<TResponse>> SendRequestWithRetry<TRequest, TResponse>(
    ApiRequest<TRequest> request,
    int attemptsLeft,
    CancellationToken cancellationToken)
    where TRequest : class
    where TResponse : class
        {
            string url = $"{config.BaseUrl.TrimEnd('/')}/{request.Endpoint.TrimStart('/')}";
            string jsonData = request.Data != null ? serializer.Serialize(request.Data) : null;

            Debug.Log($"[SevaIdManager] Sending request to: {url}");
            if (!string.IsNullOrEmpty(jsonData))
                Debug.Log($"[SevaIdManager] Request body: {jsonData}");

            using (var webRequest = CreateWebRequest(url, request.Method, jsonData))
            {
                try
                {
                    // Set headers
                    var headers = BuildHeaders(request);
                    foreach (var header in headers)
                    {
                        webRequest.SetRequestHeader(header.Key, header.Value);
                        Debug.Log($"[SevaIdManager] Header: {header.Key} = {header.Value}");
                    }

                    // Set timeout
                    float timeout = request.TimeoutOverride ?? config.RequestTimeout;
                    webRequest.timeout = Mathf.RoundToInt(timeout);
                    Debug.Log($"[SevaIdManager] Timeout set to: {webRequest.timeout} seconds");

                    // Send request with UniTask
                    await webRequest.SendWebRequest().ToUniTask(cancellationToken: cancellationToken);

                    if (webRequest.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                    {
                        Debug.Log($"[SevaIdManager] Request successful: {(int)webRequest.responseCode}");

                        try
                        {
                            var responseData = string.IsNullOrEmpty(webRequest.downloadHandler.text) ?
                                default(TResponse) :
                                serializer.Deserialize<TResponse>(webRequest.downloadHandler.text);

                            Debug.Log($"[SevaIdManager] Response data: {webRequest.downloadHandler.text}");

                            return new ApiResponse<TResponse>
                            {
                                Data = responseData,
                                StatusCode = (int)webRequest.responseCode
                            };
                        }
                        catch (Exception ex)
                        {
                            var exception = CreateApiException("Response parsing failed", ErrorType.Unknown, (int)webRequest.responseCode, ex);
                            errorHandler.HandleError(ConvertToApiError(exception));
                            Debug.LogError($"[SevaIdManager] Response parsing error: {ex}");
                            throw exception;
                        }
                    }
                    else
                    {
                        var exception = CreateApiExceptionFromWebRequest(webRequest);
                        Debug.LogError($"[SevaIdManager] Request failed: {webRequest.error} (Code {(int)webRequest.responseCode})");

                        // Retry logic
                        if (attemptsLeft > 1 && errorHandler.ShouldRetry(ConvertToApiError(exception)))
                        {
                            float retryDelay = CalculateRetryDelay(config.MaxRetryAttempts - attemptsLeft);
                            Debug.Log($"[SevaIdManager] Retrying in {retryDelay} seconds, attempts left: {attemptsLeft - 1}");
                            await UniTask.Delay(TimeSpan.FromSeconds(retryDelay), cancellationToken: cancellationToken);
                            return await SendRequestWithRetry<TRequest, TResponse>(request, attemptsLeft - 1, cancellationToken);
                        }
                        else
                        {
                            errorHandler.HandleError(ConvertToApiError(exception));
                            throw exception;
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // Handle cancellation gracefully
                    Debug.LogWarning($"[SevaIdManager] Request cancelled: {url}");
                    throw;
                }
            }
        }

        private UnityEngine.Networking.UnityWebRequest CreateWebRequest(string url, HttpMethod method, string jsonData)
        {
            return method switch
            {
                HttpMethod.GET => UnityEngine.Networking.UnityWebRequest.Get(url),
                HttpMethod.POST => UnityEngine.Networking.UnityWebRequest.Post(url, jsonData, "application/json"),
                HttpMethod.PUT => UnityEngine.Networking.UnityWebRequest.Put(url, jsonData),
                HttpMethod.DELETE => UnityEngine.Networking.UnityWebRequest.Delete(url),
                _ => throw new NotSupportedException($"HTTP method {method} is not supported")
            };
        }

        private ApiException CreateApiExceptionFromWebRequest(UnityEngine.Networking.UnityWebRequest webRequest)
        {
            ErrorType errorType = webRequest.result switch
            {
                UnityEngine.Networking.UnityWebRequest.Result.ConnectionError => ErrorType.Network,
                UnityEngine.Networking.UnityWebRequest.Result.DataProcessingError => ErrorType.Unknown,
                UnityEngine.Networking.UnityWebRequest.Result.ProtocolError => DetermineProtocolErrorType((int)webRequest.responseCode),
                _ => ErrorType.Unknown
            };

            return CreateApiException(webRequest.error, errorType, (int)webRequest.responseCode);
        }

        private ErrorType DetermineProtocolErrorType(int statusCode)
        {
            return statusCode switch
            {
                401 or 403 => ErrorType.Authentication,
                400 or 422 => ErrorType.Validation,
                >= 500 => ErrorType.Server,
                _ => ErrorType.Unknown
            };
        }

        private float CalculateRetryDelay(int attemptNumber)
        {
            return Mathf.Pow(2, attemptNumber); // Exponential backoff
        }

        private ApiError ConvertToApiError(ApiException exception)
        {
            return new ApiError
            {
                Message = exception.Message,
                Type = exception.Type,
                StatusCode = exception.StatusCode,
                InnerException = exception
            };
        }
    }
}
