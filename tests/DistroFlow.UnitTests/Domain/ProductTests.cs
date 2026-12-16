using DistroFlow.Domain.Entities;

namespace DistroFlow.UnitTests.Domain;

public class ProductTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void New_product_is_active()
    {
        Assert.True(new Product().IsActive);
    }

    [Fact]
    public void Deactivate_then_activate_toggles_status_and_sets_updated_time()
    {
        var product = new Product();

        product.Deactivate(Now);
        Assert.False(product.IsActive);
        Assert.Equal(Now, product.UpdatedAtUtc);

        product.Activate(Now.AddHours(1));
        Assert.True(product.IsActive);
        Assert.Equal(Now.AddHours(1), product.UpdatedAtUtc);
    }

    [Fact]
    public void Repeating_the_same_change_does_nothing()
    {
        var product = new Product();

        product.Activate(Now);

        Assert.True(product.IsActive);
        Assert.Null(product.UpdatedAtUtc);
    }

    [Fact]
    public void New_product_has_no_stock()
    {
        var product = new Product();

        Assert.Equal(0, product.StockOnHand);
        Assert.Equal(0, product.StockAvailable);
    }

    [Fact]
    public void Setting_stock_on_hand_updates_available_and_time()
    {
        var product = new Product();

        product.SetStockOnHand(40, Now);

        Assert.Equal(40, product.StockOnHand);
        Assert.Equal(40, product.StockAvailable);
        Assert.Equal(Now, product.UpdatedAtUtc);
    }

    [Fact]
    public void Stock_on_hand_cannot_be_negative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Product().SetStockOnHand(-1, Now));
    }

    // Available after the order, units the order took.
    [Theory]
    [InlineData(9, 3, true)]
    [InlineData(10, 3, true)]
    [InlineData(0, 11, true)]
    [InlineData(11, 3, false)]
    [InlineData(8, 1, false)]
    public void Just_ran_low_only_when_the_order_crossed_the_line(int availableAfter, int unitsTaken, bool expected)
    {
        var product = new Product();
        product.SetStockOnHand(availableAfter, Now);

        Assert.Equal(expected, product.JustRanLow(unitsTaken));
    }
}
