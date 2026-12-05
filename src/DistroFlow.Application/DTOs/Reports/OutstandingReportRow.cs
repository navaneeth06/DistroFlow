namespace DistroFlow.Application.DTOs.Reports;

public class OutstandingReportRow
{
    public Guid RetailerId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public decimal UnbilledOrders { get; set; }

    public decimal Invoiced { get; set; }

    public decimal Paid { get; set; }

    public decimal Outstanding { get; set; }

    public decimal Overdue { get; set; }

    public decimal CreditLimit { get; set; }

    public decimal AvailableCredit { get; set; }
}
