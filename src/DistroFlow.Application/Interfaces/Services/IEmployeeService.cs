using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Employees;

namespace DistroFlow.Application.Interfaces.Services;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeResponse>> ListAsync(PageRequest request, CancellationToken cancellationToken = default);

    Task<Result<EmployeeResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<EmployeeResponse>> InviteAsync(
        InviteEmployeeRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<EmployeeResponse>> UpdateAsync(
        Guid employeeId,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<EmployeeResponse>> ChangeRolesAsync(
        Guid employeeId,
        ChangeEmployeeRolesRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<EmployeeResponse>> DeactivateAsync(Guid employeeId, CancellationToken cancellationToken = default);

    Task<Result<EmployeeResponse>> ReactivateAsync(Guid employeeId, CancellationToken cancellationToken = default);

    Task<Result<EmployeeResponse>> AnonymiseAsync(Guid employeeId, CancellationToken cancellationToken = default);

    Task<Result> ResendInviteAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default);
}
