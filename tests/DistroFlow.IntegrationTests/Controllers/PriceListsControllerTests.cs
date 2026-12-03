using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class PriceListsControllerTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string PriceListsUrl = "/api/v1/price-lists";
    private const string ProductsUrl = "/api/v1/products";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public PriceListsControllerTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Administrator_creates_and_renames_a_price_list()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var created = await AsAdmin(admin).PostAsJsonAsync(PriceListsUrl, new { name = "  Wholesale " });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var renamed = await AsAdmin(admin).PutAsJsonAsync($"{PriceListsUrl}/{id}", new { name = "Wholesale 2027" });

        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        var body = await renamed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Wholesale 2027", body.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Name_is_unique_per_distributor()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreatePriceListAsync(a, "Retail");

        var sameDistributor = await AsAdmin(a).PostAsJsonAsync(PriceListsUrl, new { name = "Retail" });
        var otherDistributor = await AsAdmin(b).PostAsJsonAsync(PriceListsUrl, new { name = "Retail" });

        Assert.Equal(HttpStatusCode.Conflict, sameDistributor.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherDistributor.StatusCode);
    }

    [Fact]
    public async Task Administrator_sets_updates_and_removes_a_price()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListId = await CreatePriceListAsync(admin, "Wholesale");
        var soap = await CreateProductAsync(admin, "SOAP-100G", "Lux Soap 100g");
        var oil = await CreateProductAsync(admin, "OIL-1L", "Sunflower Oil 1L");
        var soapUrl = $"{PriceListsUrl}/{priceListId}/items/{soap}";

        var set = await AsAdmin(admin).PutAsJsonAsync(soapUrl, new { price = 28.50m });
        await AsAdmin(admin).PutAsJsonAsync($"{PriceListsUrl}/{priceListId}/items/{oil}", new { price = 140m });
        var updated = await AsAdmin(admin).PutAsJsonAsync(soapUrl, new { price = 30m });

        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        var item = await updated.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("SOAP-100G", item.GetProperty("sku").GetString());
        Assert.Equal(30m, item.GetProperty("price").GetDecimal());

        var details = await GetDetailsAsync(admin, priceListId);
        var items = details.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(["Lux Soap 100g", "Sunflower Oil 1L"], items.Select(i => i.GetProperty("productName").GetString()));
        Assert.Equal(30m, items[0].GetProperty("price").GetDecimal());

        var removed = await AsAdmin(admin).DeleteAsync(soapUrl);
        var removedAgain = await AsAdmin(admin).DeleteAsync(soapUrl);

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removedAgain.StatusCode);
        var afterRemove = await GetDetailsAsync(admin, priceListId);
        Assert.Equal("OIL-1L", Assert.Single(afterRemove.GetProperty("items").EnumerateArray()).GetProperty("sku").GetString());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("10.555")]
    public async Task Invalid_price_returns_400(string price)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListId = await CreatePriceListAsync(admin, "Wholesale");
        var product = await CreateProductAsync(admin, "TEA-250G", "Tea 250g");

        var response = await AsAdmin(admin).PutAsync(
            $"{PriceListsUrl}/{priceListId}/items/{product}",
            new StringContent($$"""{ "price": {{price}} }""", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Price_for_an_unknown_product_returns_404()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListId = await CreatePriceListAsync(admin, "Wholesale");

        var response = await AsAdmin(admin).PutAsJsonAsync(
            $"{PriceListsUrl}/{priceListId}/items/{Guid.NewGuid()}", new { price = 10m });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cannot_price_another_distributors_product()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListOfA = await CreatePriceListAsync(a, "Wholesale");
        var productOfB = await CreateProductAsync(b, "RICE-5KG", "Rice 5kg");

        var response = await AsAdmin(a).PutAsJsonAsync(
            $"{PriceListsUrl}/{priceListOfA}/items/{productOfB}", new { price = 300m });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty((await GetDetailsAsync(a, priceListOfA)).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Another_distributors_price_list_is_not_visible_or_editable()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListOfB = await CreatePriceListAsync(b, "Retail");
        var productOfA = await CreateProductAsync(a, "SALT-1KG", "Salt 1kg");

        var list = await AsAdmin(a).GetFromJsonAsync<JsonElement>(PriceListsUrl);
        var get = await AsAdmin(a).GetAsync($"{PriceListsUrl}/{priceListOfB}");
        var rename = await AsAdmin(a).PutAsJsonAsync($"{PriceListsUrl}/{priceListOfB}", new { name = "Hacked" });
        var setPrice = await AsAdmin(a).PutAsJsonAsync(
            $"{PriceListsUrl}/{priceListOfB}/items/{productOfA}", new { price = 1m });

        Assert.Empty(list.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, rename.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, setPrice.StatusCode);

        var unchanged = await GetDetailsAsync(b, priceListOfB);
        Assert.Equal("Retail", unchanged.GetProperty("name").GetString());
        Assert.Empty(unchanged.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Any_employee_can_view_but_only_an_administrator_can_change_prices()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListId = await CreatePriceListAsync(admin, "Wholesale");
        var product = await CreateProductAsync(admin, "JAM-500G", "Jam 500g");
        var sales = AsRole(admin, EmployeeRoles.SalesStaff);

        var view = await sales.GetAsync($"{PriceListsUrl}/{priceListId}");
        var create = await sales.PostAsJsonAsync(PriceListsUrl, new { name = "Mine" });
        var setPrice = await sales.PutAsJsonAsync($"{PriceListsUrl}/{priceListId}/items/{product}", new { price = 1m });
        var remove = await sales.DeleteAsync($"{PriceListsUrl}/{priceListId}/items/{product}");

        Assert.Equal(HttpStatusCode.OK, view.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, setPrice.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, remove.StatusCode);
    }

    [Fact]
    public async Task List_is_paged_and_ordered_by_name()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreatePriceListAsync(admin, "Wholesale");
        await CreatePriceListAsync(admin, "Retail");
        await CreatePriceListAsync(admin, "Distributor");

        var page2 = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{PriceListsUrl}?page=2&pageSize=2");

        Assert.Equal(3, page2.GetProperty("totalCount").GetInt32());
        var item = Assert.Single(page2.GetProperty("items").EnumerateArray());
        Assert.Equal("Wholesale", item.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Price_lists_require_login()
    {
        var response = await _anonymous.GetAsync(PriceListsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<Guid> CreatePriceListAsync(RegisteredDistributor admin, string name)
    {
        var response = await AsAdmin(admin).PostAsJsonAsync(PriceListsUrl, new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateProductAsync(RegisteredDistributor admin, string sku, string name)
    {
        var response = await AsAdmin(admin).PostAsJsonAsync(ProductsUrl, new { sku, name, unit = ProductUnits.Piece });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private Task<JsonElement> GetDetailsAsync(RegisteredDistributor admin, Guid priceListId) =>
        AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{PriceListsUrl}/{priceListId}");

    private HttpClient AsAdmin(RegisteredDistributor admin) =>
        TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

    private HttpClient AsRole(RegisteredDistributor distributor, string role) =>
        TestAuth.CreateClientWithToken(_factory, TestAuth.IssueToken(_factory, distributor.TenantId, role));
}
