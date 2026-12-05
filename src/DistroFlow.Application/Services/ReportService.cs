using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Reports;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;

namespace DistroFlow.Application.Services;

public class ReportService : IReportService
{
    private readonly IReportRepository _reportRepository;

    public ReportService(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public async Task<PagedResult<OutstandingReportRow>> OutstandingAsync(
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var rows = await _reportRepository.ListBalancesAsync(DateTime.UtcNow, request.Page, request.PageSize, cancellationToken);

        return rows.Map(row => new OutstandingReportRow
        {
            RetailerId = row.RetailerId,
            Code = row.Code,
            Name = row.Name,
            UnbilledOrders = row.Balance.UnbilledOrders,
            Invoiced = row.Balance.Invoiced,
            Paid = row.Balance.Paid,
            Outstanding = row.Balance.Outstanding,
            Overdue = row.Balance.Overdue,
            CreditLimit = row.CreditLimit,
            AvailableCredit = row.CreditLimit - row.Balance.Outstanding
        });
    }
}
