using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;
using DistroFlow.Domain.Pricing;

namespace DistroFlow.UnitTests.Domain;

public class OrderTests
{
    private static readonly Product Soap = new() { Sku = "SOAP-100G", Name = "Lux Soap 100g", Unit = ProductUnits.Piece };
    private static readonly Product Oil = new() { Sku = "OIL-1L", Name = "Sunflower Oil 1L", Unit = ProductUnits.Litre };

    [Fact]
    public void New_order_is_placed_with_zero_totals()
    {
        var order = new Order();

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(0m, order.Total);
    }

    [Fact]
    public void AddLine_copies_the_product_and_price_onto_the_line()
    {
        var order = new Order { TenantId = Guid.NewGuid() };
        var schemeId = Guid.NewGuid();

        var line = order.AddLine(Soap, 25, 32m, new SchemeBenefit(schemeId, 2, 0m));

        Assert.Equal(order.TenantId, line.TenantId);
        Assert.Equal(order.Id, line.OrderId);
        Assert.Equal(Soap.Id, line.ProductId);
        Assert.Equal("SOAP-100G", line.Sku);
        Assert.Equal("Lux Soap 100g", line.ProductName);
        Assert.Equal(ProductUnits.Piece, line.Unit);
        Assert.Equal(25, line.Quantity);
        Assert.Equal(2, line.FreeQuantity);
        Assert.Equal(32m, line.UnitPrice);
        Assert.Equal(800m, line.LineTotal);
        Assert.Equal(schemeId, line.SchemeId);
    }

    [Fact]
    public void Totals_add_up_lines_and_subtract_discounts()
    {
        var order = new Order();

        order.AddLine(Soap, 25, 32m, new SchemeBenefit(Guid.NewGuid(), 2, 0m));   // 800, free goods only
        order.AddLine(Oil, 50, 150m, new SchemeBenefit(Guid.NewGuid(), 0, 375m)); // 7500 - 375

        Assert.Equal(8_300m, order.Subtotal);
        Assert.Equal(375m, order.DiscountTotal);
        Assert.Equal(7_925m, order.Total);
        Assert.Equal(7_125m, order.Lines.Single(l => l.ProductId == Oil.Id).LineTotal);
    }

    [Fact]
    public void Same_product_cannot_be_added_twice()
    {
        var order = new Order();
        order.AddLine(Soap, 1, 32m, SchemeBenefit.None);

        Assert.Throws<InvalidOperationException>(() => order.AddLine(Soap, 1, 32m, SchemeBenefit.None));
    }

    [Theory]
    [InlineData(0, "32")]
    [InlineData(1, "0")]
    public void Invalid_quantity_or_price_is_rejected(int quantity, string unitPrice)
    {
        var price = decimal.Parse(unitPrice, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() => new Order().AddLine(Soap, quantity, price, SchemeBenefit.None));
    }

    [Fact]
    public void Discount_larger_than_the_line_is_rejected()
    {
        var order = new Order();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            order.AddLine(Soap, 1, 32m, new SchemeBenefit(Guid.NewGuid(), 0, 32.01m)));
        Assert.Empty(order.Lines);
        Assert.Equal(0m, order.Total);
    }

    [Fact]
    public void A_full_discount_makes_the_line_free()
    {
        var order = new Order();

        order.AddLine(Soap, 10, 32m, new SchemeBenefit(Guid.NewGuid(), 0, 320m));

        Assert.Equal(0m, order.Total);
    }

    [Theory]
    [InlineData(new OrderStatus[0], OrderStatus.Approved)]
    [InlineData(new OrderStatus[0], OrderStatus.Cancelled)]
    [InlineData(new[] { OrderStatus.Approved }, OrderStatus.Dispatched)]
    [InlineData(new[] { OrderStatus.Approved }, OrderStatus.Cancelled)]
    [InlineData(new[] { OrderStatus.Approved, OrderStatus.Dispatched }, OrderStatus.Delivered)]
    public void Allowed_moves_change_the_status(OrderStatus[] path, OrderStatus next)
    {
        var order = OrderAfter(path);

        order.MoveTo(next);

        Assert.Equal(next, order.Status);
    }

    [Theory]
    [InlineData(new OrderStatus[0], OrderStatus.Dispatched)]
    [InlineData(new OrderStatus[0], OrderStatus.Delivered)]
    [InlineData(new OrderStatus[0], OrderStatus.Placed)]
    [InlineData(new[] { OrderStatus.Approved }, OrderStatus.Delivered)]
    [InlineData(new[] { OrderStatus.Approved, OrderStatus.Dispatched }, OrderStatus.Cancelled)]
    [InlineData(new[] { OrderStatus.Approved, OrderStatus.Dispatched, OrderStatus.Delivered }, OrderStatus.Cancelled)]
    [InlineData(new[] { OrderStatus.Cancelled }, OrderStatus.Approved)]
    public void Other_moves_are_rejected_and_leave_the_status_alone(OrderStatus[] path, OrderStatus next)
    {
        var order = OrderAfter(path);
        var before = order.Status;

        Assert.False(order.CanMoveTo(next));
        Assert.Throws<InvalidOperationException>(() => order.MoveTo(next));
        Assert.Equal(before, order.Status);
    }

    private static Order OrderAfter(OrderStatus[] path)
    {
        var order = new Order();
        foreach (var status in path)
            order.MoveTo(status);
        return order;
    }
}
