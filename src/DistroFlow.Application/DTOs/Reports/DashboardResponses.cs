namespace DistroFlow.Application.DTOs.Reports;

public class WorkSummaryResponse
{
    public int AwaitingApproval { get; set; }

    public int AwaitingDispatch { get; set; }

    public int LowStock { get; set; }

    // Products at or below this many available count as low.
    public int LowStockAt { get; set; }

    // The first few of them, least available first.
    public IReadOnlyList<LowStockProductResponse> LowStockProducts { get; set; } = [];
}

public class LowStockProductResponse
{
    public Guid ProductId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int Available { get; set; }
}

public class DailySalesResponse
{
    public DateOnly Day { get; set; }

    public decimal Amount { get; set; }
}

public class MoneySummaryResponse
{
    public decimal Outstanding { get; set; }

    public decimal Overdue { get; set; }

    // Invoiced since the 1st of this month, in the distributor's time zone.
    public decimal SalesThisMonth { get; set; }
}
