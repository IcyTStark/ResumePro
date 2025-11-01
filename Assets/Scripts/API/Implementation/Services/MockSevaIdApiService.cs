using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nukebox.Games.API.Core.Exceptions;
using Nukebox.Games.API.Core.Interfaces.Services;
using Nukebox.Games.API.Core.Models.Enums;
using Nukebox.Games.API.Data.Requests.SevaId;
using Nukebox.Games.API.Data.Responses.SevaId;
using UnityEngine;

namespace Nukebox.Games.API.Implementation.Services
{
    public class MockSevaIdApiService : ISevaIdApiService
    {
        public async UniTask<CustomerVerificationResponse> VerifyCustomer(VerifyCustomerRequest request, CancellationToken cancellationToken = default)
        {
            await UniTask.Delay(1000, cancellationToken: cancellationToken); // Simulate network delay

            Debug.Log($"[Mock] VerifyCustomer called with mobile: {request.mobileNumber}");

            return new CustomerVerificationResponse
            {
                memberStatus = "NotRegistered",
                message = "OTP Sent successfully.",
                referenceId = "mock_reference_123",
                timestamp = DateTimeOffset.Now.ToUnixTimeMilliseconds()
            };
        }

        public async UniTask<SendOTPResponse> SendOTP(SendOTPRequest request, CancellationToken cancellationToken = default)
        {
            await UniTask.Delay(500, cancellationToken: cancellationToken);

            Debug.Log($"[Mock] SendOTP called for: {request.contactDetail}");

            return new SendOTPResponse
            {
                message = "OTP Sent successfully.",
                referenceId = "mock_otp_reference_456",
                timestamp = DateTimeOffset.Now.ToUnixTimeMilliseconds()
            };
        }

        public async UniTask<VerifyOTPResponse> VerifyOTP(VerifyOTPRequest request, CancellationToken cancellationToken = default)
        {
            await UniTask.Delay(1000, cancellationToken: cancellationToken);

            Debug.Log($"[Mock] VerifyOTP called with OTP: {request.otp}");

            // Simulate OTP validation
            if (request.otp == "123456" || request.otp == "000000") // Mock valid OTPs
            {
                return new VerifyOTPResponse
                {
                    message = "OTP Verified Successfully",
                    timestamp = DateTimeOffset.Now.ToUnixTimeMilliseconds(),
                    status = "success",
                    access_token = "mock_access_token_" + UnityEngine.Random.Range(1000, 9999),
                    refresh_token = "mock_refresh_token_" + UnityEngine.Random.Range(1000, 9999),
                    nbid = "mock_nbid_" + UnityEngine.Random.Range(100, 999)
                };
            }
            else
            {
                throw new ApiException("Invalid OTP", ErrorType.Validation, 400);
            }
        }

        public async UniTask<CustomerRegistrationResponse> RegisterCustomer(RegisterCustomerRequest request, CancellationToken cancellationToken = default)
        {
            await UniTask.Delay(2000, cancellationToken: cancellationToken);

            Debug.Log($"[Mock] RegisterCustomer called for: {request.firstName} {request.lastName}");

            return new CustomerRegistrationResponse
            {
                access_token = "mock_registration_token_" + UnityEngine.Random.Range(1000, 9999),
                token_type = "bearer",
                refresh_token = "mock_registration_refresh_" + UnityEngine.Random.Range(1000, 9999),
                scope = "read write trust",
                nbid = "mock_registered_nbid_" + UnityEngine.Random.Range(100, 999)
            };
        }
    }
}
