using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class ShopOrderTests : IClassFixture<ApiIntegrationTestFactory>
{
    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public ShopOrderTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Retailer_sees_only_active_products_of_their_own_price_list_with_offers()
    {
        var shop = await SetUpAsync();
        var hidden = await CreateProductAsync(shop, "HIDDEN-1");       // on another price list only
        var wholesale = await PostForIdAsync(shop, "/api/v1/price-lists", new { name = "Wholesale" });
        await SetPriceAsync(shop, wholesale, hidden, 10m);
        await AsAdmin(shop).PostAsync($"/api/v1/products/{shop.Oil}/deactivate", null);
        await PostForIdAsync(shop, "/api/v1/schemes", new
        {
            name = "Buy 10 get 1",
            productId = shop.Soap,
            type = SchemeTypes.BuyXGetYFree,
            buyQuantity = 10,
            freeQuantity = 1,
            validFrom = DateTimeOffset.UtcNow.AddDays(-1),
            validTo = DateTimeOffset.UtcNow.AddDays(30)
        });

        var products = await AsRetailer(shop).GetFromJsonAsync<JsonElement>("/api/v1/shop/products");

        var product = Assert.Single(products.GetProperty("items").EnumerateArray());
        Assert.Equal("SOAP-100G", product.GetProperty("sku").GetString());
        Assert.Equal(32m, product.GetProperty("price").GetDecimal());
        var offer = Assert.Single(product.GetProperty("offers").EnumerateArray());
        Assert.Equal(10, offer.GetProperty("buyQuantity").GetInt32());
    }

    [Fact]
    public async Task Retailer_places_an_order_for_themselves_through_the_same_pricing()
    {
        var shop = await SetUpAsync();
        var employeeOrder = await PlaceAsEmployeeAsync(shop);

        var response = await AsRetailer(shop).PostAsJsonAsync("/api/v1/shop/orders", Lines(shop.Soap, 10));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(shop.Retailer, order.GetProperty("retailerId").GetGuid());
        Assert.Equal(320m, order.GetProperty("total").GetDecimal());
        Assert.Equal("ORD-000002", order.GetProperty("orderNumber").GetString()); // shares the distributor's sequence
        Assert.Equal("ORD-000001", employeeOrder.GetProperty("orderNumber").GetString());

        var seenByStaff = await AsAdmin(shop).GetAsync($"/api/v1/orders/{order.GetProperty("id").GetGuid()}");
        Assert.Equal(HttpStatusCode.OK, seenByStaff.StatusCode);
    }

    [Fact]
    public async Task A_retailer_id_in_the_body_is_ignored()
    {
        var shop = await SetUpAsync();
        var otherRetailer = await CreateRetailerAsync(shop, "RET-002");

        var response = await AsRetailer(shop).PostAsJsonAsync("/api/v1/shop/orders", new
        {
            retailerId = otherRetailer,
            lines = new[] { new { productId = shop.Soap, quantity = 1 } }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(shop.Retailer,
            (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("retailerId").GetGuid());
    }

    [Fact]
    public async Task Retailer_orders_are_held_to_the_credit_limit()
    {
        var shop = await SetUpAsync(creditLimit: 300m);

        var response = await AsRetailer(shop).PostAsJsonAsync("/api/v1/shop/orders", Lines(shop.Soap, 10));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Product_not_on_the_retailers_price_list_returns_400()
    {
        var shop = await SetUpAsync();
        var notListed = await CreateProductAsync(shop, "RICE-5KG");

        var response = await AsRetailer(shop).PostAsJsonAsync("/api/v1/shop/orders", Lines(notListed, 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Employees_and_anonymous_callers_cannot_use_shop_endpoints()
    {
        var shop = await SetUpAsync();

        var employee = await AsAdmin(shop).GetAsync("/api/v1/shop/products");
        var anonymous = await _anonymous.GetAsync("/api/v1/shop/products");

        Assert.Equal(HttpStatusCode.Forbidden, employee.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task A_retailer_cannot_see_another_retailers_prices_through_the_staff_catalogue()
    {
        var shop = await SetUpAsync();
        var other = await CreateRetailerAsync(shop, "RET-002");

        var response = await AsRetailer(shop).GetAsync($"/api/v1/retailers/{other}/catalogue");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // Soap Rs 32 and Oil Rs 150 on a Retail price list; one retailer on it with a session token.
    private sealed record Shop(
        RegisteredDistributor Admin, Guid Soap, Guid Oil, Guid PriceList, Guid Retailer, string RetailerToken);

    [Fact]
    public async Task Shop_products_are_searched_and_paged_in_the_database()
    {
        var shop = await SetUpAsync();
        var rice = await CreateProductAsync(shop, "RICE-5KG");
        await SetPriceAsync(shop, shop.PriceList, rice, 520m);

        var search = await AsRetailer(shop).GetFromJsonAsync<JsonElement>("/api/v1/shop/products?search=oil");
        var page2 = await AsRetailer(shop).GetFromJsonAsync<JsonElement>("/api/v1/shop/products?page=2&pageSize=2");

        Assert.Equal("OIL-1L", Assert.Single(search.GetProperty("items").EnumerateArray()).GetProperty("sku").GetString());
        Assert.Equal(3, page2.GetProperty("totalCount").GetInt32());
        Assert.Equal("SOAP-100G", Assert.Single(page2.GetProperty("items").EnumerateArray()).GetProperty("sku").GetString());
    }

    [Fact]
    public async Task Search_does_not_reveal_products_missing_from_the_retailers_list()
    {
        var shop = await SetUpAsync();
        var hidden = await CreateProductAsync(shop, "HIDDEN-1");
        var wholesale = await PostForIdAsync(shop, "/api/v1/price-lists", new { name = "Wholesale" });
        await SetPriceAsync(shop, wholesale, hidden, 10m);

        var result = await AsRetailer(shop).GetFromJsonAsync<JsonElement>("/api/v1/shop/products?search=hidden");

        Assert.Empty(result.GetProperty("items").EnumerateArray());
    }

    private async Task<Shop> SetUpAsync(decimal creditLimit = 100_000m)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var shop = new Shop(admin, Guid.Empty, Guid.Empty, Guid.Empty, Guid.Empty, "");

        var soap = await CreateProductAsync(shop, "SOAP-100G");
        var oil = await CreateProductAsync(shop, "OIL-1L");
        var priceList = await PostForIdAsync(shop, "/api/v1/price-lists", new { name = "Retail" });
        await SetPriceAsync(shop, priceList, soap, 32m);
        await SetPriceAsync(shop, priceList, oil, 150m);
        shop = shop with { Soap = soap, Oil = oil, PriceList = priceList };

        var retailer = await CreateRetailerAsync(shop, "RET-001", creditLimit);
        return shop with { Retailer = retailer, RetailerToken = await StartSessionAsync(shop, retailer) };
    }

    private async Task<string> StartSessionAsync(Shop shop, Guid retailer)
    {
        var link = await AsAdmin(shop).PostAsync($"/api/v1/retailers/{retailer}/order-link", null);
        var linkToken = (await link.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!
            .Split('/').Last();

        var session = await _anonymous.PostAsJsonAsync("/api/v1/shop/session", new { token = linkToken });
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        return (await session.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }

    private async Task<JsonElement> PlaceAsEmployeeAsync(Shop shop)
    {
        var response = await AsAdmin(shop).PostAsJsonAsync("/api/v1/orders", new
        {
            retailerId = shop.Retailer,
            lines = new[] { new { productId = shop.Soap, quantity = 1 } }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static object Lines(Guid productId, int quantity) =>
        new { lines = new[] { new { productId, quantity } } };

    private async Task<Guid> CreateRetailerAsync(Shop shop, string code, decimal creditLimit = 100_000m)
    {
        var id = await PostForIdAsync(shop, "/api/v1/retailers",
            new { code, name = $"Store {code}", phone = "+919876543210", priceListId = shop.PriceList });
        var limit = await AsAdmin(shop).PutAsJsonAsync($"/api/v1/retailers/{id}/credit-limit", new { creditLimit });
        Assert.Equal(HttpStatusCode.OK, limit.StatusCode);
        return id;
    }

    // Plenty of stock, so these tests are only about what they name.
    private async Task<Guid> CreateProductAsync(Shop shop, string sku)
    {
        var id = await PostForIdAsync(shop, "/api/v1/products", new { sku, name = $"Product {sku}", unit = ProductUnits.Piece });
        var stock = await AsAdmin(shop).PutAsJsonAsync($"/api/v1/products/{id}/stock", new { stockOnHand = 1000 });
        Assert.Equal(HttpStatusCode.OK, stock.StatusCode);
        return id;
    }

    private async Task SetPriceAsync(Shop shop, Guid priceListId, Guid productId, decimal price)
    {
        var response = await AsAdmin(shop).PutAsJsonAsync(
            $"/api/v1/price-lists/{priceListId}/items/{productId}", new { price });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<Guid> PostForIdAsync(Shop shop, string url, object body)
    {
        var response = await AsAdmin(shop).PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient AsAdmin(Shop shop) => TestAuth.CreateClientWithToken(_factory, shop.Admin.AccessToken);

    private HttpClient AsRetailer(Shop shop) => TestAuth.CreateClientWithToken(_factory, shop.RetailerToken);
}
