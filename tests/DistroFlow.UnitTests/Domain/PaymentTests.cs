using DistroFlow.Domain.Entities;

namespace DistroFlow.UnitTests.Domain;

public class PaymentTests
{
    private static readonly Retailer Shop = new() { TenantId = Guid.NewGuid(), Code = "RET-1", Name = "Shop" };

    [Fact]
    public void Record_keeps_the_retailer_amount_and_date()
    {
        var now = DateTime.UtcNow;

        var payment = Payment.Record(Shop, 1_250.50m, new DateOnly(2026, 12, 5), "UPI-123", now);

        Assert.Equal(Shop.TenantId, payment.TenantId);
        Assert.Equal(Shop.Id, payment.RetailerId);
        Assert.Equal(1_250.50m, payment.Amount);
        Assert.Equal(new DateOnly(2026, 12, 5), payment.ReceivedOn);
        Assert.Equal("UPI-123", payment.Reference);
        Assert.Equal(now, payment.RecordedAtUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Amount_must_be_positive(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Payment.Record(Shop, amount, new DateOnly(2026, 12, 5), null, DateTime.UtcNow));
    }
}
