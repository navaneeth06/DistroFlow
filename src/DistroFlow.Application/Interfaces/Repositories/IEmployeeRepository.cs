using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IEmployeeRepository
{
    void Add(Employee employee);

    Task<IReadOnlyList<Employee>> ListAsync(
        CancellationToken cancellationToken = default);

    // Tracked, for changes saved with IUnitOfWork.
    Task<Employee?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Employee?> GetByIdReadOnlyAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    // Login only: searches all tenants, because no tenant is known before login.
    Task<Employee?> GetForLoginByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
