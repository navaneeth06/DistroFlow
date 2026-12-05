using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class StockReservationTests : IClassFixture<ApiIntegrationTestFactory>
{
    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public StockReservationTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Placing_an_order_reserves_its_stock()
    {
        var setup = await SetUpAsync(stock: 50);
        var retailer = await CreateRetailerAsync(setup, "RET-1");

        var response = await PlaceAsync(setup, retailer, (setup.Soap, 12));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var soap = await GetProductAsync(setup, setup.Soap);
        Assert.Equal(50, soap.GetProperty("stockOnHand").GetInt32());
        Assert.Equal(12, soap.GetProperty("stockReserved").GetInt32());
        Assert.Equal(38, soap.GetProperty("stockAvailable").GetInt32());
    }

    [Fact]
    public async Task Free_units_from_an_offer_are_reserved_too()
    {
        var setup = await SetUpAsync(stock: 50);
        var retailer = await CreateRetailerAsync(setup, "RET-1");
        var scheme = await Admin(setup).PostAsJsonAsync("/api/v1/schemes", new
        {
            name = "Buy 10 get 1",
            productId = setup.Soap,
            type = SchemeTypes.BuyXGetYFree,
            buyQuantity = 10,
            freeQuantity = 1,
            validFrom = DateTime.UtcNow.AddDays(-1),
            validTo = DateTime.UtcNow.AddDays(30)
        });
        Assert.Equal(HttpStatusCode.Created, scheme.StatusCode);

        await PlaceAsync(setup, retailer, (setup.Soap, 20));

        Assert.Equal(22, (await GetProductAsync(setup, setup.Soap)).GetProperty("stockReserved").GetInt32());
    }

    [Fact]
    public async Task Not_enough_stock_returns_409_and_reserves_nothing()
    {
        var setup = await SetUpAsync(stock: 5);
        var retailer = await CreateRetailerAsync(setup, "RET-1");

        // Oil has stock, soap doesn't: the oil reservation must be rolled back with the order.
        var response = await PlaceAsync(setup, retailer, (setup.Oil, 2), (setup.Soap, 6));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("SOAP-1: 5 available, 6 needed", problem.GetProperty("detail").GetString());
        Assert.Equal(0, (await GetProductAsync(setup, setup.Oil)).GetProperty("stockReserved").GetInt32());
        Assert.Equal(0, (await GetProductAsync(setup, setup.Soap)).GetProperty("stockReserved").GetInt32());
    }

    [Fact]
    public async Task Concurrent_orders_cannot_oversell()
    {
        // Ten retailers order 1 each at the same moment, with only 5 in stock. Different retailers,
        // because orders for one retailer already queue on its credit-check lock and wouldn't race.
        var setup = await SetUpAsync(stock: 5);
        var retailers = new List<Guid>();
        for (var i = 0; i < 10; i++)
            retailers.Add(await CreateRetailerAsync(setup, $"RET-{i}"));

        var responses = await Task.WhenAll(retailers.Select(r => PlaceAsync(setup, r, (setup.Soap, 1))));

        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var soap = await GetProductAsync(setup, setup.Soap);
        Assert.Equal(5, soap.GetProperty("stockReserved").GetInt32());
        Assert.Equal(0, soap.GetProperty("stockAvailable").GetInt32());
    }

    [Fact]
    public async Task Stock_on_hand_cannot_go_below_what_orders_reserved()
    {
        var setup = await SetUpAsync(stock: 20);
        var retailer = await CreateRetailerAsync(setup, "RET-1");
        await PlaceAsync(setup, retailer, (setup.Soap, 8));

        var tooLow = await Admin(setup).PutAsJsonAsync($"/api/v1/products/{setup.Soap}/stock", new { stockOnHand = 7 });
        var justEnough = await Admin(setup).PutAsJsonAsync($"/api/v1/products/{setup.Soap}/stock", new { stockOnHand = 8 });

        Assert.Equal(HttpStatusCode.Conflict, tooLow.StatusCode);
        Assert.Equal(HttpStatusCode.OK, justEnough.StatusCode);
    }

    [Fact]
    public async Task Cancelling_an_order_gives_its_stock_back()
    {
        var setup = await SetUpAsync(stock: 50);
        var retailer = await CreateRetailerAsync(setup, "RET-1");
        var order = await PlaceForIdAsync(setup, retailer, (setup.Soap, 12));
        await MoveAsync(setup, order, "approve");

        await MoveAsync(setup, order, "cancel");

        var soap = await GetProductAsync(setup, setup.Soap);
        Assert.Equal(50, soap.GetProperty("stockOnHand").GetInt32());
        Assert.Equal(0, soap.GetProperty("stockReserved").GetInt32());
    }

    [Fact]
    public async Task Dispatch_takes_the_units_out_of_the_warehouse()
    {
        var setup = await SetUpAsync(stock: 50);
        var retailer = await CreateRetailerAsync(setup, "RET-1");
        var order = await PlaceForIdAsync(setup, retailer, (setup.Soap, 12), (setup.Oil, 3));
        await MoveAsync(setup, order, "approve");

        await MoveAsync(setup, order, "dispatch");
        await MoveAsync(setup, order, "deliver");

        var soap = await GetProductAsync(setup, setup.Soap);
        Assert.Equal(38, soap.GetProperty("stockOnHand").GetInt32());
        Assert.Equal(0, soap.GetProperty("stockReserved").GetInt32());
        Assert.Equal(997, (await GetProductAsync(setup, setup.Oil)).GetProperty("stockOnHand").GetInt32());
    }

    [Fact]
    public async Task Concurrent_cancels_give_stock_back_only_once()
    {
        // Two orders of 10 hold 20. Five people cancel the first at once: only 10 may come back.
        var setup = await SetUpAsync(stock: 50);
        var retailer = await CreateRetailerAsync(setup, "RET-1");
        var first = await PlaceForIdAsync(setup, retailer, (setup.Soap, 10));
        await PlaceForIdAsync(setup, retailer, (setup.Soap, 10));

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => Admin(setup).PostAsync($"/api/v1/orders/{first}/cancel", null)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(10, (await GetProductAsync(setup, setup.Soap)).GetProperty("stockReserved").GetInt32());
    }

    private sealed record Setup(RegisteredDistributor Admin, Guid Soap, Guid Oil, Guid PriceList);

    // Soap has the given stock, oil has plenty; both Rs 10 on one price list.
    private async Task<Setup> SetUpAsync(int stock)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var client = TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

        var soap = await CreateProductAsync(client, "SOAP-1", stock);
        var oil = await CreateProductAsync(client, "OIL-1", 1000);
        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        foreach (var product in new[] { soap, oil })
        {
            var price = await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{product}", new { price = 10m });
            Assert.Equal(HttpStatusCode.OK, price.StatusCode);
        }

        return new Setup(admin, soap, oil, priceList);
    }

    private async Task<Guid> CreateRetailerAsync(Setup setup, string code)
    {
        var id = await PostForIdAsync(Admin(setup), "/api/v1/retailers",
            new { code, name = $"Store {code}", phone = "+919876543210", priceListId = setup.PriceList });
        var limit = await Admin(setup).PutAsJsonAsync($"/api/v1/retailers/{id}/credit-limit", new { creditLimit = 100_000m });
        Assert.Equal(HttpStatusCode.OK, limit.StatusCode);
        return id;
    }

    private static async Task<Guid> CreateProductAsync(HttpClient client, string sku, int stock)
    {
        var id = await PostForIdAsync(client, "/api/v1/products", new { sku, name = sku, unit = ProductUnits.Piece });
        var response = await client.PutAsJsonAsync($"/api/v1/products/{id}/stock", new { stockOnHand = stock });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return id;
    }

    // A fresh client per call, so concurrent requests don't share one HttpClient's state.
    private Task<HttpResponseMessage> PlaceAsync(Setup setup, Guid retailerId, params (Guid ProductId, int Quantity)[] lines) =>
        Admin(setup).PostAsJsonAsync("/api/v1/orders", new
        {
            retailerId,
            lines = lines.Select(l => new { productId = l.ProductId, quantity = l.Quantity })
        });

    private async Task<Guid> PlaceForIdAsync(Setup setup, Guid retailerId, params (Guid ProductId, int Quantity)[] lines)
    {
        var response = await PlaceAsync(setup, retailerId, lines);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task MoveAsync(Setup setup, Guid orderId, string action)
    {
        var response = await Admin(setup).PostAsync($"/api/v1/orders/{orderId}/{action}", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private Task<JsonElement> GetProductAsync(Setup setup, Guid id) =>
        Admin(setup).GetFromJsonAsync<JsonElement>($"/api/v1/products/{id}");

    private static async Task<Guid> PostForIdAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient Admin(Setup setup) => TestAuth.CreateClientWithToken(_factory, setup.Admin.AccessToken);
}
