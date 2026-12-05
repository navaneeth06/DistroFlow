using DistroFlow.Application.Common;
using DistroFlow.Domain.Billing;

namespace DistroFlow.Application.Interfaces.Repositories;

// Read-only queries across orders, invoices and payments.
public interface IReportRepository
{
    // Every retailer, most owed first.
    Task<PagedResult<RetailerBalanceRow>> ListBalancesAsync(
        DateTime utcNow,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

public sealed record RetailerBalanceRow(Guid RetailerId, string Code, string Name, decimal CreditLimit, RetailerBalance Balance);
