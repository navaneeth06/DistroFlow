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

    // Order lines of invoices issued in [fromUtc, toUtc), one row per product, highest revenue first.
    Task<IReadOnlyList<ProductSalesRow>> ListSalesByProductAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);
}

public sealed record ProductSalesRow(Guid ProductId, string Sku, string ProductName, int Quantity, int FreeQuantity, decimal Revenue);

public sealed record RetailerBalanceRow(Guid RetailerId, string Code, string Name, decimal CreditLimit, RetailerBalance Balance);
