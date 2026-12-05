namespace DistroFlow.Application.DTOs.Retailers;

public class RetailerBalanceResponse
{
    // Placed or approved, not invoiced yet.
    public decimal UnbilledOrders { get; set; }

    public decimal Invoiced { get; set; }

    public decimal Paid { get; set; }

    // Negative when the retailer has paid in advance.
    public decimal Outstanding { get; set; }

    public decimal Overdue { get; set; }

    public decimal CreditLimit { get; set; }

    public decimal AvailableCredit { get; set; }
}
