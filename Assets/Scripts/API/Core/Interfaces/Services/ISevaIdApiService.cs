using Cysharp.Threading.Tasks;
using Nukebox.Games.API.Data.Requests.SevaId;
using Nukebox.Games.API.Data.Responses.SevaId;
using System.Threading;

namespace Nukebox.Games.API.Core.Interfaces.Services
{
    public interface ISevaIdApiService
    {
        UniTask<CustomerVerificationResponse> VerifyCustomer(VerifyCustomerRequest request, CancellationToken cancellationToken = default);
        UniTask<SendOTPResponse> SendOTP(SendOTPRequest request, CancellationToken cancellationToken = default);
        UniTask<VerifyOTPResponse> VerifyOTP(VerifyOTPRequest request, CancellationToken cancellationToken = default);
        UniTask<CustomerRegistrationResponse> RegisterCustomer(RegisterCustomerRequest request, CancellationToken cancellationToken = default);
    }
}
