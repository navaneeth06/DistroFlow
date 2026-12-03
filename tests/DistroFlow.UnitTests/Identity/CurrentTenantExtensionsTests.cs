using DistroFlow.Application.Interfaces.Identity;

namespace DistroFlow.UnitTests.Identity;

public class CurrentTenantExtensionsTests
{
    [Fact]
    public void RequireTenantId_returns_the_tenant_id()
    {
        var tenantId = Guid.NewGuid();

        Assert.Equal(tenantId, new FixedTenant(tenantId).RequireTenantId());
    }

    [Fact]
    public void RequireTenantId_throws_when_there_is_no_tenant()
    {
        Assert.Throws<InvalidOperationException>(() => new FixedTenant(null).RequireTenantId());
    }

    private sealed record FixedTenant(Guid? TenantId) : ICurrentTenant;
}
