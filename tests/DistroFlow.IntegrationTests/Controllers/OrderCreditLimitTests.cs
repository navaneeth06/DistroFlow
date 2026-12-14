using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class OrderCreditLimitTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string OrdersUrl = "/api/v1/orders";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public OrderCreditLimitTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Order_that_would_exceed_the_credit_limit_is_rejected()
    {
        // Rs 3,000 already open + Rs 8,000 new = Rs 11,000 > Rs 10,000.
        var shop = await SetUpAsync(creditLimit: 10_000m);
        await PlaceAsync(shop, quantity: 30);    // 30 x Rs 100

        var response = await PlaceAsync(shop, quantity: 80);    // 80 x Rs 100

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            "Credit limit exceeded. Available credit: 7000.00, order total: 8000.00.",
            problem.GetProperty("detail").GetString());
        Assert.Equal(1, await CountOrdersAsync(shop));
    }

    [Fact]
    public async Task Order_that_uses_exactly_the_remaining_credit_is_accepted()
    {
        var shop = await SetUpAsync(creditLimit: 10_000m);
        await PlaceAsync(shop, quantity: 30);

        var response = await PlaceAsync(shop, quantity: 70);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Retailer_without_approved_credit_cannot_order()
    {
        var shop = await SetUpAsync(creditLimit: null);

        var response = await PlaceAsync(shop, quantity: 1);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Concurrent_orders_cannot_overspend_the_credit_limit()
    {
        // Ten Rs 3,000 orders at the same moment against Rs 10,000: only three fit.
        var shop = await SetUpAsync(creditLimit: 10_000m);

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => PlaceAsync(shop, quantity: 30)));

        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(3, await CountOrdersAsync(shop));
    }

    [Fact]
    public async Task Orders_for_different_retailers_do_not_share_credit()
    {
        var shop = await SetUpAsync(creditLimit: 5_000m);
        var other = await CreateRetailerAsync(shop, "RET-002", shop.PriceList, 5_000m);

        var first = await PlaceAsync(shop, quantity: 50);
        var second = await PlaceAsync(shop with { Retailer = other }, quantity: 50);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
    }

    // One product at Rs 100 on the retailer's price list.
    private sealed record Shop(RegisteredDistributor Admin, Guid Product, Guid PriceList, Guid Retailer);

    private async Task<Shop> SetUpAsync(decimal? creditLimit)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var shop = new Shop(admin, Guid.Empty, Guid.Empty, Guid.Empty);

        var product = await PostForIdAsync(shop, "/api/v1/products",
            new { sku = "ATTA-5KG", name = "Atta 5kg", unit = ProductUnits.Piece });
        var stock = await AsAdmin(shop).PutAsJsonAsync($"/api/v1/products/{product}/stock", new { stockOnHand = 1000 });
        Assert.Equal(HttpStatusCode.OK, stock.StatusCode);
        var priceList = await PostForIdAsync(shop, "/api/v1/price-lists", new { name = "Retail" });
        var price = await AsAdmin(shop).PutAsJsonAsync(
            $"/api/v1/price-lists/{priceList}/items/{product}", new { price = 100m });
        Assert.Equal(HttpStatusCode.OK, price.StatusCode);

        shop = shop with { Product = product, PriceList = priceList };
        return shop with { Retailer = await CreateRetailerAsync(shop, "RET-001", priceList, creditLimit) };
    }

    private async Task<Guid> CreateRetailerAsync(Shop shop, string code, Guid priceListId, decimal? creditLimit)
    {
        var id = await PostForIdAsync(shop, "/api/v1/retailers",
            new { code, name = $"Store {code}", phone = "+919876543210", priceListId, paymentTermsDays = 30 });

        if (creditLimit is not null)
        {
            var response = await AsAdmin(shop).PutAsJsonAsync(
                $"/api/v1/retailers/{id}/credit-limit", new { creditLimit });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        return id;
    }

    // A new client per call, so concurrent requests don't share one HttpClient.
    private Task<HttpResponseMessage> PlaceAsync(Shop shop, int quantity) =>
        AsRole(shop, EmployeeRoles.SalesStaff).PostAsJsonAsync(OrdersUrl, new
        {
            retailerId = shop.Retailer,
            lines = new[] { new { productId = shop.Product, quantity } }
        });

    private async Task<int> CountOrdersAsync(Shop shop) =>
        (await AsAdmin(shop).GetFromJsonAsync<JsonElement>(OrdersUrl)).GetProperty("totalCount").GetInt32();

    private async Task<Guid> PostForIdAsync(Shop shop, string url, object body)
    {
        var response = await AsAdmin(shop).PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient AsAdmin(Shop shop) =>
        TestAuth.CreateClientWithToken(_factory, shop.Admin.AccessToken);

    private HttpClient AsRole(Shop shop, string role) =>
        TestAuth.CreateClientWithToken(_factory, TestAuth.IssueToken(_factory, shop.Admin.TenantId, role));
}
