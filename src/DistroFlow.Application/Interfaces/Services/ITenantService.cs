using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Tenants;

namespace DistroFlow.Application.Interfaces.Services;

// Always the caller's own distributor: the tenant comes from the token, never from the request.
public interface ITenantService
{
    Task<Result<TenantResponse>> GetCurrentAsync(CancellationToken cancellationToken = default);

    Task<Result<TenantResponse>> UpdateCurrentAsync(
        UpdateTenantRequest request,
        CancellationToken cancellationToken = default);
}
