using DistroFlow.Domain.Entities;

namespace DistroFlow.UnitTests.Domain;

public class RetailerTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void New_retailer_has_no_credit()
    {
        Assert.Equal(0m, new Retailer().CreditLimit);
    }

    [Fact]
    public void SetCreditLimit_changes_the_limit_and_updated_time()
    {
        var retailer = new Retailer();

        retailer.SetCreditLimit(50_000.50m, Now);

        Assert.Equal(50_000.50m, retailer.CreditLimit);
        Assert.Equal(Now, retailer.UpdatedAtUtc);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("100.005")]
    public void SetCreditLimit_rejects_an_invalid_amount(string amount)
    {
        var retailer = new Retailer();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            retailer.SetCreditLimit(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), Now));
        Assert.Equal(0m, retailer.CreditLimit);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(365)]
    public void SetPaymentTerms_accepts_0_to_365_days(int days)
    {
        var retailer = new Retailer();

        retailer.SetPaymentTerms(days);

        Assert.Equal(days, retailer.PaymentTermsDays);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(366)]
    public void SetPaymentTerms_rejects_days_out_of_range(int days)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Retailer().SetPaymentTerms(days));
    }

    [Fact]
    public void SetOrderLink_replaces_the_previous_link()
    {
        var retailer = new Retailer();
        retailer.SetOrderLink("old-hash", Now);

        retailer.SetOrderLink("new-hash", Now.AddHours(1));

        Assert.Equal("new-hash", retailer.OrderLinkTokenHash);
        Assert.Equal(Now.AddHours(1), retailer.OrderLinkCreatedAtUtc);
    }

    [Fact]
    public void RevokeOrderLink_removes_the_link()
    {
        var retailer = new Retailer();
        retailer.SetOrderLink("hash", Now);

        retailer.RevokeOrderLink(Now.AddHours(1));

        Assert.Null(retailer.OrderLinkTokenHash);
        Assert.Null(retailer.OrderLinkCreatedAtUtc);
    }

    [Fact]
    public void Revoking_when_there_is_no_link_does_nothing()
    {
        var retailer = new Retailer();

        retailer.RevokeOrderLink(Now);

        Assert.Null(retailer.UpdatedAtUtc);
    }
}
