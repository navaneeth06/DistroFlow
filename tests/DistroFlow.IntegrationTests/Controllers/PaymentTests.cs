using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class PaymentTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string PaymentsUrl = "/api/v1/payments";
    private static readonly string Today = DateTime.UtcNow.ToString("yyyy-MM-dd");

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public PaymentTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Accounts_staff_records_a_payment()
    {
        var setup = await SetUpAsync();

        var response = await AsRole(setup, EmployeeRoles.AccountsStaff).PostAsJsonAsync(PaymentsUrl,
            new { retailerId = setup.Retailer, amount = 250.50m, receivedOn = Today, reference = " UPI-123 " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var listed = Assert.Single(await ListAsync(setup));
        Assert.Equal(250.50m, listed.GetProperty("amount").GetDecimal());
        Assert.Equal(Today, listed.GetProperty("receivedOn").GetString());
        Assert.Equal("UPI-123", listed.GetProperty("reference").GetString());
    }

    [Fact]
    public async Task Payment_more_than_the_outstanding_is_refused()
    {
        var setup = await SetUpAsync();

        var response = await Admin(setup).PostAsJsonAsync(PaymentsUrl,
            new { retailerId = setup.Retailer, amount = 1_000.01m, receivedOn = Today });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Payment is more than the outstanding balance of 1000.00.", problem.GetProperty("detail").GetString());
        Assert.Empty(await ListAsync(setup));
    }

    [Fact]
    public async Task Paying_off_the_whole_outstanding_is_accepted_and_nothing_more()
    {
        var setup = await SetUpAsync();

        await PayAsync(setup, 1_000m);
        var extra = await Admin(setup).PostAsJsonAsync(PaymentsUrl, new { retailerId = setup.Retailer, amount = 1m, receivedOn = Today });

        Assert.Equal(HttpStatusCode.Conflict, extra.StatusCode);
        Assert.Single(await ListAsync(setup));
    }

    [Fact]
    public async Task Concurrent_payments_cannot_overpay()
    {
        // Five Rs 300 payments at once against Rs 1,000 owed: only three fit.
        var setup = await SetUpAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            Admin(setup).PostAsJsonAsync(PaymentsUrl, new { retailerId = setup.Retailer, amount = 300m, receivedOn = Today })));

        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(3, (await ListAsync(setup)).Count);
    }

    [Fact]
    public async Task Only_administrators_and_accounts_staff_record_payments()
    {
        var setup = await SetUpAsync();
        var body = new { retailerId = setup.Retailer, amount = 10m, receivedOn = Today };

        var sales = await AsRole(setup, EmployeeRoles.SalesStaff).PostAsJsonAsync(PaymentsUrl, body);
        var approver = await AsRole(setup, EmployeeRoles.Approver).PostAsJsonAsync(PaymentsUrl, body);
        var view = await AsRole(setup, EmployeeRoles.SalesStaff).GetAsync($"{PaymentsUrl}?retailerId={setup.Retailer}");

        Assert.Equal(HttpStatusCode.Forbidden, sales.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, approver.StatusCode);
        Assert.Equal(HttpStatusCode.OK, view.StatusCode);
    }

    [Fact]
    public async Task Invalid_payment_returns_400()
    {
        var setup = await SetUpAsync();

        var zero = await Admin(setup).PostAsJsonAsync(PaymentsUrl, new { retailerId = setup.Retailer, amount = 0m, receivedOn = Today });
        var tooPrecise = await Admin(setup).PostAsJsonAsync(PaymentsUrl, new { retailerId = setup.Retailer, amount = 10.005m, receivedOn = Today });
        var noDate = await Admin(setup).PostAsJsonAsync(PaymentsUrl, new { retailerId = setup.Retailer, amount = 10m });
        var noRetailer = await Admin(setup).PostAsJsonAsync(PaymentsUrl, new { retailerId = Guid.NewGuid(), amount = 10m, receivedOn = Today });

        Assert.Equal(HttpStatusCode.BadRequest, zero.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooPrecise.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noDate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noRetailer.StatusCode);
        Assert.Empty(await ListAsync(setup));
    }

    [Fact]
    public async Task Another_distributors_payments_are_not_visible()
    {
        var a = await SetUpAsync();
        var b = await SetUpAsync();
        await PayAsync(b, 100m);

        var payToB = await Admin(a).PostAsJsonAsync(PaymentsUrl, new { retailerId = b.Retailer, amount = 10m, receivedOn = Today });

        Assert.Empty(await ListAsync(a));
        Assert.Equal(HttpStatusCode.BadRequest, payToB.StatusCode);
        Assert.Single(await ListAsync(b));
    }

    private sealed record Setup(RegisteredDistributor Admin, Guid Retailer);

    // A retailer with one Rs 1,000 order, so there is something to pay.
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
        var retailer = await PostForIdAsync(client, "/api/v1/retailers",
            new { code = "RET-1", name = "Store", phone = "+919876543210", priceListId = priceList });
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/retailers/{retailer}/credit-limit", new { creditLimit = 5_000m })).StatusCode);
        await PostForIdAsync(client, "/api/v1/orders",
            new { retailerId = retailer, lines = new[] { new { productId = soap, quantity = 100 } } });

        return new Setup(admin, retailer);
    }

    private async Task PayAsync(Setup setup, decimal amount)
    {
        var response = await Admin(setup).PostAsJsonAsync(PaymentsUrl, new { retailerId = setup.Retailer, amount, receivedOn = Today });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task<List<JsonElement>> ListAsync(Setup setup) =>
        (await Admin(setup).GetFromJsonAsync<JsonElement>($"{PaymentsUrl}?pageSize=100"))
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
