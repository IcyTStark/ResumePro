using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Threading;
using Nukebox.Games.API.Core.Interfaces;
using Nukebox.Games.API.Core.Models;
using UnityEngine;
using Nukebox.Games.API.Core.Models.Enums;

namespace Nukebox.Games.API.Extensions.Decorators
{
    public class CachedHttpClient : IHttpClient
    {
        private readonly IHttpClient innerClient;
        private readonly Dictionary<string, CacheEntry> cache = new Dictionary<string, CacheEntry>();
        private readonly float cacheExpiryTime = 300f; // 5 minutes

        public CachedHttpClient(IHttpClient innerClient)
        {
            this.innerClient = innerClient;
        }

        public async UniTask<ApiResponse<TResponse>> SendRequest<TRequest, TResponse>(
            ApiRequest<TRequest> request,
            CancellationToken cancellationToken = default)
            where TRequest : class where TResponse : class
        {
            // Only cache GET requests
            if (request.Method == HttpMethod.GET)
            {
                string cacheKey = GenerateCacheKey(request);

                if (cache.TryGetValue(cacheKey, out var cachedEntry) && !cachedEntry.IsExpired)
                {
                    Debug.Log($"[Cache] Cache hit for: {cacheKey}");
                    return new ApiResponse<TResponse>
                    {
                        Data = cachedEntry.Data as TResponse,
                        StatusCode = 200
                    };
                }
            }

            // Forward to inner client
            var response = await innerClient.SendRequest<TRequest, TResponse>(request, cancellationToken);

            // Cache GET responses
            if (request.Method == HttpMethod.GET && response.IsSuccess)
            {
                string cacheKey = GenerateCacheKey(request);
                cache[cacheKey] = new CacheEntry(response.Data, Time.time + cacheExpiryTime);
                Debug.Log($"[Cache] Cached response for: {cacheKey}");
            }

            return response;
        }

        private string GenerateCacheKey<T>(ApiRequest<T> request) where T : class
        {
            return $"{request.Endpoint}_{request.Method}";
        }

        private class CacheEntry
        {
            public object Data { get; }
            public float ExpiryTime { get; }
            public bool IsExpired => Time.time > ExpiryTime;

            public CacheEntry(object data, float expiryTime)
            {
                Data = data;
                ExpiryTime = expiryTime;
            }
        }
    }
}
