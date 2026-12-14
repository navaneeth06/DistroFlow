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

    // Every retailer's balance, for totals across the distributor.
    Task<IReadOnlyList<RetailerBalance>> ListAllBalancesAsync(DateTime utcNow, CancellationToken cancellationToken = default);

    // Invoices issued in [fromUtc, toUtc), oldest first.
    Task<IReadOnlyList<InvoicedAmount>> ListInvoicedAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    // Invoices issued in [fromUtc, toUtc).
    Task<decimal> SumInvoicedAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    // Orders waiting on each step, and active products with stockAvailable at or below lowStockAt.
    Task<WorkCounts> GetWorkCountsAsync(int lowStockAt, CancellationToken cancellationToken = default);

    // Those same low-stock products, least available first.
    Task<IReadOnlyList<LowStockProduct>> ListLowStockAsync(int lowStockAt, int take, CancellationToken cancellationToken = default);
}

public sealed record InvoicedAmount(DateTime IssuedAtUtc, decimal Amount);

public sealed record LowStockProduct(Guid ProductId, string Sku, string Name, int Available);

public sealed record WorkCounts(int AwaitingApproval, int AwaitingDispatch, int LowStock);

public sealed record ProductSalesRow(Guid ProductId, string Sku, string ProductName, int Quantity, int FreeQuantity, decimal Revenue);

public sealed record RetailerBalanceRow(Guid RetailerId, string Code, string Name, decimal CreditLimit, RetailerBalance Balance);
