namespace DistroFlow.Domain.Entities;

// Created only through Order.AddLine. Product details are a snapshot taken when the order was placed.
public class OrderLine
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; set; }

    public Guid OrderId { get; set; }

    public Guid ProductId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    // Billed units; free units from a scheme are on top of these.
    public int Quantity { get; set; }

    public int FreeQuantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal LineTotal { get; set; }

    public Guid? SchemeId { get; set; }
}
