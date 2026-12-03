using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AppDbContext _dbContext;

    public EmployeeRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Employee employee)
    {
        _dbContext.Employees.Add(employee);
    }

    public Task<PagedResult<Employee>> ListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        _dbContext.Employees
            .AsNoTracking()
            .OrderBy(e => e.FullName)
            .ThenBy(e => e.Id)
            .ToPagedResultAsync(page, pageSize, cancellationToken);

    public async Task<Employee?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<Employee?> GetByIdReadOnlyAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<Employee?> GetForLoginByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            // No tenant exists before login. Safe: the user id comes from a successful password check.
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.UserId == userId, cancellationToken);
    }
}
