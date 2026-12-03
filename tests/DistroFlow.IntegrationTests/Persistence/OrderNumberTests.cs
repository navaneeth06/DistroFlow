using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Persistence;

public class OrderNumberTests : IClassFixture<ApiIntegrationTestFactory>
{
    private readonly ApiIntegrationTestFactory _factory;

    public OrderNumberTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Each_call_returns_the_next_number()
    {
        var tenantId = await CreateTenantAsync();

        Assert.Equal(1, await TakeNumberAsync(tenantId, commit: true));
        Assert.Equal(2, await TakeNumberAsync(tenantId, commit: true));
    }

    [Fact]
    public async Task A_rolled_back_number_is_given_out_again()
    {
        var tenantId = await CreateTenantAsync();

        Assert.Equal(1, await TakeNumberAsync(tenantId, commit: false));
        Assert.Equal(1, await TakeNumberAsync(tenantId, commit: true));
    }

    [Fact]
    public async Task Taking_a_number_outside_a_transaction_is_rejected()
    {
        var tenantId = await CreateTenantAsync();
        await using var scope = _factory.Services.CreateAsyncScope();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<ITenantRepository>().NextOrderNumberAsync(tenantId));
    }

    private async Task<int> TakeNumberAsync(Guid tenantId, bool commit)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        await using var transaction = await scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>().BeginTransactionAsync();

        var number = await scope.ServiceProvider.GetRequiredService<ITenantRepository>().NextOrderNumberAsync(tenantId);

        if (commit)
            await transaction.CommitAsync();

        return number;
    }

    private async Task<Guid> CreateTenantAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = new Tenant { Name = $"Distributor {Guid.NewGuid():N}" };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
        return tenant.Id;
    }
}
