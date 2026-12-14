using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Reports;

namespace DistroFlow.Application.Interfaces.Services;

public interface IReportService
{
    Task<PagedResult<OutstandingReportRow>> OutstandingAsync(PageRequest request, CancellationToken cancellationToken = default);

    Task<SalesReportResponse> SalesByProductAsync(SalesReportRequest request, CancellationToken cancellationToken = default);

    Task<WorkSummaryResponse> WorkSummaryAsync(CancellationToken cancellationToken = default);

    Task<MoneySummaryResponse> MoneySummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DailySalesResponse>> SalesTrendAsync(CancellationToken cancellationToken = default);
}
