namespace DistroFlow.Application.DTOs.Reports;

public class SalesReportResponse
{
    public DateOnly From { get; set; }

    public DateOnly To { get; set; }

    // Highest revenue first.
    public IReadOnlyList<SalesReportRow> Rows { get; set; } = [];
}

public class SalesReportRow
{
    public Guid ProductId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public int FreeQuantity { get; set; }

    // After scheme discounts.
    public decimal Revenue { get; set; }
}
