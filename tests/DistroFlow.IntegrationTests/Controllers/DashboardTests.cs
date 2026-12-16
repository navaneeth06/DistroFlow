using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.Infrastructure.Persistence;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Controllers;

public class DashboardTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string WorkUrl = "/api/v1/dashboard/work";
    private const string MoneyUrl = "/api/v1/dashboard/money";
    private const string TrendUrl = "/api/v1/dashboard/sales-trend";
    private static readonly string Today = DateTime.UtcNow.ToString("yyyy-MM-dd");

    // New distributors default to India time.
    private static readonly TimeZoneInfo India = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public DashboardTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Work_counts_orders_waiting_on_each_step_and_low_stock()
    {
        var setup = await SetUpAsync();
        var retailer = await CreateRetailerAsync(setup, "RET-1", paymentTermsDays: 30);
        await PlaceAsync(setup, retailer, quantity: 1);
        await MoveAsync(setup, await PlaceAsync(setup, retailer, quantity: 1), "approve");
        await MoveAsync(setup, await PlaceAsync(setup, retailer, quantity: 1), "approve", "dispatch");

        await CreateProductAsync(setup, "LOW-1", stockOnHand: 10);
        await CreateProductAsync(setup, "LOW-2", stockOnHand: 3);
        await CreateProductAsync(setup, "OK-1", stockOnHand: 11);
        var inactive = await CreateProductAsync(setup, "OLD-1", stockOnHand: 0);
        Assert.Equal(HttpStatusCode.OK, (await Admin(setup).PostAsync($"/api/v1/products/{inactive}/deactivate", null)).StatusCode);

        var work = await Admin(setup).GetFromJsonAsync<JsonElement>(WorkUrl);

        Assert.Equal(1, work.GetProperty("awaitingApproval").GetInt32());
        Assert.Equal(1, work.GetProperty("awaitingDispatch").GetInt32());
        Assert.Equal(2, work.GetProperty("lowStock").GetInt32());
        Assert.Equal(10, work.GetProperty("lowStockAt").GetInt32());
        var listed = work.GetProperty("lowStockProducts").EnumerateArray().ToList();
        Assert.Equal(["LOW-2", "LOW-1"], listed.Select(p => p.GetProperty("sku").GetString()));
        Assert.Equal([3, 10], listed.Select(p => p.GetProperty("available").GetInt32()));
    }

    [Fact]
    public async Task Money_totals_outstanding_overdue_and_this_months_sales()
    {
        var setup = await SetUpAsync();
        // Rs 100 invoiced on 0-day terms, Rs 30 paid: Rs 70 overdue.
        var late = await CreateRetailerAsync(setup, "RET-A", paymentTermsDays: 0);
        await MoveAsync(setup, await PlaceAsync(setup, late, quantity: 10), "approve", "dispatch");
        await PayAsync(setup, late, 30m);
        // Rs 50 invoiced (not due yet), Rs 20 still on order, Rs 60 paid: nothing overdue,
        // and its payment must not cancel out the other retailer's overdue.
        var ahead = await CreateRetailerAsync(setup, "RET-B", paymentTermsDays: 30);
        await MoveAsync(setup, await PlaceAsync(setup, ahead, quantity: 5), "approve", "dispatch");
        await PlaceAsync(setup, ahead, quantity: 2);
        await PayAsync(setup, ahead, 60m);

        var money = await Admin(setup).GetFromJsonAsync<JsonElement>(MoneyUrl);

        Assert.Equal(80m, money.GetProperty("outstanding").GetDecimal());
        Assert.Equal(70m, money.GetProperty("overdue").GetDecimal());
        Assert.Equal(150m, money.GetProperty("salesThisMonth").GetDecimal());
    }

    [Fact]
    public async Task Sales_trend_puts_each_invoice_on_its_local_day()
    {
        var setup = await SetUpAsync();
        var retailer = await CreateRetailerAsync(setup, "RET-1", paymentTermsDays: 30);
        var justAfterMidnight = await PlaceAsync(setup, retailer, quantity: 10);
        var justBeforeMidnight = await PlaceAsync(setup, retailer, quantity: 5);
        await MoveAsync(setup, justAfterMidnight, "approve", "dispatch");
        await MoveAsync(setup, justBeforeMidnight, "approve", "dispatch");

        // 00:10 today in India is still yesterday in UTC, so grouping by UTC day would get it wrong.
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, India));
        await SetIssuedAtAsync(justAfterMidnight, today, new TimeOnly(0, 10));
        await SetIssuedAtAsync(justBeforeMidnight, today.AddDays(-1), new TimeOnly(23, 50));

        var days = (await Admin(setup).GetFromJsonAsync<JsonElement>(TrendUrl)).EnumerateArray().ToList();

        Assert.Equal(30, days.Count);
        Assert.Equal(today, DateOnly.Parse(days[^1].GetProperty("day").GetString()!));
        Assert.Equal(100m, days[^1].GetProperty("amount").GetDecimal());
        Assert.Equal(50m, days[^2].GetProperty("amount").GetDecimal());
        Assert.All(days[..^2], d => Assert.Equal(0m, d.GetProperty("amount").GetDecimal()));
    }

    [Fact]
    public async Task Another_distributors_figures_are_not_counted()
    {
        var a = await SetUpAsync();
        var b = await SetUpAsync();
        var retailerOfB = await CreateRetailerAsync(b, "RET-B", paymentTermsDays: 30);
        await MoveAsync(b, await PlaceAsync(b, retailerOfB, quantity: 5), "approve", "dispatch");
        await PlaceAsync(b, retailerOfB, quantity: 1);
        await CreateProductAsync(b, "LOW-B", stockOnHand: 1);

        var work = await Admin(a).GetFromJsonAsync<JsonElement>(WorkUrl);
        var money = await Admin(a).GetFromJsonAsync<JsonElement>(MoneyUrl);
        var trend = await Admin(a).GetFromJsonAsync<JsonElement>(TrendUrl);

        Assert.All(trend.EnumerateArray(), d => Assert.Equal(0m, d.GetProperty("amount").GetDecimal()));
        Assert.Equal(0, work.GetProperty("awaitingApproval").GetInt32());
        Assert.Equal(0, work.GetProperty("lowStock").GetInt32());
        Assert.Empty(work.GetProperty("lowStockProducts").EnumerateArray());
        Assert.Equal(0m, money.GetProperty("outstanding").GetDecimal());
        Assert.Equal(0m, money.GetProperty("salesThisMonth").GetDecimal());
    }

    [Fact]
    public async Task Any_employee_sees_work_but_only_administrators_and_accounts_staff_see_money()
    {
        var setup = await SetUpAsync();

        Assert.Equal(HttpStatusCode.OK, (await AsRole(setup, EmployeeRoles.SalesStaff).GetAsync(WorkUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AsRole(setup, EmployeeRoles.AccountsStaff).GetAsync(MoneyUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AsRole(setup, EmployeeRoles.DispatchStaff).GetAsync(MoneyUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AsRole(setup, EmployeeRoles.SalesStaff).GetAsync(TrendUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymous.GetAsync(WorkUrl)).StatusCode);
    }

    private sealed record Setup(RegisteredDistributor Admin, Guid Soap, Guid PriceList);

    // Soap at Rs 10 with plenty of stock.
    private async Task<Setup> SetUpAsync()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var client = TestAuth.CreateClientWithToken(_factory, admin.AccessToken);
        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        var setup = new Setup(admin, Guid.Empty, priceList);

        var soap = await CreateProductAsync(setup, "SOAP-1", stockOnHand: 1000);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{soap}", new { price = 10m })).StatusCode);

        return setup with { Soap = soap };
    }

    private async Task<Guid> CreateProductAsync(Setup setup, string sku, int stockOnHand)
    {
        var id = await PostForIdAsync(Admin(setup), "/api/v1/products", new { sku, name = sku, unit = ProductUnits.Piece });
        Assert.Equal(HttpStatusCode.OK,
            (await Admin(setup).PutAsJsonAsync($"/api/v1/products/{id}/stock", new { stockOnHand })).StatusCode);
        return id;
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

    private async Task MoveAsync(Setup setup, Guid orderId, params string[] actions)
    {
        foreach (var action in actions)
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

    private async Task SetIssuedAtAsync(Guid orderId, DateOnly localDay, TimeOnly localTime)
    {
        var issuedAtUtc = TimeZoneInfo.ConvertTimeToUtc(localDay.ToDateTime(localTime), India);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"Invoices\" SET \"IssuedAtUtc\" = {issuedAtUtc} WHERE \"OrderId\" = {orderId}");
    }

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
