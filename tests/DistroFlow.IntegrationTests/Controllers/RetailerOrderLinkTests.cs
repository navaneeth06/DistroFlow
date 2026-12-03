using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Application.Common;
using DistroFlow.Domain.Constants;
using DistroFlow.Infrastructure.Persistence;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Controllers;

public class RetailerOrderLinkTests : IClassFixture<ApiIntegrationTestFactory>
{
    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public RetailerOrderLinkTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Sales_staff_creates_a_link_and_only_its_hash_is_stored()
    {
        var (admin, retailer) = await SetUpAsync();

        var response = await AsRole(admin, EmployeeRoles.SalesStaff).PostAsync(LinkUrl(retailer), null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var url = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!;
        Assert.Matches("^http://localhost:5173/order/[A-Za-z0-9_-]{43}$", url);

        var token = url.Split('/').Last();
        var storedHash = await StoredHashAsync(retailer);
        Assert.Equal(OrderLinkTokens.Hash(token), storedHash);
        Assert.NotEqual(token, storedHash);

        var details = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"/api/v1/retailers/{retailer}");
        Assert.True(details.GetProperty("hasOrderLink").GetBoolean());
    }

    [Fact]
    public async Task A_new_link_replaces_the_old_one()
    {
        var (admin, retailer) = await SetUpAsync();

        var first = await CreateLinkTokenAsync(admin, retailer);
        var second = await CreateLinkTokenAsync(admin, retailer);

        Assert.NotEqual(first, second);
        Assert.Equal(OrderLinkTokens.Hash(second), await StoredHashAsync(retailer));
    }

    [Fact]
    public async Task Revoking_removes_the_link_and_is_safe_to_repeat()
    {
        var (admin, retailer) = await SetUpAsync();
        await CreateLinkTokenAsync(admin, retailer);

        var revoked = await AsAdmin(admin).DeleteAsync(LinkUrl(retailer));
        var again = await AsAdmin(admin).DeleteAsync(LinkUrl(retailer));

        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Null(await StoredHashAsync(retailer));
    }

    [Fact]
    public async Task Other_roles_cannot_manage_links()
    {
        var (admin, retailer) = await SetUpAsync();
        var dispatch = AsRole(admin, EmployeeRoles.DispatchStaff);

        var create = await dispatch.PostAsync(LinkUrl(retailer), null);
        var revoke = await dispatch.DeleteAsync(LinkUrl(retailer));

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, revoke.StatusCode);
    }

    [Fact]
    public async Task Cannot_manage_another_distributors_link()
    {
        var (a, _) = await SetUpAsync();
        var (_, retailerOfB) = await SetUpAsync();

        var create = await AsAdmin(a).PostAsync(LinkUrl(retailerOfB), null);
        var revoke = await AsAdmin(a).DeleteAsync(LinkUrl(retailerOfB));

        Assert.Equal(HttpStatusCode.NotFound, create.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, revoke.StatusCode);
        Assert.Null(await StoredHashAsync(retailerOfB));
    }

    private static string LinkUrl(Guid retailerId) => $"/api/v1/retailers/{retailerId}/order-link";

    private async Task<string> CreateLinkTokenAsync(RegisteredDistributor admin, Guid retailer)
    {
        var response = await AsAdmin(admin).PostAsync(LinkUrl(retailer), null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!
            .Split('/').Last();
    }

    private async Task<string?> StoredHashAsync(Guid retailerId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // No tenant in this test scope, so read past the filter.
        return await db.Retailers.IgnoreQueryFilters()
            .Where(r => r.Id == retailerId)
            .Select(r => r.OrderLinkTokenHash)
            .SingleAsync();
    }

    private async Task<(RegisteredDistributor Admin, Guid Retailer)> SetUpAsync()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await PostForIdAsync(admin, "/api/v1/price-lists", new { name = "Retail" });
        var retailer = await PostForIdAsync(admin, "/api/v1/retailers",
            new { code = "RET-001", name = "Raju Kirana Store", phone = "+919876543210", priceListId = priceList });
        return (admin, retailer);
    }

    private async Task<Guid> PostForIdAsync(RegisteredDistributor admin, string url, object body)
    {
        var response = await AsAdmin(admin).PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient AsAdmin(RegisteredDistributor admin) =>
        TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

    private HttpClient AsRole(RegisteredDistributor distributor, string role) =>
        TestAuth.CreateClientWithToken(_factory, TestAuth.IssueToken(_factory, distributor.TenantId, role));
}
