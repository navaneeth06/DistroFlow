using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;
using DistroFlow.Domain.Pricing;

namespace DistroFlow.UnitTests.Domain;

public class InvoiceTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Issue_copies_the_order_and_sets_the_due_date_from_payment_terms()
    {
        var order = DispatchedOrder();

        var invoice = Invoice.Issue(order, 42, "DT", 30, Now);

        Assert.Equal("DT-000042", invoice.InvoiceNumber);
        Assert.Equal(42, invoice.Number);
        Assert.Equal(order.Id, invoice.OrderId);
        Assert.Equal(order.RetailerId, invoice.RetailerId);
        Assert.Equal(order.TenantId, invoice.TenantId);
        Assert.Equal(640m, invoice.Amount);
        Assert.Equal(Now, invoice.IssuedAtUtc);
        Assert.Equal(Now.AddDays(30), invoice.DueAtUtc);
    }

    [Theory]
    [InlineData(OrderStatus.Placed)]
    [InlineData(OrderStatus.Approved)]
    [InlineData(OrderStatus.Cancelled)]
    public void Only_a_dispatched_order_can_be_invoiced(OrderStatus status)
    {
        var order = OrderWithLine();
        if (status != OrderStatus.Placed)
            order.MoveTo(status);

        Assert.Throws<InvalidOperationException>(() => Invoice.Issue(order, 1, "INV", 30, Now));
    }

    private static Order DispatchedOrder()
    {
        var order = OrderWithLine();
        order.MoveTo(OrderStatus.Approved);
        order.MoveTo(OrderStatus.Dispatched);
        return order;
    }

    private static Order OrderWithLine()
    {
        var order = new Order { TenantId = Guid.NewGuid(), RetailerId = Guid.NewGuid() };
        var soap = new Product { Sku = "SOAP", Name = "Soap", Unit = ProductUnits.Piece };
        order.AddLine(soap, 20, 32m, SchemeBenefit.None);
        return order;
    }
}
