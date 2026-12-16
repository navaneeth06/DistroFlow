using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class InvoiceTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string InvoicesUrl = "/api/v1/invoices";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public InvoiceTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Dispatching_an_order_issues_its_invoice()
    {
        var setup = await SetUpAsync();
        var order = await PlaceApprovedAsync(setup, setup.Retailer, quantity: 12);

        await MoveAsync(setup, order, "dispatch");

        var invoice = Assert.Single(await ListAsync(setup));
        Assert.Equal("INV-000001", invoice.GetProperty("invoiceNumber").GetString());
        Assert.Equal(order, invoice.GetProperty("orderId").GetGuid());
        Assert.Equal(setup.Retailer, invoice.GetProperty("retailerId").GetGuid());
        Assert.Equal(120m, invoice.GetProperty("amount").GetDecimal());
        var issued = invoice.GetProperty("issuedAtUtc").GetDateTime();
        Assert.Equal(issued.AddDays(30), invoice.GetProperty("dueAtUtc").GetDateTime());
    }

    [Fact]
    public async Task Only_dispatch_issues_an_invoice()
    {
        var setup = await SetUpAsync();
        var order = await PlaceApprovedAsync(setup, setup.Retailer, quantity: 1);
        var cancelled = await PlaceApprovedAsync(setup, setup.Retailer, quantity: 1);
        await MoveAsync(setup, cancelled, "cancel");

        await MoveAsync(setup, order, "dispatch");
        await MoveAsync(setup, order, "deliver");

        Assert.Single(await ListAsync(setup));
    }

    [Fact]
    public async Task An_issued_invoice_keeps_its_number_when_the_prefix_changes()
    {
        var setup = await SetUpAsync();
        var first = await PlaceApprovedAsync(setup, setup.Retailer, quantity: 1);
        await MoveAsync(setup, first, "dispatch");

        var rename = await Admin(setup).PutAsJsonAsync("/api/v1/tenant", new
        {
            name = setup.Admin.BusinessName,
            email = "owner@test.com",
            invoicePrefix = "DT",
            addressLine = "12 MG Road",
            city = "Bengaluru",
            state = "Karnataka",
            pinCode = "560001"
        });
        Assert.Equal(HttpStatusCode.OK, rename.StatusCode);
        var second = await PlaceApprovedAsync(setup, setup.Retailer, quantity: 1);
        await MoveAsync(setup, second, "dispatch");

        var numbers = (await ListAsync(setup)).Select(i => i.GetProperty("invoiceNumber").GetString());
        Assert.Equal(["DT-000002", "INV-000001"], numbers);
    }

    [Fact]
    public async Task Concurrent_dispatches_get_unique_consecutive_invoice_numbers()
    {
        var setup = await SetUpAsync();
        var orders = new List<Guid>();
        for (var i = 0; i < 10; i++)
            orders.Add(await PlaceApprovedAsync(setup, setup.Retailer, quantity: 1));

        var responses = await Task.WhenAll(orders.Select(o => Admin(setup).PostAsync($"/api/v1/orders/{o}/dispatch", null)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var numbers = (await ListAsync(setup)).Select(i => i.GetProperty("invoiceNumber").GetString()).Order();
        Assert.Equal(Enumerable.Range(1, 10).Select(n => $"INV-{n:D6}"), numbers);
    }

    [Fact]
    public async Task List_can_be_filtered_by_retailer()
    {
        var setup = await SetUpAsync();
        var other = await CreateRetailerAsync(setup, "RET-2");
        await MoveAsync(setup, await PlaceApprovedAsync(setup, setup.Retailer, quantity: 1), "dispatch");
        await MoveAsync(setup, await PlaceApprovedAsync(setup, other, quantity: 1), "dispatch");

        var forOther = await Admin(setup).GetFromJsonAsync<JsonElement>($"{InvoicesUrl}?retailerId={other}");

        var invoice = Assert.Single(forOther.GetProperty("items").EnumerateArray());
        Assert.Equal(other, invoice.GetProperty("retailerId").GetGuid());
    }

    [Fact]
    public async Task Another_distributors_invoices_are_not_visible()
    {
        var a = await SetUpAsync();
        var b = await SetUpAsync();
        await MoveAsync(b, await PlaceApprovedAsync(b, b.Retailer, quantity: 1), "dispatch");
        var invoiceOfB = Assert.Single(await ListAsync(b)).GetProperty("id").GetGuid();

        var get = await Admin(a).GetAsync($"{InvoicesUrl}/{invoiceOfB}");

        Assert.Empty(await ListAsync(a));
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Invoices_require_login()
    {
        var response = await _anonymous.GetAsync(InvoicesUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed record Setup(RegisteredDistributor Admin, Guid Soap, Guid PriceList, Guid Retailer);

    // Soap at Rs 10 with plenty of stock, and a retailer on 30-day terms.
    private async Task<Setup> SetUpAsync()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var client = TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

        var soap = await PostForIdAsync(client, "/api/v1/products", new { sku = "SOAP-1", name = "Soap", unit = ProductUnits.Piece });
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/products/{soap}/stock", new { stockOnHand = 1000 })).StatusCode);

        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{soap}", new { price = 10m })).StatusCode);

        var setup = new Setup(admin, soap, priceList, Guid.Empty);
        return setup with { Retailer = await CreateRetailerAsync(setup, "RET-1") };
    }

    private async Task<Guid> CreateRetailerAsync(Setup setup, string code)
    {
        var id = await PostForIdAsync(Admin(setup), "/api/v1/retailers",
            new { code, name = $"Store {code}", phone = "+919876543210", priceListId = setup.PriceList, paymentTermsDays = 30 });
        Assert.Equal(HttpStatusCode.OK,
            (await Admin(setup).PutAsJsonAsync($"/api/v1/retailers/{id}/credit-limit", new { creditLimit = 100_000m })).StatusCode);
        return id;
    }

    private async Task<Guid> PlaceApprovedAsync(Setup setup, Guid retailerId, int quantity)
    {
        var id = await PostForIdAsync(Admin(setup), "/api/v1/orders",
            new { retailerId, lines = new[] { new { productId = setup.Soap, quantity } } });
        await MoveAsync(setup, id, "approve");
        return id;
    }

    private async Task MoveAsync(Setup setup, Guid orderId, string action)
    {
        var response = await Admin(setup).PostAsync($"/api/v1/orders/{orderId}/{action}", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<List<JsonElement>> ListAsync(Setup setup) =>
        (await Admin(setup).GetFromJsonAsync<JsonElement>($"{InvoicesUrl}?pageSize=100"))
            .GetProperty("items").EnumerateArray().ToList();

    private static async Task<Guid> PostForIdAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    // A fresh client per call, so concurrent requests don't share one HttpClient's state.
    private HttpClient Admin(Setup setup) => TestAuth.CreateClientWithToken(_factory, setup.Admin.AccessToken);
}
