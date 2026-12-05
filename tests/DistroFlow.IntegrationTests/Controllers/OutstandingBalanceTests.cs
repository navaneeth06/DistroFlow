using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

// Outstanding, overdue and available credit, and the credit check that uses them.

public class OutstandingBalanceTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string PaymentsUrl = "/api/v1/payments";
    private static readonly string Today = DateTime.UtcNow.ToString("yyyy-MM-dd");

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public OutstandingBalanceTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Balance_follows_orders_invoices_and_payments()
    {
        var setup = await SetUpAsync();
        var dispatched = await PlaceAsync(setup, quantity: 10); // Rs 100
        await MoveAsync(setup, dispatched, "approve");
        await MoveAsync(setup, dispatched, "dispatch");
        await PlaceAsync(setup, quantity: 3); // Rs 30, not invoiced yet
        await PayAsync(setup, 40m);

        var balance = await BalanceAsync(setup);

        Assert.Equal(30m, balance.GetProperty("unbilledOrders").GetDecimal());
        Assert.Equal(100m, balance.GetProperty("invoiced").GetDecimal());
        Assert.Equal(40m, balance.GetProperty("paid").GetDecimal());
        Assert.Equal(90m, balance.GetProperty("outstanding").GetDecimal());
        Assert.Equal(1_000m, balance.GetProperty("creditLimit").GetDecimal());
        Assert.Equal(910m, balance.GetProperty("availableCredit").GetDecimal());
    }

    [Fact]
    public async Task A_payment_frees_credit_for_the_next_order()
    {
        // Limit 1000: an invoiced Rs 1000 order uses it all until the retailer pays.
        var setup = await SetUpAsync();
        var first = await PlaceAsync(setup, quantity: 100);
        await MoveAsync(setup, first, "approve");
        await MoveAsync(setup, first, "dispatch");

        var beforePaying = await PlaceRequestAsync(setup, quantity: 50);
        await PayAsync(setup, 500m);
        var afterPaying = await PlaceRequestAsync(setup, quantity: 50);

        Assert.Equal(HttpStatusCode.Conflict, beforePaying.StatusCode);
        Assert.Equal(HttpStatusCode.Created, afterPaying.StatusCode);
    }

    [Fact]
    public async Task Invoices_past_their_due_date_and_not_paid_are_overdue()
    {
        // 0-day terms: the invoice is due the moment it's issued.
        var setup = await SetUpAsync(paymentTermsDays: 0);
        var order = await PlaceAsync(setup, quantity: 10);
        await MoveAsync(setup, order, "approve");
        await MoveAsync(setup, order, "dispatch");
        await PayAsync(setup, 30m);

        Assert.Equal(70m, (await BalanceAsync(setup)).GetProperty("overdue").GetDecimal());
    }

    [Fact]
    public async Task Invoices_within_their_terms_are_not_overdue()
    {
        var setup = await SetUpAsync(paymentTermsDays: 30);
        var order = await PlaceAsync(setup, quantity: 10);
        await MoveAsync(setup, order, "approve");
        await MoveAsync(setup, order, "dispatch");

        Assert.Equal(0m, (await BalanceAsync(setup)).GetProperty("overdue").GetDecimal());
    }

    [Fact]
    public async Task Another_distributors_balance_is_not_visible()
    {
        var a = await SetUpAsync();
        var b = await SetUpAsync();

        var response = await Admin(a).GetAsync($"/api/v1/retailers/{b.Retailer}/balance");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed record Setup(RegisteredDistributor Admin, Guid Soap, Guid Retailer);

    // Soap at Rs 10 with plenty of stock, and one retailer with a Rs 1000 credit limit.
    private async Task<Setup> SetUpAsync(int paymentTermsDays = 30)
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
            new { code = "RET-1", name = "Store", phone = "+919876543210", priceListId = priceList, paymentTermsDays });
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/retailers/{retailer}/credit-limit", new { creditLimit = 1_000m })).StatusCode);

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

    private async Task MoveAsync(Setup setup, Guid orderId, string action)
    {
        var response = await Admin(setup).PostAsync($"/api/v1/orders/{orderId}/{action}", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PayAsync(Setup setup, decimal amount)
    {
        var response = await Admin(setup).PostAsJsonAsync(PaymentsUrl, new { retailerId = setup.Retailer, amount, receivedOn = Today });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private Task<JsonElement> BalanceAsync(Setup setup) =>
        Admin(setup).GetFromJsonAsync<JsonElement>($"/api/v1/retailers/{setup.Retailer}/balance");

    private static async Task<Guid> PostForIdAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient Admin(Setup setup) => TestAuth.CreateClientWithToken(_factory, setup.Admin.AccessToken);
}
