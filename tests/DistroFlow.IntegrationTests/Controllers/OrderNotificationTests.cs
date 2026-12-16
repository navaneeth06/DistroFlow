using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.Infrastructure.Persistence;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Controllers;

public class OrderNotificationTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string NewOrderMessage = "New order ORD-000001 from Store RET-001: ₹300.00";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public OrderNotificationTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task New_order_notifies_approvers_and_administrators()
    {
        var shop = await SetUpAsync(creditLimit: 10_000m);
        var approver = await InviteAsync(shop.Admin, EmployeeRoles.Approver);
        var dispatch = await InviteAsync(shop.Admin, EmployeeRoles.DispatchStaff);

        var response = await PlaceAsync(shop, quantity: 3);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var orderId = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var bell = Assert.Single((await AsAdmin(shop).GetFromJsonAsync<JsonElement>("/api/v1/notifications"))
            .GetProperty("items").EnumerateArray());
        Assert.Equal(NewOrderMessage, bell.GetProperty("message").GetString());
        Assert.Equal($"/orders/{orderId}", bell.GetProperty("link").GetString());

        Assert.Equal(1, await CountNotificationsAsync(approver.EmployeeId));
        Assert.Equal(0, await CountNotificationsAsync(dispatch.EmployeeId));

        var adminEmail = await _factory.Emails.SingleToAsync(shop.Admin.Email);
        Assert.Equal(NewOrderMessage, adminEmail.Subject);
        Assert.Contains($"/orders/{orderId}", adminEmail.TextBody);
        var approverEmails = await _factory.Emails.WaitForAsync(approver.Email, count: 2);
        Assert.Contains(approverEmails, e => e.Subject == NewOrderMessage);
        Assert.DoesNotContain(_factory.Emails.Sent, e => e.To == dispatch.Email && e.Subject == NewOrderMessage);
    }

    [Fact]
    public async Task Another_distributor_is_not_notified()
    {
        var shop = await SetUpAsync(creditLimit: 10_000m);
        var other = await TestAuth.RegisterAndLoginAsync(_anonymous);

        await PlaceAsync(shop, quantity: 3);

        Assert.Equal(1, await CountNotificationsAsync(shop.Admin.EmployeeId));
        Assert.Equal(0, await CountNotificationsAsync(other.EmployeeId));
    }

    [Fact]
    public async Task Rejected_order_notifies_no_one()
    {
        var shop = await SetUpAsync(creditLimit: 100m);

        var response = await PlaceAsync(shop, quantity: 3);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0, await CountNotificationsAsync(shop.Admin.EmployeeId));
        Assert.DoesNotContain(_factory.Emails.Sent, e => e.To == shop.Admin.Email);
    }

    // One product at Rs 100 on the retailer's price list.
    private sealed record Shop(RegisteredDistributor Admin, Guid Product, Guid Retailer);

    private sealed record Invitee(Guid EmployeeId, string Email);

    private async Task<Shop> SetUpAsync(decimal creditLimit)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var shop = new Shop(admin, Guid.Empty, Guid.Empty);

        var product = await PostForIdAsync(shop, "/api/v1/products",
            new { sku = "ATTA-5KG", name = "Atta 5kg", unit = ProductUnits.Piece });
        var stock = await AsAdmin(shop).PutAsJsonAsync($"/api/v1/products/{product}/stock", new { stockOnHand = 1000 });
        Assert.Equal(HttpStatusCode.OK, stock.StatusCode);
        var priceList = await PostForIdAsync(shop, "/api/v1/price-lists", new { name = "Retail" });
        var price = await AsAdmin(shop).PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{product}", new { price = 100m });
        Assert.Equal(HttpStatusCode.OK, price.StatusCode);

        var retailer = await PostForIdAsync(shop, "/api/v1/retailers",
            new { code = "RET-001", name = "Store RET-001", phone = "+919876543210", priceListId = priceList, paymentTermsDays = 30 });
        var limit = await AsAdmin(shop).PutAsJsonAsync($"/api/v1/retailers/{retailer}/credit-limit", new { creditLimit });
        Assert.Equal(HttpStatusCode.OK, limit.StatusCode);

        return shop with { Product = product, Retailer = retailer };
    }

    private async Task<Invitee> InviteAsync(RegisteredDistributor admin, string role)
    {
        var email = $"staff-{Guid.NewGuid():N}@example.com";
        var response = await TestAuth.CreateClientWithToken(_factory, admin.AccessToken)
            .PostAsJsonAsync("/api/v1/employees", new { fullName = "Anita Rao", email, roles = new[] { role } });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return new Invitee((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(), email);
    }

    private Task<HttpResponseMessage> PlaceAsync(Shop shop, int quantity) =>
        TestAuth.CreateClientWithToken(_factory, TestAuth.IssueToken(_factory, shop.Admin.TenantId, EmployeeRoles.SalesStaff))
            .PostAsJsonAsync("/api/v1/orders", new
            {
                retailerId = shop.Retailer,
                lines = new[] { new { productId = shop.Product, quantity } }
            });

    // Outside a request there is no tenant, so read past the filter.
    private async Task<int> CountNotificationsAsync(Guid employeeId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await db.Notifications.IgnoreQueryFilters().CountAsync(n => n.EmployeeId == employeeId);
    }

    private async Task<Guid> PostForIdAsync(Shop shop, string url, object body)
    {
        var response = await AsAdmin(shop).PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient AsAdmin(Shop shop) => TestAuth.CreateClientWithToken(_factory, shop.Admin.AccessToken);
}
