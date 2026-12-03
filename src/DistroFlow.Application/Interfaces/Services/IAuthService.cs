using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Auth;

namespace DistroFlow.Application.Interfaces.Services;

public interface IAuthService
{
    Task<Result<RegisterDistributorResponse>> RegisterDistributorAsync(
        RegisterDistributorRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<LoginResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> SetPasswordAsync(
        SetPasswordRequest request,
        CancellationToken cancellationToken = default);
}
