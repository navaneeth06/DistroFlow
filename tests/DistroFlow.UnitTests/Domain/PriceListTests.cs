using DistroFlow.Domain.Entities;

namespace DistroFlow.UnitTests.Domain;

public class PriceListTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void SetPrice_adds_an_item_for_a_new_product()
    {
        var priceList = new PriceList { TenantId = Guid.NewGuid() };
        var productId = Guid.NewGuid();

        priceList.SetPrice(productId, 28.50m, Now);

        var item = Assert.Single(priceList.Items);
        Assert.Equal(productId, item.ProductId);
        Assert.Equal(28.50m, item.Price);
        Assert.Equal(priceList.TenantId, item.TenantId);
        Assert.Equal(priceList.Id, item.PriceListId);
        Assert.Equal(Now, priceList.UpdatedAtUtc);
    }

    [Fact]
    public void SetPrice_updates_the_existing_item_for_the_same_product()
    {
        var priceList = new PriceList();
        var productId = Guid.NewGuid();

        priceList.SetPrice(productId, 28m, Now);
        priceList.SetPrice(productId, 30m, Now);

        Assert.Equal(30m, Assert.Single(priceList.Items).Price);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10.555")]
    public void SetPrice_rejects_an_invalid_price(string price)
    {
        var priceList = new PriceList();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            priceList.SetPrice(Guid.NewGuid(), decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), Now));
        Assert.Empty(priceList.Items);
    }

    [Fact]
    public void RemovePrice_removes_the_item()
    {
        var priceList = new PriceList();
        var productId = Guid.NewGuid();
        priceList.SetPrice(productId, 28m, Now);

        priceList.RemovePrice(productId, Now.AddHours(1));

        Assert.Empty(priceList.Items);
        Assert.Equal(Now.AddHours(1), priceList.UpdatedAtUtc);
    }

    [Fact]
    public void Removing_a_product_not_on_the_list_does_nothing()
    {
        var priceList = new PriceList();

        priceList.RemovePrice(Guid.NewGuid(), Now);

        Assert.Null(priceList.UpdatedAtUtc);
    }
}
