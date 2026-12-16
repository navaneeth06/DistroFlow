using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.Infrastructure.Persistence;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Controllers;

public class TenantControllerTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string TenantUrl = "/api/v1/tenant";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public TenantControllerTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Get_without_token_returns_401()
    {
        var response = await _anonymous.GetAsync(TenantUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_returns_the_callers_own_tenant()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await TestAuth.RegisterAndLoginAsync(_anonymous); // another distributor exists too

        var response = await TestAuth.CreateClientWithToken(_factory, a.AccessToken).GetAsync(TenantUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(a.TenantId, data.GetProperty("id").GetGuid());
        Assert.Equal(a.BusinessName, data.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Any_employee_role_can_read_their_tenant()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var salesToken = TestAuth.IssueToken(_factory, a.TenantId, EmployeeRoles.SalesStaff);

        var response = await TestAuth.CreateClientWithToken(_factory, salesToken).GetAsync(TenantUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Administrator_updates_own_tenant_and_other_tenants_are_untouched()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await TestAuth.CreateClientWithToken(_factory, a.AccessToken)
            .PutAsJsonAsync(TenantUrl, ValidUpdate("Updated Distributor"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated Distributor", data.GetProperty("name").GetString());
        Assert.Equal("UPD", data.GetProperty("invoicePrefix").GetString());
        Assert.NotNull(data.GetProperty("updatedAtUtc").GetString());

        var saved = await LoadTenantAsync(a.TenantId);
        Assert.Equal("Updated Distributor", saved.Name);
        Assert.Equal("updated@test.com", saved.Email);
        Assert.Equal("45 Anna Salai", saved.AddressLine);
        Assert.Equal("Chennai", saved.City);
        Assert.Equal("Tamil Nadu", saved.State);
        Assert.Equal("600002", saved.PinCode);
        Assert.Equal(b.BusinessName, (await LoadTenantAsync(b.TenantId)).Name);
    }

    [Fact]
    public async Task Non_administrator_cannot_update_tenant()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var salesToken = TestAuth.IssueToken(_factory, a.TenantId, EmployeeRoles.SalesStaff);

        var response = await TestAuth.CreateClientWithToken(_factory, salesToken)
            .PutAsJsonAsync(TenantUrl, ValidUpdate("Hijacked Name"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(a.BusinessName, (await LoadTenantAsync(a.TenantId)).Name);
    }

    [Fact]
    public async Task Update_cannot_change_active_status()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await SetTenantActiveAsync(a.TenantId, isActive: true);

        // isActive is not part of the request; sending it must have no effect.
        var body = new
        {
            name = "Still Active Distributor",
            email = "owner@test.com",
            invoicePrefix = "INV",
            timeZoneId = "Asia/Kolkata",
            addressLine = "45 Anna Salai",
            city = "Chennai",
            state = "Tamil Nadu",
            pinCode = "600002",
            isActive = false
        };
        var response = await TestAuth.CreateClientWithToken(_factory, a.AccessToken).PutAsJsonAsync(TenantUrl, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await LoadTenantAsync(a.TenantId)).IsActive);
    }

    [Fact]
    public async Task Update_with_invalid_body_returns_400()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var invalid = new
        {
            name = "X", // too short
            invoicePrefix = "I", // too short
            timeZoneId = "Not/AZone",
            state = "Atlantis",
            pinCode = "12345"
        };

        var response = await TestAuth.CreateClientWithToken(_factory, a.AccessToken).PutAsJsonAsync(TenantUrl, invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Name", out _));
        Assert.True(errors.TryGetProperty("InvoicePrefix", out _));
        Assert.True(errors.TryGetProperty("TimeZoneId", out _));
        Assert.True(errors.TryGetProperty("Email", out _));
        Assert.True(errors.TryGetProperty("AddressLine", out _));
        Assert.True(errors.TryGetProperty("City", out _));
        Assert.True(errors.TryGetProperty("State", out _));
        Assert.True(errors.TryGetProperty("PinCode", out _));
    }

    private static object ValidUpdate(string name) => new
    {
        name,
        email = "updated@test.com",
        phone = "+919876543210",
        invoicePrefix = "UPD",
        timeZoneId = "Asia/Kolkata",
        addressLine = "45 Anna Salai",
        city = "Chennai",
        state = "Tamil Nadu",
        pinCode = "600002"
    };

    private async Task<Domain.Entities.Tenant> LoadTenantAsync(Guid tenantId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Tenants.AsNoTracking().SingleAsync(t => t.Id == tenantId);
    }

    private async Task SetTenantActiveAsync(Guid tenantId, bool isActive)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = await db.Tenants.SingleAsync(t => t.Id == tenantId);
        tenant.IsActive = isActive;
        await db.SaveChangesAsync();
    }
}
