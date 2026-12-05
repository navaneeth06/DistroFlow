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

    // One retailer is all a payment needs.
    private async Task<Setup> SetUpAsync()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var client = TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        var retailer = await PostForIdAsync(client, "/api/v1/retailers",
            new { code = "RET-1", name = "Store", phone = "+919876543210", priceListId = priceList });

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
