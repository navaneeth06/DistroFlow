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
}
