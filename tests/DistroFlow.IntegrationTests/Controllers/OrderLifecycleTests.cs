using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Controllers;

public class OrderLifecycleTests : IClassFixture<ApiIntegrationTestFactory>
{
    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public OrderLifecycleTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task An_order_moves_from_placed_to_delivered()
    {
        var setup = await SetUpAsync();
        var order = await PlaceAsync(setup, quantity: 1);

        foreach (var (action, status) in new[] { ("approve", "Approved"), ("dispatch", "Dispatched"), ("deliver", "Delivered") })
        {
            var response = await Admin(setup).PostAsync($"/api/v1/orders/{order}/{action}", null);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(status, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        }
    }

    [Fact]
    public async Task A_move_that_is_not_allowed_returns_409()
    {
        var setup = await SetUpAsync();
        var order = await PlaceAsync(setup, quantity: 1);

        var dispatchUnapproved = await Admin(setup).PostAsync($"/api/v1/orders/{order}/dispatch", null);
        await Admin(setup).PostAsync($"/api/v1/orders/{order}/cancel", null);
        var approveCancelled = await Admin(setup).PostAsync($"/api/v1/orders/{order}/approve", null);

        Assert.Equal(HttpStatusCode.Conflict, dispatchUnapproved.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, approveCancelled.StatusCode);
        var problem = await approveCancelled.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("An order that is Cancelled cannot be moved to Approved.", problem.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("approve", EmployeeRoles.Approver, EmployeeRoles.DispatchStaff)]
    [InlineData("cancel", EmployeeRoles.Approver, EmployeeRoles.SalesStaff)]
    [InlineData("dispatch", EmployeeRoles.DispatchStaff, EmployeeRoles.Approver)]
    public async Task Each_move_belongs_to_its_role(string action, string allowed, string denied)
    {
        var setup = await SetUpAsync();
        var order = await PlaceAsync(setup, quantity: 1);
        if (action == "dispatch")
            await Admin(setup).PostAsync($"/api/v1/orders/{order}/approve", null);

        var deniedResponse = await AsRole(setup, denied).PostAsync($"/api/v1/orders/{order}/{action}", null);
        var allowedResponse = await AsRole(setup, allowed).PostAsync($"/api/v1/orders/{order}/{action}", null);

        Assert.Equal(HttpStatusCode.Forbidden, deniedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, allowedResponse.StatusCode);
    }

    [Fact]
    public async Task Another_distributors_order_cannot_be_moved()
    {
        var a = await SetUpAsync();
        var b = await SetUpAsync();
        var orderOfB = await PlaceAsync(b, quantity: 1);

        var response = await Admin(a).PostAsync($"/api/v1/orders/{orderOfB}/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var order = await Admin(b).GetFromJsonAsync<JsonElement>($"/api/v1/orders/{orderOfB}");
        Assert.Equal("Placed", order.GetProperty("status").GetString());
    }

    [Fact]
    public async Task A_cancelled_order_no_longer_uses_credit()
    {
        // Limit 1000, soap Rs 10: an 80-unit order leaves room for 20 more.
        var setup = await SetUpAsync(creditLimit: 1000m);
        var first = await PlaceAsync(setup, quantity: 80);
        await Admin(setup).PostAsync($"/api/v1/orders/{first}/approve", null);

        var beforeCancel = await PlaceRequestAsync(setup, quantity: 50);
        await Admin(setup).PostAsync($"/api/v1/orders/{first}/cancel", null);
        var afterCancel = await PlaceRequestAsync(setup, quantity: 50);

        // Approved still counts against credit; cancelled doesn't.
        Assert.Equal(HttpStatusCode.Conflict, beforeCancel.StatusCode);
        Assert.Equal(HttpStatusCode.Created, afterCancel.StatusCode);
    }

    [Fact]
    public async Task Two_staff_cancelling_one_order_at_once_only_one_wins()
    {
        var setup = await SetUpAsync();
        var order = await PlaceAsync(setup, quantity: 1);

        var responses = await Task.WhenAll(
            Admin(setup).PostAsync($"/api/v1/orders/{order}/cancel", null),
            Admin(setup).PostAsync($"/api/v1/orders/{order}/cancel", null));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Saving_an_order_loaded_before_someone_else_changed_it_is_rejected()
    {
        var setup = await SetUpAsync();
        var orderId = await PlaceAsync(setup, quantity: 1);

        // Two requests load the same order before either saves. The tests have no logged-in
        // tenant, so the tenant filter is bypassed to load it directly.
        await using var first = _factory.Services.CreateAsyncScope();
        await using var second = _factory.Services.CreateAsyncScope();
        var firstOrder = await LoadAsync(first, orderId);
        var secondOrder = await LoadAsync(second, orderId);

        firstOrder.MoveTo(OrderStatus.Approved);
        await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();

        secondOrder.MoveTo(OrderStatus.Cancelled);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync());
    }

    private static Task<Order> LoadAsync(AsyncServiceScope scope, Guid orderId) =>
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Orders
            .IgnoreQueryFilters()
            .SingleAsync(o => o.Id == orderId);

    private sealed record Setup(RegisteredDistributor Admin, Guid Soap, Guid Retailer);

    // Soap at Rs 10 with plenty of stock, and one retailer on that price list.
    private async Task<Setup> SetUpAsync(decimal creditLimit = 100_000m)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var client = TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

        var soap = await PostForIdAsync(client, "/api/v1/products", new { sku = "SOAP-1", name = "Soap", unit = ProductUnits.Piece });
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/products/{soap}/stock", new { stockOnHand = 1000 })).StatusCode);

        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{soap}", new { price = 10m })).StatusCode);

        var retailer = await PostForIdAsync(client, "/api/v1/retailers",
            new { code = "RET-1", name = "Store", phone = "+919876543210", priceListId = priceList });
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/retailers/{retailer}/credit-limit", new { creditLimit })).StatusCode);

        return new Setup(admin, soap, retailer);
    }

    private Task<HttpResponseMessage> PlaceRequestAsync(Setup setup, int quantity) =>
        Admin(setup).PostAsJsonAsync("/api/v1/orders", new
        {
            retailerId = setup.Retailer,
            lines = new[] { new { productId = setup.Soap, quantity } }
        });

    private async Task<Guid> PlaceAsync(Setup setup, int quantity)
    {
        var response = await PlaceRequestAsync(setup, quantity);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<Guid> PostForIdAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    // A fresh client per call, so concurrent requests don't share one HttpClient's state.
    private HttpClient Admin(Setup setup) => TestAuth.CreateClientWithToken(_factory, setup.Admin.AccessToken);

    private HttpClient AsRole(Setup setup, string role) =>
        TestAuth.CreateClientWithToken(_factory, TestAuth.IssueToken(_factory, setup.Admin.TenantId, role));
}
