using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class SchemesControllerTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string SchemesUrl = "/api/v1/schemes";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public SchemesControllerTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Administrator_creates_a_buy_x_get_y_free_scheme()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var product = await CreateProductAsync(admin, "SOAP-100G");

        var response = await AsAdmin(admin).PostAsJsonAsync(SchemesUrl, new
        {
            name = " Diwali soap offer ",
            productId = product,
            type = SchemeTypes.BuyXGetYFree,
            buyQuantity = 10,
            freeQuantity = 1,
            validFrom = "2026-12-01T00:00:00+05:30",
            validTo = "2027-01-01T00:00:00+05:30"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var scheme = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Diwali soap offer", scheme.GetProperty("name").GetString());
        Assert.Equal(10, scheme.GetProperty("buyQuantity").GetInt32());
        Assert.Equal(1, scheme.GetProperty("freeQuantity").GetInt32());
        Assert.Equal(JsonValueKind.Null, scheme.GetProperty("discountPercent").ValueKind);
        // Midnight in India is 18:30 UTC the day before.
        Assert.Equal(
            new DateTime(2026, 11, 30, 18, 30, 0, DateTimeKind.Utc),
            scheme.GetProperty("validFromUtc").GetDateTime().ToUniversalTime());
    }

    [Fact]
    public async Task Administrator_changes_a_scheme_to_a_volume_discount()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var product = await CreateProductAsync(admin, "OIL-1L");
        var id = await CreateSchemeAsync(admin, product);

        var response = await AsAdmin(admin).PutAsJsonAsync($"{SchemesUrl}/{id}", VolumeDiscount(product, 50, 5.5m));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var scheme = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(SchemeTypes.VolumeDiscount, scheme.GetProperty("type").GetString());
        Assert.Equal(50, scheme.GetProperty("minQuantity").GetInt32());
        Assert.Equal(5.5m, scheme.GetProperty("discountPercent").GetDecimal());
        Assert.Equal(JsonValueKind.Null, scheme.GetProperty("buyQuantity").ValueKind);
    }

    [Theory]
    [InlineData("""{ "type": "BuyXGetYFree", "freeQuantity": 1 }""")]
    [InlineData("""{ "type": "BuyXGetYFree", "buyQuantity": 0, "freeQuantity": 1 }""")]
    [InlineData("""{ "type": "BuyXGetYFree", "buyQuantity": 10, "freeQuantity": 1, "discountPercent": 5 }""")]
    [InlineData("""{ "type": "VolumeDiscount", "minQuantity": 50 }""")]
    [InlineData("""{ "type": "VolumeDiscount", "minQuantity": 50, "discountPercent": 0 }""")]
    [InlineData("""{ "type": "VolumeDiscount", "minQuantity": 50, "discountPercent": 100.5 }""")]
    [InlineData("""{ "type": "VolumeDiscount", "minQuantity": 50, "discountPercent": 5, "buyQuantity": 10 }""")]
    [InlineData("""{ "type": "Cashback", "minQuantity": 50, "discountPercent": 5 }""")]
    [InlineData("""{ "type": "VolumeDiscount", "minQuantity": 50, "discountPercent": 5, "validFrom": "2027-01-01T00:00:00Z" }""")]
    [InlineData("""{ "type": "VolumeDiscount", "minQuantity": 50, "discountPercent": 5, "validTo": null }""")]
    public async Task Invalid_scheme_returns_400(string fields)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var product = await CreateProductAsync(admin, "TEA-250G");

        // Fills in name, product and validity unless the case overrides them.
        var body = JsonSerializer.Deserialize<Dictionary<string, object?>>(fields)!;
        body.TryAdd("name", "Test scheme");
        body.TryAdd("productId", product);
        body.TryAdd("validFrom", "2026-12-01T00:00:00Z");
        body.TryAdd("validTo", "2027-01-01T00:00:00Z");

        var response = await AsAdmin(admin).PostAsync(SchemesUrl,
            new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Another_distributors_product_is_rejected()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var productOfB = await CreateProductAsync(b, "RICE-5KG");

        var response = await AsAdmin(a).PostAsJsonAsync(SchemesUrl, VolumeDiscount(productOfB, 10, 5m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("ProductId", out _));
    }

    [Fact]
    public async Task Any_employee_can_view_but_only_an_administrator_can_change_schemes()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var product = await CreateProductAsync(admin, "JAM-500G");
        var id = await CreateSchemeAsync(admin, product);
        var sales = AsRole(admin, EmployeeRoles.SalesStaff);

        var view = await sales.GetAsync($"{SchemesUrl}/{id}");
        var create = await sales.PostAsJsonAsync(SchemesUrl, VolumeDiscount(product, 10, 5m));
        var update = await sales.PutAsJsonAsync($"{SchemesUrl}/{id}", VolumeDiscount(product, 10, 5m));

        Assert.Equal(HttpStatusCode.OK, view.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
    }

    [Fact]
    public async Task Another_distributors_scheme_is_not_visible_or_editable()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var productOfA = await CreateProductAsync(a, "SALT-1KG");
        var productOfB = await CreateProductAsync(b, "SALT-1KG");
        var schemeOfB = await CreateSchemeAsync(b, productOfB);

        var list = await AsAdmin(a).GetFromJsonAsync<JsonElement>(SchemesUrl);
        var get = await AsAdmin(a).GetAsync($"{SchemesUrl}/{schemeOfB}");
        var update = await AsAdmin(a).PutAsJsonAsync($"{SchemesUrl}/{schemeOfB}", VolumeDiscount(productOfA, 1, 100m));

        Assert.Empty(list.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);

        var unchanged = await AsAdmin(b).GetFromJsonAsync<JsonElement>($"{SchemesUrl}/{schemeOfB}");
        Assert.Equal(SchemeTypes.BuyXGetYFree, unchanged.GetProperty("type").GetString());
    }

    [Fact]
    public async Task List_is_paged_and_ordered_by_name()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var product = await CreateProductAsync(admin, "DAL-1KG");
        await CreateSchemeAsync(admin, product, "Summer offer");
        await CreateSchemeAsync(admin, product, "Diwali offer");
        await CreateSchemeAsync(admin, product, "New year offer");

        var page2 = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{SchemesUrl}?page=2&pageSize=2");

        Assert.Equal(3, page2.GetProperty("totalCount").GetInt32());
        var item = Assert.Single(page2.GetProperty("items").EnumerateArray());
        Assert.Equal("Summer offer", item.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Schemes_require_login()
    {
        var response = await _anonymous.GetAsync(SchemesUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static object VolumeDiscount(Guid productId, int minQuantity, decimal discountPercent) => new
    {
        name = "Volume offer",
        productId,
        type = SchemeTypes.VolumeDiscount,
        minQuantity,
        discountPercent,
        validFrom = "2026-12-01T00:00:00Z",
        validTo = "2027-01-01T00:00:00Z"
    };

    private async Task<Guid> CreateSchemeAsync(RegisteredDistributor admin, Guid productId, string name = "Buy 10 get 1")
    {
        var response = await AsAdmin(admin).PostAsJsonAsync(SchemesUrl, new
        {
            name,
            productId,
            type = SchemeTypes.BuyXGetYFree,
            buyQuantity = 10,
            freeQuantity = 1,
            validFrom = "2026-12-01T00:00:00Z",
            validTo = "2027-01-01T00:00:00Z"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateProductAsync(RegisteredDistributor admin, string sku)
    {
        var response = await AsAdmin(admin).PostAsJsonAsync("/api/v1/products",
            new { sku, name = $"Product {sku}", unit = ProductUnits.Piece });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient AsAdmin(RegisteredDistributor admin) =>
        TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

    private HttpClient AsRole(RegisteredDistributor distributor, string role) =>
        TestAuth.CreateClientWithToken(_factory, TestAuth.IssueToken(_factory, distributor.TenantId, role));
}
