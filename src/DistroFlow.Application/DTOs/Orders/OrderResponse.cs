namespace DistroFlow.Application.DTOs.Orders;

public class OrderResponse
{
    public Guid Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public Guid RetailerId { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal Subtotal { get; set; }

    public decimal DiscountTotal { get; set; }

    public decimal Total { get; set; }

    public DateTime PlacedAtUtc { get; set; }
}

public class OrderDetailsResponse : OrderResponse
{
    public IReadOnlyList<OrderLineResponse> Lines { get; set; } = [];
}

public class OrderLineResponse
{
    public Guid ProductId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public int FreeQuantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal LineTotal { get; set; }

    public Guid? SchemeId { get; set; }
}
