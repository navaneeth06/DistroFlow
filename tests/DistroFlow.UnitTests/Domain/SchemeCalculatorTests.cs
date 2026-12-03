using DistroFlow.Domain.Entities;
using DistroFlow.Domain.Pricing;

namespace DistroFlow.UnitTests.Domain;

public class SchemeCalculatorTests
{
    private static readonly Guid Soap = Guid.NewGuid();
    private static readonly DateTime Dec1 = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Jan1 = new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Dec15 = new(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(9, 0)]
    [InlineData(10, 1)]
    [InlineData(25, 2)]
    public void Buy_10_get_1_gives_one_free_per_full_10(int quantity, int expectedFree)
    {
        var scheme = BuyXGetYFree(10, 1);

        var benefit = SchemeCalculator.BestBenefit([scheme], Soap, quantity, 32m, Dec15);

        Assert.Equal(expectedFree, benefit.FreeQuantity);
        Assert.Equal(0m, benefit.DiscountAmount);
    }

    [Fact]
    public void Buy_3_get_2_on_7_units_gives_4_free()
    {
        var benefit = SchemeCalculator.BestBenefit([BuyXGetYFree(3, 2)], Soap, 7, 32m, Dec15);

        Assert.Equal(4, benefit.FreeQuantity);
    }

    [Theory]
    [InlineData(49, "0")]
    [InlineData(50, "375.00")]
    [InlineData(60, "450.00")]
    public void Volume_discount_applies_from_the_minimum_quantity(int quantity, string expected)
    {
        var scheme = VolumeDiscount(50, 5m);

        var benefit = SchemeCalculator.BestBenefit([scheme], Soap, quantity, 150m, Dec15);

        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), benefit.DiscountAmount);
        Assert.Equal(0, benefit.FreeQuantity);
    }

    [Fact]
    public void Discount_is_rounded_half_away_from_zero()
    {
        // 1 x 0.10 x 5% = 0.005: banker's rounding would give 0.00.
        var benefit = SchemeCalculator.BestBenefit([VolumeDiscount(1, 5m)], Soap, 1, 0.10m, Dec15);

        Assert.Equal(0.01m, benefit.DiscountAmount);
    }

    [Fact]
    public void Scheme_counts_from_its_start_but_not_at_its_end()
    {
        var scheme = BuyXGetYFree(10, 1);

        Assert.Equal(1, SchemeCalculator.BestBenefit([scheme], Soap, 10, 32m, Dec1).FreeQuantity);
        Assert.Equal(SchemeBenefit.None, SchemeCalculator.BestBenefit([scheme], Soap, 10, 32m, Jan1));
        Assert.Equal(SchemeBenefit.None, SchemeCalculator.BestBenefit([scheme], Soap, 10, 32m, Dec1.AddTicks(-1)));
    }

    [Fact]
    public void Scheme_of_another_product_is_ignored()
    {
        var benefit = SchemeCalculator.BestBenefit([BuyXGetYFree(10, 1)], Guid.NewGuid(), 10, 32m, Dec15);

        Assert.Equal(SchemeBenefit.None, benefit);
    }

    [Fact]
    public void No_schemes_means_no_benefit()
    {
        Assert.Equal(SchemeBenefit.None, SchemeCalculator.BestBenefit([], Soap, 10, 32m, Dec15));
    }

    [Fact]
    public void Free_goods_win_when_worth_more_than_the_discount()
    {
        var free = BuyXGetYFree(10, 1);      // 1 free soap = Rs 32
        var discount = VolumeDiscount(10, 5m); // 5% of Rs 320 = Rs 16

        var benefit = SchemeCalculator.BestBenefit([discount, free], Soap, 10, 32m, Dec15);

        Assert.Equal(free.Id, benefit.SchemeId);
        Assert.Equal(1, benefit.FreeQuantity);
        Assert.Equal(0m, benefit.DiscountAmount);
    }

    [Fact]
    public void Discount_wins_when_worth_more_than_the_free_goods()
    {
        var free = BuyXGetYFree(10, 1);        // 10 free soaps = Rs 320
        var discount = VolumeDiscount(10, 15m); // 15% of Rs 3200 = Rs 480

        var benefit = SchemeCalculator.BestBenefit([free, discount], Soap, 100, 32m, Dec15);

        Assert.Equal(discount.Id, benefit.SchemeId);
        Assert.Equal(480m, benefit.DiscountAmount);
        Assert.Equal(0, benefit.FreeQuantity);
    }

    [Fact]
    public void A_scheme_that_gives_nothing_for_this_quantity_is_no_benefit()
    {
        var benefit = SchemeCalculator.BestBenefit([VolumeDiscount(50, 5m)], Soap, 10, 32m, Dec15);

        Assert.Equal(SchemeBenefit.None, benefit);
    }

    [Theory]
    [InlineData(0, "32")]
    [InlineData(10, "0")]
    public void Invalid_quantity_or_price_is_rejected(int quantity, string unitPrice)
    {
        var price = decimal.Parse(unitPrice, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SchemeCalculator.BestBenefit([BuyXGetYFree(10, 1)], Soap, quantity, price, Dec15));
    }

    private static Scheme BuyXGetYFree(int buy, int free)
    {
        var scheme = new Scheme { ProductId = Soap };
        scheme.SetBuyXGetYFree(buy, free);
        scheme.SetValidity(Dec1, Jan1);
        return scheme;
    }

    private static Scheme VolumeDiscount(int minQuantity, decimal percent)
    {
        var scheme = new Scheme { ProductId = Soap };
        scheme.SetVolumeDiscount(minQuantity, percent);
        scheme.SetValidity(Dec1, Jan1);
        return scheme;
    }
}
