using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class OutstandingReportTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string ReportUrl = "/api/v1/reports/outstanding";
    private static readonly string Today = DateTime.UtcNow.ToString("yyyy-MM-dd");

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public OutstandingReportTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Lists_every_retailer_most_owed_first()
    {
        var setup = await SetUpAsync();
        // Overdue: invoiced Rs 100 on 0-day terms, Rs 30 paid.
        var overdue = await CreateRetailerAsync(setup, "RET-A", paymentTermsDays: 0);
        await DispatchAsync(setup, await PlaceAsync(setup, overdue, quantity: 10));
        await PayAsync(setup, overdue, 30m);
        // Rs 50 ordered, not invoiced yet.
        var ordering = await CreateRetailerAsync(setup, "RET-B", paymentTermsDays: 30);
        await PlaceAsync(setup, ordering, quantity: 5);
        var quiet = await CreateRetailerAsync(setup, "RET-C", paymentTermsDays: 30);

        var rows = await ReportAsync(Admin(setup));

        Assert.Equal([overdue, ordering, quiet], rows.Select(r => r.GetProperty("retailerId").GetGuid()));
        var first = rows[0];
        Assert.Equal("RET-A", first.GetProperty("code").GetString());
        Assert.Equal(100m, first.GetProperty("invoiced").GetDecimal());
        Assert.Equal(30m, first.GetProperty("paid").GetDecimal());
        Assert.Equal(70m, first.GetProperty("outstanding").GetDecimal());
        Assert.Equal(70m, first.GetProperty("overdue").GetDecimal());
        Assert.Equal(930m, first.GetProperty("availableCredit").GetDecimal());
        Assert.Equal(50m, rows[1].GetProperty("unbilledOrders").GetDecimal());
        Assert.Equal(0m, rows[1].GetProperty("overdue").GetDecimal());
        Assert.Equal(0m, rows[2].GetProperty("outstanding").GetDecimal());
    }

    [Fact]
    public async Task Only_administrators_and_accounts_staff_see_reports()
    {
        var setup = await SetUpAsync();

        var accounts = await AsRole(setup, EmployeeRoles.AccountsStaff).GetAsync(ReportUrl);
        var sales = await AsRole(setup, EmployeeRoles.SalesStaff).GetAsync(ReportUrl);
        var approver = await AsRole(setup, EmployeeRoles.Approver).GetAsync(ReportUrl);

        Assert.Equal(HttpStatusCode.OK, accounts.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, sales.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, approver.StatusCode);
    }

    [Fact]
    public async Task Another_distributors_retailers_are_not_in_the_report()
    {
        var a = await SetUpAsync();
        var b = await SetUpAsync();
        var retailerOfA = await CreateRetailerAsync(a, "RET-A", paymentTermsDays: 30);
        var retailerOfB = await CreateRetailerAsync(b, "RET-B", paymentTermsDays: 30);
        await PlaceAsync(b, retailerOfB, quantity: 50);
        await PayAsync(b, retailerOfB, 500m);

        var rows = await ReportAsync(Admin(a));

        Assert.Equal(retailerOfA, Assert.Single(rows).GetProperty("retailerId").GetGuid());
        Assert.Equal(0m, rows[0].GetProperty("paid").GetDecimal());
    }

    private sealed record Setup(RegisteredDistributor Admin, Guid Soap, Guid PriceList);

    // Soap at Rs 10 with plenty of stock.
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

        return new Setup(admin, soap, priceList);
    }

    // Rs 1000 credit limit.
    private async Task<Guid> CreateRetailerAsync(Setup setup, string code, int paymentTermsDays)
    {
        var id = await PostForIdAsync(Admin(setup), "/api/v1/retailers",
            new { code, name = $"Store {code}", phone = "+919876543210", priceListId = setup.PriceList, paymentTermsDays });
        Assert.Equal(HttpStatusCode.OK,
            (await Admin(setup).PutAsJsonAsync($"/api/v1/retailers/{id}/credit-limit", new { creditLimit = 1_000m })).StatusCode);
        return id;
    }

    private async Task<Guid> PlaceAsync(Setup setup, Guid retailerId, int quantity) =>
        await PostForIdAsync(Admin(setup), "/api/v1/orders",
            new { retailerId, lines = new[] { new { productId = setup.Soap, quantity } } });

    private async Task DispatchAsync(Setup setup, Guid orderId)
    {
        foreach (var action in new[] { "approve", "dispatch" })
        {
            var response = await Admin(setup).PostAsync($"/api/v1/orders/{orderId}/{action}", null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    private async Task PayAsync(Setup setup, Guid retailerId, decimal amount)
    {
        var response = await Admin(setup).PostAsJsonAsync("/api/v1/payments", new { retailerId, amount, receivedOn = Today });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<List<JsonElement>> ReportAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>($"{ReportUrl}?pageSize=100"))
            .GetProperty("items").EnumerateArray().ToList();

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
