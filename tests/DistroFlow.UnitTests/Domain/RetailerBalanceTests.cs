using DistroFlow.Domain.Billing;

namespace DistroFlow.UnitTests.Domain;

public class RetailerBalanceTests
{
    [Fact]
    public void Outstanding_is_open_orders_plus_invoices_minus_payments()
    {
        var balance = new RetailerBalance(UnbilledOrders: 300m, Invoiced: 1_000m, Paid: 400m, InvoicedPastDue: 0m);

        Assert.Equal(900m, balance.Outstanding);
    }

    [Fact]
    public void Paying_more_than_owed_leaves_an_advance()
    {
        var balance = new RetailerBalance(0m, 500m, 700m, 500m);

        Assert.Equal(-200m, balance.Outstanding);
        Assert.Equal(0m, balance.Overdue);
    }

    [Theory]
    [InlineData(600, 0, 600)]   // nothing paid: all past-due is overdue
    [InlineData(600, 250, 350)] // payments clear past-due invoices first
    [InlineData(600, 600, 0)]
    [InlineData(600, 900, 0)]   // paid past the past-due ones: nothing overdue
    [InlineData(0, 0, 0)]       // nothing due yet
    public void Overdue_is_past_due_invoices_not_yet_covered_by_payments(decimal pastDue, decimal paid, decimal overdue)
    {
        var balance = new RetailerBalance(0m, 1_000m, paid, pastDue);

        Assert.Equal(overdue, balance.Overdue);
    }
}
