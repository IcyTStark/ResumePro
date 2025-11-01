using System.Threading;
using Cysharp.Threading.Tasks;
using Nukebox.Games.API.Core.Exceptions;
using Nukebox.Games.API.Core.Interfaces;
using Nukebox.Games.API.Core.Interfaces.Services;
using Nukebox.Games.API.Core.Models;
using Nukebox.Games.API.Core.Models.Enums;
using Nukebox.Games.API.Data.Requests.SevaId;
using Nukebox.Games.API.Data.Responses.SevaId;
using UnityEngine;

namespace Nukebox.Games.API.Implementation.Services
{
    public class SevaIdApiService : ISevaIdApiService
    {
        private readonly IHttpClient httpClient;

        // API Endpoints
        private const string VERIFY_CUSTOMER_ENDPOINT = "/api/ns/customer/affiliatenb/unsec/v1/verify";
        //private const string VERIFY_CUSTOMER_ENDPOINT = "api/nscustomer/affiliatenb/unsec/customer/v1/verify";
        private const string SEND_OTP_ENDPOINT = "api/ns/customer/affiliatenb/unsec/v2/sendOtp";
        private const string VERIFY_OTP_ENDPOINT = "api/ns/customer/affiliatenb/unsec/v2/verifyOtp";
        private const string REGISTER_CUSTOMER_ENDPOINT = "api/ns/customer/affiliatenb/unsec/v4/register";

        public SevaIdApiService(IHttpClient httpClient)
        {
            this.httpClient = httpClient;
        }

        public async UniTask<CustomerVerificationResponse> VerifyCustomer(VerifyCustomerRequest request, CancellationToken cancellationToken = default)
        {
            var apiRequest = new ApiRequest<VerifyCustomerRequest>
            {
                Endpoint = VERIFY_CUSTOMER_ENDPOINT,
                Method = HttpMethod.POST,
                Data = request
            };

            try
            {
                var response = await httpClient.SendRequest<VerifyCustomerRequest, CustomerVerificationResponse>(apiRequest, cancellationToken);
                return response.Data;
            }
            catch (ApiException ex)
            {
                Debug.LogError($"[API] VerifyCustomer failed: {ex.Message}");
                throw;
            }
        }

        public async UniTask<SendOTPResponse> SendOTP(SendOTPRequest request, CancellationToken cancellationToken = default)
        {
            var apiRequest = new ApiRequest<SendOTPRequest>
            {
                Endpoint = SEND_OTP_ENDPOINT,
                Method = HttpMethod.POST,
                Data = request
            };

            try
            {
                var response = await httpClient.SendRequest<SendOTPRequest, SendOTPResponse>(apiRequest, cancellationToken);
                return response.Data;
            }
            catch (ApiException ex)
            {
                Debug.LogError($"[API] SendOTP failed: {ex.Message}");
                throw;
            }
        }

        public async UniTask<VerifyOTPResponse> VerifyOTP(VerifyOTPRequest request, CancellationToken cancellationToken = default)
        {
            var apiRequest = new ApiRequest<VerifyOTPRequest>
            {
                Endpoint = VERIFY_OTP_ENDPOINT,
                Method = HttpMethod.POST,
                Data = request
            };

            try
            {
                var response = await httpClient.SendRequest<VerifyOTPRequest, VerifyOTPResponse>(apiRequest, cancellationToken);
                return response.Data;
            }
            catch (ApiException ex)
            {
                Debug.LogError($"[API] VerifyOTP failed: {ex.Message}");
                throw;
            }
        }

        public async UniTask<CustomerRegistrationResponse> RegisterCustomer(RegisterCustomerRequest request, CancellationToken cancellationToken = default)
        {
            var apiRequest = new ApiRequest<RegisterCustomerRequest>
            {
                Endpoint = REGISTER_CUSTOMER_ENDPOINT,
                Method = HttpMethod.POST,
                Data = request
            };

            try
            {
                var response = await httpClient.SendRequest<RegisterCustomerRequest, CustomerRegistrationResponse>(apiRequest, cancellationToken);
                return response.Data;
            }
            catch (ApiException ex)
            {
                Debug.LogError($"[API] RegisterCustomer failed: {ex.Message}");
                throw;
            }
        }
    }
}
