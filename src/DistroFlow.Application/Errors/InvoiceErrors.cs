using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class InvoiceErrors
{
    public static readonly Error NotFound = Error.NotFound("Invoice not found.");
}
