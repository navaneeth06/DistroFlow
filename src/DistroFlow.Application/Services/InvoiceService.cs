using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Invoices;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepository;

    public InvoiceService(IInvoiceRepository invoiceRepository)
    {
        _invoiceRepository = invoiceRepository;
    }

    public async Task<PagedResult<InvoiceResponse>> ListAsync(
        InvoiceListRequest request,
        CancellationToken cancellationToken = default)
    {
        var invoices = await _invoiceRepository.ListAsync(request.RetailerId, request.Page, request.PageSize, cancellationToken);
        return invoices.Map(MapToResponse);
    }

    public async Task<Result<InvoiceResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var invoice = await _invoiceRepository.GetByIdReadOnlyAsync(id, cancellationToken);
        if (invoice is null)
            return InvoiceErrors.NotFound;

        return MapToResponse(invoice);
    }

    private static InvoiceResponse MapToResponse(Invoice invoice) => new()
    {
        Id = invoice.Id,
        InvoiceNumber = invoice.InvoiceNumber,
        OrderId = invoice.OrderId,
        RetailerId = invoice.RetailerId,
        Amount = invoice.Amount,
        IssuedAtUtc = invoice.IssuedAtUtc,
        DueAtUtc = invoice.DueAtUtc
    };
}
