using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;

namespace DistroFlow.UnitTests.Domain;

public class SchemeTests
{
    private static readonly DateTime Dec1 = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Jan1 = new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void SetBuyXGetYFree_sets_only_its_own_fields()
    {
        var scheme = new Scheme();
        scheme.SetVolumeDiscount(50, 5m);

        scheme.SetBuyXGetYFree(10, 1);

        Assert.Equal(SchemeTypes.BuyXGetYFree, scheme.Type);
        Assert.Equal(10, scheme.BuyQuantity);
        Assert.Equal(1, scheme.FreeQuantity);
        Assert.Null(scheme.MinQuantity);
        Assert.Null(scheme.DiscountPercent);
    }

    [Fact]
    public void SetVolumeDiscount_sets_only_its_own_fields()
    {
        var scheme = new Scheme();
        scheme.SetBuyXGetYFree(10, 1);

        scheme.SetVolumeDiscount(50, 5.5m);

        Assert.Equal(SchemeTypes.VolumeDiscount, scheme.Type);
        Assert.Equal(50, scheme.MinQuantity);
        Assert.Equal(5.5m, scheme.DiscountPercent);
        Assert.Null(scheme.BuyQuantity);
        Assert.Null(scheme.FreeQuantity);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(10, 0)]
    public void SetBuyXGetYFree_rejects_quantities_below_1(int buy, int free)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Scheme().SetBuyXGetYFree(buy, free));
    }

    [Theory]
    [InlineData(0, "5")]
    [InlineData(50, "0")]
    [InlineData(50, "100.01")]
    [InlineData(50, "5.555")]
    public void SetVolumeDiscount_rejects_invalid_values(int minQuantity, string percent)
    {
        var discount = decimal.Parse(percent, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() => new Scheme().SetVolumeDiscount(minQuantity, discount));
    }

    [Fact]
    public void SetVolumeDiscount_allows_100_percent()
    {
        var scheme = new Scheme();

        scheme.SetVolumeDiscount(1, 100m);

        Assert.Equal(100m, scheme.DiscountPercent);
    }

    [Fact]
    public void SetValidity_sets_the_period()
    {
        var scheme = new Scheme();

        scheme.SetValidity(Dec1, Jan1);

        Assert.Equal(Dec1, scheme.ValidFromUtc);
        Assert.Equal(Jan1, scheme.ValidToUtc);
    }

    [Fact]
    public void SetValidity_rejects_an_end_not_after_the_start()
    {
        Assert.Throws<ArgumentException>(() => new Scheme().SetValidity(Jan1, Dec1));
        Assert.Throws<ArgumentException>(() => new Scheme().SetValidity(Dec1, Dec1));
    }

    [Fact]
    public void SetValidity_rejects_non_utc_dates()
    {
        var local = DateTime.SpecifyKind(Jan1, DateTimeKind.Unspecified);

        Assert.Throws<ArgumentException>(() => new Scheme().SetValidity(Dec1, local));
    }
}
