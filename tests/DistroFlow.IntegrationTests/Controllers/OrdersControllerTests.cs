using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class OrdersControllerTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string OrdersUrl = "/api/v1/orders";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public OrdersControllerTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Sales_staff_places_an_order_priced_from_the_price_list_with_schemes()
    {
        var shop = await SetUpShopAsync();
        await CreateSchemeAsync(shop, shop.Soap, new { type = SchemeTypes.BuyXGetYFree, buyQuantity = 10, freeQuantity = 1 });
        await CreateSchemeAsync(shop, shop.Oil, new { type = SchemeTypes.VolumeDiscount, minQuantity = 50, discountPercent = 5 });

        var response = await AsRole(shop, EmployeeRoles.SalesStaff).PostAsJsonAsync(OrdersUrl, new
        {
            retailerId = shop.Retailer,
            lines = new[]
            {
                new { productId = shop.Soap, quantity = 25 },
                new { productId = shop.Oil, quantity = 50 }
            }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Placed", order.GetProperty("status").GetString());
        Assert.Equal(8_300m, order.GetProperty("subtotal").GetDecimal());
        Assert.Equal(375m, order.GetProperty("discountTotal").GetDecimal());
        Assert.Equal(7_925m, order.GetProperty("total").GetDecimal());

        var lines = order.GetProperty("lines").EnumerateArray().ToList();
        var soap = lines.Single(l => l.GetProperty("sku").GetString() == "SOAP-100G");
        Assert.Equal(32m, soap.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(2, soap.GetProperty("freeQuantity").GetInt32());
        Assert.Equal(800m, soap.GetProperty("lineTotal").GetDecimal());
        var oil = lines.Single(l => l.GetProperty("sku").GetString() == "OIL-1L");
        Assert.Equal(375m, oil.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(7_125m, oil.GetProperty("lineTotal").GetDecimal());
    }

    [Fact]
    public async Task Each_retailer_pays_the_price_of_its_own_price_list()
    {
        var shop = await SetUpShopAsync();
        var wholesale = await CreatePriceListAsync(shop, "Wholesale");
        await SetPriceAsync(shop, wholesale, shop.Soap, 28m);
        var supermarket = await CreateRetailerAsync(shop, "RET-WH", wholesale);

        var retailOrder = await PlaceAsync(shop, shop.Retailer, shop.Soap, 10);
        var wholesaleOrder = await PlaceAsync(shop, supermarket, shop.Soap, 10);

        Assert.Equal(320m, retailOrder.GetProperty("total").GetDecimal());
        Assert.Equal(280m, wholesaleOrder.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task A_later_price_change_does_not_alter_a_placed_order()
    {
        var shop = await SetUpShopAsync();
        var placed = await PlaceAsync(shop, shop.Retailer, shop.Soap, 10);

        await SetPriceAsync(shop, shop.PriceList, shop.Soap, 40m);

        var order = await AsAdmin(shop).GetFromJsonAsync<JsonElement>(
            $"{OrdersUrl}/{placed.GetProperty("id").GetGuid()}");
        Assert.Equal(320m, order.GetProperty("total").GetDecimal());
        Assert.Equal(32m, order.GetProperty("lines")[0].GetProperty("unitPrice").GetDecimal());
    }

    [Fact]
    public async Task Product_not_on_the_retailers_price_list_returns_400()
    {
        var shop = await SetUpShopAsync();
        var rice = await CreateProductAsync(shop, "RICE-5KG");

        var response = await AsAdmin(shop).PostAsJsonAsync(OrdersUrl, Order(shop.Retailer, rice, 1));

        await AssertLineErrorAsync(response);
    }

    [Fact]
    public async Task Inactive_product_returns_400()
    {
        var shop = await SetUpShopAsync();
        await AsAdmin(shop).PostAsync($"/api/v1/products/{shop.Soap}/deactivate", null);

        var response = await AsAdmin(shop).PostAsJsonAsync(OrdersUrl, Order(shop.Retailer, shop.Soap, 1));

        await AssertLineErrorAsync(response);
    }

    [Fact]
    public async Task Another_distributors_retailer_or_product_is_rejected()
    {
        var a = await SetUpShopAsync();
        var b = await SetUpShopAsync();

        var otherRetailer = await AsAdmin(a).PostAsJsonAsync(OrdersUrl, Order(b.Retailer, a.Soap, 1));
        var otherProduct = await AsAdmin(a).PostAsJsonAsync(OrdersUrl, Order(a.Retailer, b.Soap, 1));

        Assert.Equal(HttpStatusCode.BadRequest, otherRetailer.StatusCode);
        Assert.True((await otherRetailer.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("errors").TryGetProperty("RetailerId", out _));
        await AssertLineErrorAsync(otherProduct);
    }

    [Fact]
    public async Task Invalid_order_returns_400()
    {
        var shop = await SetUpShopAsync();
        var admin = AsAdmin(shop);

        var noLines = await admin.PostAsJsonAsync(OrdersUrl, new { retailerId = shop.Retailer, lines = Array.Empty<object>() });
        var zeroQuantity = await admin.PostAsJsonAsync(OrdersUrl, Order(shop.Retailer, shop.Soap, 0));
        var duplicate = await admin.PostAsJsonAsync(OrdersUrl, new
        {
            retailerId = shop.Retailer,
            lines = new[] { new { productId = shop.Soap, quantity = 1 }, new { productId = shop.Soap, quantity = 2 } }
        });
        var noRetailer = await admin.PostAsJsonAsync(OrdersUrl, new { lines = new[] { new { productId = shop.Soap, quantity = 1 } } });

        Assert.Equal(HttpStatusCode.BadRequest, noLines.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, zeroQuantity.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noRetailer.StatusCode);
    }

    [Fact]
    public async Task Any_employee_can_view_but_only_order_takers_can_place_orders()
    {
        var shop = await SetUpShopAsync();
        var placed = await PlaceAsync(shop, shop.Retailer, shop.Soap, 1);
        var dispatch = AsRole(shop, EmployeeRoles.DispatchStaff);

        var view = await dispatch.GetAsync($"{OrdersUrl}/{placed.GetProperty("id").GetGuid()}");
        var place = await dispatch.PostAsJsonAsync(OrdersUrl, Order(shop.Retailer, shop.Soap, 1));

        Assert.Equal(HttpStatusCode.OK, view.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, place.StatusCode);
    }

    [Fact]
    public async Task Another_distributors_order_is_not_visible()
    {
        var a = await SetUpShopAsync();
        var b = await SetUpShopAsync();
        var orderOfB = await PlaceAsync(b, b.Retailer, b.Soap, 1);

        var list = await AsAdmin(a).GetFromJsonAsync<JsonElement>(OrdersUrl);
        var get = await AsAdmin(a).GetAsync($"{OrdersUrl}/{orderOfB.GetProperty("id").GetGuid()}");

        Assert.Empty(list.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task List_is_paged_newest_first()
    {
        var shop = await SetUpShopAsync();
        await PlaceAsync(shop, shop.Retailer, shop.Soap, 1);
        await PlaceAsync(shop, shop.Retailer, shop.Soap, 2);
        var newest = await PlaceAsync(shop, shop.Retailer, shop.Soap, 3);

        var page1 = await AsAdmin(shop).GetFromJsonAsync<JsonElement>($"{OrdersUrl}?page=1&pageSize=2");

        Assert.Equal(3, page1.GetProperty("totalCount").GetInt32());
        Assert.Equal(newest.GetProperty("id").GetGuid(), page1.GetProperty("items")[0].GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Orders_are_numbered_per_distributor_without_gaps()
    {
        var a = await SetUpShopAsync();
        var b = await SetUpShopAsync();

        var first = await PlaceAsync(a, a.Retailer, a.Soap, 1);
        var rejected = await AsAdmin(a).PostAsJsonAsync(OrdersUrl, Order(a.Retailer, Guid.NewGuid(), 1));
        var second = await PlaceAsync(a, a.Retailer, a.Soap, 1);
        var otherDistributor = await PlaceAsync(b, b.Retailer, b.Soap, 1);

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal("ORD-000001", first.GetProperty("orderNumber").GetString());
        Assert.Equal("ORD-000002", second.GetProperty("orderNumber").GetString());
        Assert.Equal("ORD-000001", otherDistributor.GetProperty("orderNumber").GetString());
    }

    [Fact]
    public async Task Concurrent_orders_get_unique_consecutive_numbers()
    {
        var shop = await SetUpShopAsync();
        var other = await CreateRetailerAsync(shop, "RET-002", shop.PriceList);

        // Two retailers, so the orders aren't already queued by the retailer lock.
        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(i =>
            AsAdmin(shop).PostAsJsonAsync(OrdersUrl, Order(i % 2 == 0 ? shop.Retailer : other, shop.Soap, 1))));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var numbers = new List<string?>();
        foreach (var response in responses)
            numbers.Add((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderNumber").GetString());

        Assert.Equal(Enumerable.Range(1, 10).Select(n => $"ORD-{n:D6}"), numbers.Order());
    }

    [Fact]
    public async Task Orders_require_login()
    {
        var response = await _anonymous.GetAsync(OrdersUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // A distributor with Soap (Rs 32) and Oil (Rs 150) on a Retail price list, and one retailer on it.
    private sealed record Shop(RegisteredDistributor Admin, Guid Soap, Guid Oil, Guid PriceList, Guid Retailer);

    private async Task<Shop> SetUpShopAsync()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var shop = new Shop(admin, Guid.Empty, Guid.Empty, Guid.Empty, Guid.Empty);

        var soap = await CreateProductAsync(shop, "SOAP-100G");
        var oil = await CreateProductAsync(shop, "OIL-1L");
        var priceList = await CreatePriceListAsync(shop, "Retail");
        await SetPriceAsync(shop, priceList, soap, 32m);
        await SetPriceAsync(shop, priceList, oil, 150m);
        var retailer = await CreateRetailerAsync(shop, "RET-001", priceList);

        return new Shop(admin, soap, oil, priceList, retailer);
    }

    private static object Order(Guid retailerId, Guid productId, int quantity) =>
        new { retailerId, lines = new[] { new { productId, quantity } } };

    private async Task<JsonElement> PlaceAsync(Shop shop, Guid retailerId, Guid productId, int quantity)
    {
        var response = await AsAdmin(shop).PostAsJsonAsync(OrdersUrl, Order(retailerId, productId, quantity));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task AssertLineErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("Lines[0].ProductId", out _));
    }

    // Plenty of stock, so these tests are only about what they name.
    private async Task<Guid> CreateProductAsync(Shop shop, string sku)
    {
        var id = await PostForIdAsync(shop, "/api/v1/products", new { sku, name = $"Product {sku}", unit = ProductUnits.Piece });
        var stock = await AsAdmin(shop).PutAsJsonAsync($"/api/v1/products/{id}/stock", new { stockOnHand = 1000 });
        Assert.Equal(HttpStatusCode.OK, stock.StatusCode);
        return id;
    }

    private async Task<Guid> CreatePriceListAsync(Shop shop, string name) =>
        await PostForIdAsync(shop, "/api/v1/price-lists", new { name });

    // With enough credit that these tests never hit the limit.
    private async Task<Guid> CreateRetailerAsync(Shop shop, string code, Guid priceListId)
    {
        var id = await PostForIdAsync(shop, "/api/v1/retailers",
            new { code, name = $"Store {code}", phone = "+919876543210", priceListId, paymentTermsDays = 30 });

        var response = await AsAdmin(shop).PutAsJsonAsync(
            $"/api/v1/retailers/{id}/credit-limit", new { creditLimit = 10_000_000m });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return id;
    }

    private async Task SetPriceAsync(Shop shop, Guid priceListId, Guid productId, decimal price)
    {
        var response = await AsAdmin(shop).PutAsJsonAsync(
            $"/api/v1/price-lists/{priceListId}/items/{productId}", new { price });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task CreateSchemeAsync(Shop shop, Guid productId, object rule)
    {
        var body = JsonSerializer.SerializeToElement(rule).EnumerateObject()
            .ToDictionary(p => p.Name, p => (object?)p.Value);
        body["name"] = "Test scheme";
        body["productId"] = productId;
        body["validFrom"] = DateTimeOffset.UtcNow.AddDays(-1);
        body["validTo"] = DateTimeOffset.UtcNow.AddDays(30);

        await PostForIdAsync(shop, "/api/v1/schemes", body);
    }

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
