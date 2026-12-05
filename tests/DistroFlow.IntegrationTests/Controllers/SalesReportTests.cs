using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class SalesReportTests : IClassFixture<ApiIntegrationTestFactory>
{
    // New distributors default to India time, so "today" is today there.
    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata")));

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public SalesReportTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Sums_invoiced_lines_per_product_highest_revenue_first()
    {
        var setup = await SetUpAsync();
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

        await DispatchAsync(setup, await PlaceAsync(setup, (setup.Soap, 20), (setup.Oil, 1)));
        await DispatchAsync(setup, await PlaceAsync(setup, (setup.Oil, 5)));
        await PlaceAsync(setup, (setup.Soap, 100)); // ordered, not invoiced: not a sale yet

        var report = await SalesAsync(setup, Today, Today);

        var rows = report.GetProperty("rows").EnumerateArray().ToList();
        Assert.Equal(["OIL-1", "SOAP-1"], rows.Select(r => r.GetProperty("sku").GetString()));
        Assert.Equal(6, rows[0].GetProperty("quantity").GetInt32());
        Assert.Equal(300m, rows[0].GetProperty("revenue").GetDecimal());
        Assert.Equal(20, rows[1].GetProperty("quantity").GetInt32());
        Assert.Equal(2, rows[1].GetProperty("freeQuantity").GetInt32());
        Assert.Equal(200m, rows[1].GetProperty("revenue").GetDecimal());
    }

    [Fact]
    public async Task Invoices_outside_the_range_are_left_out()
    {
        var setup = await SetUpAsync();
        await DispatchAsync(setup, await PlaceAsync(setup, (setup.Soap, 1)));

        var report = await SalesAsync(setup, Today.AddDays(-30), Today.AddDays(-1));

        Assert.Empty(report.GetProperty("rows").EnumerateArray());
    }

    [Fact]
    public async Task Invalid_range_returns_400()
    {
        var setup = await SetUpAsync();

        var reversed = await Admin(setup).GetAsync($"/api/v1/reports/sales?from={Today:yyyy-MM-dd}&to={Today.AddDays(-1):yyyy-MM-dd}");
        var missing = await Admin(setup).GetAsync($"/api/v1/reports/sales?from={Today:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.BadRequest, reversed.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
    }

    [Fact]
    public async Task Another_distributors_sales_are_not_in_the_report()
    {
        var a = await SetUpAsync();
        var b = await SetUpAsync();
        await DispatchAsync(b, await PlaceAsync(b, (b.Soap, 1)));

        var report = await SalesAsync(a, Today, Today);

        Assert.Empty(report.GetProperty("rows").EnumerateArray());
    }

    [Fact]
    public async Task Only_administrators_and_accounts_staff_see_sales()
    {
        var setup = await SetUpAsync();
        var url = $"/api/v1/reports/sales?from={Today:yyyy-MM-dd}&to={Today:yyyy-MM-dd}";

        var accounts = await AsRole(setup, EmployeeRoles.AccountsStaff).GetAsync(url);
        var dispatch = await AsRole(setup, EmployeeRoles.DispatchStaff).GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, accounts.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, dispatch.StatusCode);
    }

    private sealed record Setup(RegisteredDistributor Admin, Guid Soap, Guid Oil, Guid Retailer);

    // Soap Rs 10 and oil Rs 50, plenty of stock, one retailer with plenty of credit.
    private async Task<Setup> SetUpAsync()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var client = TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        var soap = await CreateProductAsync(client, priceList, "SOAP-1", 10m);
        var oil = await CreateProductAsync(client, priceList, "OIL-1", 50m);

        var retailer = await PostForIdAsync(client, "/api/v1/retailers",
            new { code = "RET-1", name = "Store", phone = "+919876543210", priceListId = priceList });
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/retailers/{retailer}/credit-limit", new { creditLimit = 100_000m })).StatusCode);

        return new Setup(admin, soap, oil, retailer);
    }

    private static async Task<Guid> CreateProductAsync(HttpClient client, Guid priceList, string sku, decimal price)
    {
        var id = await PostForIdAsync(client, "/api/v1/products", new { sku, name = sku, unit = ProductUnits.Piece });
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/products/{id}/stock", new { stockOnHand = 1000 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{id}", new { price })).StatusCode);
        return id;
    }

    private async Task<Guid> PlaceAsync(Setup setup, params (Guid ProductId, int Quantity)[] lines) =>
        await PostForIdAsync(Admin(setup), "/api/v1/orders", new
        {
            retailerId = setup.Retailer,
            lines = lines.Select(l => new { productId = l.ProductId, quantity = l.Quantity })
        });

    private async Task DispatchAsync(Setup setup, Guid orderId)
    {
        foreach (var action in new[] { "approve", "dispatch" })
        {
            var response = await Admin(setup).PostAsync($"/api/v1/orders/{orderId}/{action}", null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    private Task<JsonElement> SalesAsync(Setup setup, DateOnly from, DateOnly to) =>
        Admin(setup).GetFromJsonAsync<JsonElement>($"/api/v1/reports/sales?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

    private static async Task<Guid> PostForIdAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient Admin(Setup setup) => TestAuth.CreateClientWithToken(_factory, setup.Admin.AccessToken);

    private HttpClient AsRole(Setup setup, string role) =>
        TestAuth.CreateClientWithToken(_factory, TestAuth.IssueToken(_factory, setup.Admin.TenantId, role));
}
