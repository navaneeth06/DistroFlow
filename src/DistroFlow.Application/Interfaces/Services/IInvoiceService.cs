using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Invoices;

namespace DistroFlow.Application.Interfaces.Services;

// Invoices are only created by dispatching an order, so this is read-only.
public interface IInvoiceService
{
    Task<PagedResult<InvoiceResponse>> ListAsync(InvoiceListRequest request, CancellationToken cancellationToken = default);

    Task<Result<InvoiceResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
