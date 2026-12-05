using DistroFlow.Application.DTOs.Common;

namespace DistroFlow.Application.DTOs.Invoices;

// ?retailerId=...&page=1
public class InvoiceListRequest : PageRequest
{
    public Guid? RetailerId { get; set; }
}
