using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Schemes;

namespace DistroFlow.Application.Interfaces.Services;

public interface ISchemeService
{
    Task<PagedResult<SchemeResponse>> ListAsync(PageRequest request, CancellationToken cancellationToken = default);

    Task<Result<SchemeResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<SchemeResponse>> CreateAsync(SchemeRequest request, CancellationToken cancellationToken = default);

    Task<Result<SchemeResponse>> UpdateAsync(
        Guid id,
        SchemeRequest request,
        CancellationToken cancellationToken = default);
}
