using DistroFlow.Application.DTOs.Common;

namespace DistroFlow.Application.DTOs.Payments;

// ?retailerId=...&page=1
public class PaymentListRequest : PageRequest
{
    public Guid? RetailerId { get; set; }
}
