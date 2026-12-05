using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class RetailersControllerTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string RetailersUrl = "/api/v1/retailers";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public RetailersControllerTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Sales_staff_creates_a_retailer_without_credit()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await CreatePriceListAsync(admin, "Retail");
        var sales = AsRole(admin, EmployeeRoles.SalesStaff);

        var response = await sales.PostAsJsonAsync(RetailersUrl, new
        {
            code = "ret-001",
            name = " Raju Kirana Store ",
            phone = "+919876543210",
            email = " raju.kirana@example.com ",
            address = "",
            priceListId = priceList,
            paymentTermsDays = 30,
            creditLimit = 99_999m
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var retailer = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("RET-001", retailer.GetProperty("code").GetString());
        Assert.Equal("Raju Kirana Store", retailer.GetProperty("name").GetString());
        Assert.Equal("+919876543210", retailer.GetProperty("phone").GetString());
        Assert.Equal("raju.kirana@example.com", retailer.GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.Null, retailer.GetProperty("address").ValueKind);
        Assert.Equal(priceList, retailer.GetProperty("priceListId").GetGuid());
        Assert.Equal(30, retailer.GetProperty("paymentTermsDays").GetInt32());
        Assert.Equal(0m, retailer.GetProperty("creditLimit").GetDecimal());
    }

    [Fact]
    public async Task Administrator_updates_a_retailer()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var retail = await CreatePriceListAsync(admin, "Retail");
        var wholesale = await CreatePriceListAsync(admin, "Wholesale");
        var id = await CreateRetailerAsync(admin, "RET-002", retail);

        var response = await AsAdmin(admin).PutAsJsonAsync($"{RetailersUrl}/{id}",
            Request("RET-002", wholesale, name: "Sharma Supermarket", paymentTermsDays: 45));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var retailer = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Sharma Supermarket", retailer.GetProperty("name").GetString());
        Assert.Equal(wholesale, retailer.GetProperty("priceListId").GetGuid());
        Assert.Equal(45, retailer.GetProperty("paymentTermsDays").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, retailer.GetProperty("updatedAtUtc").ValueKind);
    }

    [Fact]
    public async Task Code_is_unique_per_distributor_ignoring_case()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListOfA = await CreatePriceListAsync(a, "Retail");
        var priceListOfB = await CreatePriceListAsync(b, "Retail");
        await CreateRetailerAsync(a, "RET-100", priceListOfA);

        var sameDistributor = await AsAdmin(a).PostAsJsonAsync(RetailersUrl, Request("ret-100", priceListOfA));
        var otherDistributor = await AsAdmin(b).PostAsJsonAsync(RetailersUrl, Request("RET-100", priceListOfB));

        Assert.Equal(HttpStatusCode.Conflict, sameDistributor.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherDistributor.StatusCode);
    }

    [Fact]
    public async Task Another_distributors_price_list_is_rejected()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListOfB = await CreatePriceListAsync(b, "Retail");

        var response = await AsAdmin(a).PostAsJsonAsync(RetailersUrl, Request("RET-200", priceListOfB));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("PriceListId", out _));
    }

    [Theory]
    [InlineData("", "Valid name", "+919876543210", null, 30)]
    [InlineData("BAD CODE", "Valid name", "+919876543210", null, 30)]
    [InlineData("RET-1", "", "+919876543210", null, 30)]
    [InlineData("RET-1", "Valid name", null, null, 30)]
    [InlineData("RET-1", "Valid name", "98765", null, 30)]
    [InlineData("RET-1", "Valid name", "+919876543210", "not-an-email", 30)]
    [InlineData("RET-1", "Valid name", "+919876543210", null, -1)]
    [InlineData("RET-1", "Valid name", "+919876543210", null, 366)]
    public async Task Invalid_retailer_returns_400(
        string code,
        string name,
        string? phone,
        string? email,
        int paymentTermsDays)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListId = await CreatePriceListAsync(admin, "Retail");

        var response = await AsAdmin(admin).PostAsJsonAsync(RetailersUrl,
            new { code, name, phone, email, priceListId, paymentTermsDays });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Missing_price_list_returns_400()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await AsAdmin(admin).PostAsJsonAsync(RetailersUrl, new { code = "RET-1", name = "Shop", phone = "+919876543210" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Other_roles_can_view_but_not_manage_retailers()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await CreatePriceListAsync(admin, "Retail");
        var id = await CreateRetailerAsync(admin, "RET-300", priceList);
        var dispatch = AsRole(admin, EmployeeRoles.DispatchStaff);

        var view = await dispatch.GetAsync($"{RetailersUrl}/{id}");
        var create = await dispatch.PostAsJsonAsync(RetailersUrl, Request("RET-301", priceList));
        var update = await dispatch.PutAsJsonAsync($"{RetailersUrl}/{id}", Request("RET-300", priceList));

        Assert.Equal(HttpStatusCode.OK, view.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
    }

    [Fact]
    public async Task Another_distributors_retailer_is_not_visible_or_editable()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListOfA = await CreatePriceListAsync(a, "Retail");
        var priceListOfB = await CreatePriceListAsync(b, "Retail");
        var retailerOfB = await CreateRetailerAsync(b, "RET-400", priceListOfB);

        var list = await AsAdmin(a).GetFromJsonAsync<JsonElement>(RetailersUrl);
        var get = await AsAdmin(a).GetAsync($"{RetailersUrl}/{retailerOfB}");
        var update = await AsAdmin(a).PutAsJsonAsync($"{RetailersUrl}/{retailerOfB}", Request("HACKED", priceListOfA));

        Assert.Empty(list.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);

        var unchanged = await AsAdmin(b).GetFromJsonAsync<JsonElement>($"{RetailersUrl}/{retailerOfB}");
        Assert.Equal("RET-400", unchanged.GetProperty("code").GetString());
    }

    [Fact]
    public async Task List_is_paged_and_ordered_by_name()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await CreatePriceListAsync(admin, "Retail");
        await CreateRetailerAsync(admin, "C-1", priceList, "Chopra Traders");
        await CreateRetailerAsync(admin, "A-1", priceList, "Anand Stores");
        await CreateRetailerAsync(admin, "B-1", priceList, "Bharat Mart");

        var page2 = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{RetailersUrl}?page=2&pageSize=2");

        Assert.Equal(3, page2.GetProperty("totalCount").GetInt32());
        var item = Assert.Single(page2.GetProperty("items").EnumerateArray());
        Assert.Equal("Chopra Traders", item.GetProperty("name").GetString());
    }

    [Theory]
    [InlineData(EmployeeRoles.Approver)]
    [InlineData(EmployeeRoles.Administrator)]
    public async Task Approver_or_administrator_sets_the_credit_limit(string role)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await CreatePriceListAsync(admin, "Retail");
        var id = await CreateRetailerAsync(admin, "RET-500", priceList);

        var response = await AsRole(admin, role).PutAsJsonAsync(
            $"{RetailersUrl}/{id}/credit-limit", new { creditLimit = 50_000.50m });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var retailer = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{RetailersUrl}/{id}");
        Assert.Equal(50_000.50m, retailer.GetProperty("creditLimit").GetDecimal());
    }

    [Theory]
    [InlineData(EmployeeRoles.SalesStaff)]
    [InlineData(EmployeeRoles.DispatchStaff)]
    [InlineData(EmployeeRoles.AccountsStaff)]
    public async Task Other_roles_cannot_set_the_credit_limit(string role)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await CreatePriceListAsync(admin, "Retail");
        var id = await CreateRetailerAsync(admin, "RET-501", priceList);

        var response = await AsRole(admin, role).PutAsJsonAsync(
            $"{RetailersUrl}/{id}/credit-limit", new { creditLimit = 1_000m });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Updating_a_retailer_keeps_its_credit_limit()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await CreatePriceListAsync(admin, "Retail");
        var id = await CreateRetailerAsync(admin, "RET-502", priceList);
        await AsAdmin(admin).PutAsJsonAsync($"{RetailersUrl}/{id}/credit-limit", new { creditLimit = 20_000m });

        var response = await AsRole(admin, EmployeeRoles.SalesStaff).PutAsJsonAsync(
            $"{RetailersUrl}/{id}", new { code = "RET-502", name = "Renamed", phone = "+919876543210", priceListId = priceList, creditLimit = 0m });

        Assert.Equal(20_000m, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("creditLimit").GetDecimal());
    }

    [Theory]
    [InlineData("""{ "creditLimit": -1 }""")]
    [InlineData("""{ "creditLimit": 10.555 }""")]
    [InlineData("""{ }""")]
    public async Task Invalid_credit_limit_returns_400(string body)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await CreatePriceListAsync(admin, "Retail");
        var id = await CreateRetailerAsync(admin, "RET-503", priceList);

        var response = await AsAdmin(admin).PutAsync(
            $"{RetailersUrl}/{id}/credit-limit",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Cannot_set_credit_limit_of_another_distributors_retailer()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListOfB = await CreatePriceListAsync(b, "Retail");
        var retailerOfB = await CreateRetailerAsync(b, "RET-504", priceListOfB);

        var response = await AsAdmin(a).PutAsJsonAsync(
            $"{RetailersUrl}/{retailerOfB}/credit-limit", new { creditLimit = 1_000_000m });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var unchanged = await AsAdmin(b).GetFromJsonAsync<JsonElement>($"{RetailersUrl}/{retailerOfB}");
        Assert.Equal(0m, unchanged.GetProperty("creditLimit").GetDecimal());
    }

    [Fact]
    public async Task Retailers_require_login()
    {
        var response = await _anonymous.GetAsync(RetailersUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Search_matches_name_code_or_phone()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await CreatePriceListAsync(admin, "Retail");
        await CreateRetailerAsync(admin, "SHOP-001", priceList, "Sri Krishna Stores");
        await CreateRetailerAsync(admin, "SHOP-002", priceList, "Lakshmi Traders");
        var withOtherPhone = await AsAdmin(admin).PostAsJsonAsync(RetailersUrl, new
        {
            code = "SHOP-003",
            name = "Anand Mart",
            phone = "+914712345678",
            priceListId = priceList,
            paymentTermsDays = 0
        });
        Assert.Equal(HttpStatusCode.Created, withOtherPhone.StatusCode);

        var byName = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{RetailersUrl}?search=krish");
        var byCode = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{RetailersUrl}?search=shop-002");
        var byPhone = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{RetailersUrl}?search=4712345");

        Assert.Equal("Sri Krishna Stores", Assert.Single(byName.GetProperty("items").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal("Lakshmi Traders", Assert.Single(byCode.GetProperty("items").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal("Anand Mart", Assert.Single(byPhone.GetProperty("items").EnumerateArray()).GetProperty("name").GetString());
    }

    [Fact]
    public async Task Search_never_returns_another_distributors_retailers()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreateRetailerAsync(b, "SHOP-B", await CreatePriceListAsync(b, "Retail"), "Krishna of B");

        var result = await AsAdmin(a).GetFromJsonAsync<JsonElement>($"{RetailersUrl}?search=krishna");

        Assert.Empty(result.GetProperty("items").EnumerateArray());
    }

    private static object Request(string code, Guid priceListId, string name = "Test Store", int paymentTermsDays = 30) =>
        new { code, name, phone = "+919876543210", priceListId, paymentTermsDays };

    private async Task<Guid> CreateRetailerAsync(
        RegisteredDistributor admin,
        string code,
        Guid priceListId,
        string name = "Test Store")
    {
        var response = await AsAdmin(admin).PostAsJsonAsync(RetailersUrl, Request(code, priceListId, name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreatePriceListAsync(RegisteredDistributor admin, string name)
    {
        var response = await AsAdmin(admin).PostAsJsonAsync("/api/v1/price-lists", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient AsAdmin(RegisteredDistributor admin) =>
        TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

    private HttpClient AsRole(RegisteredDistributor distributor, string role) =>
        TestAuth.CreateClientWithToken(_factory, TestAuth.IssueToken(_factory, distributor.TenantId, role));
}
