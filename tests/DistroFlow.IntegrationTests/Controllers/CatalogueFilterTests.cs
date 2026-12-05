using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class CatalogueFilterTests : IClassFixture<ApiIntegrationTestFactory>
{
    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public CatalogueFilterTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Products_are_filtered_by_brand_and_category_together_with_search()
    {
        var admin = await SetUpCatalogueAsync();

        var lux = await SkusAsync(admin, "/api/v1/products?brand=Lux");
        var luxSoap = await SkusAsync(admin, "/api/v1/products?brand=Lux&category=Soap");
        var searched = await SkusAsync(admin, "/api/v1/products?category=Soap&search=surf");

        Assert.Equal(["LUX-SHAMPOO", "LUX-SOAP"], lux);
        Assert.Equal(["LUX-SOAP"], luxSoap);
        Assert.Equal(["SURF-SOAP"], searched);
    }

    [Fact]
    public async Task Facets_count_products_and_each_list_ignores_its_own_filter()
    {
        var admin = await SetUpCatalogueAsync();

        var all = await GetAsync(admin, "/api/v1/products/facets");
        var luxPicked = await GetAsync(admin, "/api/v1/products/facets?brand=Lux");

        Assert.Equal(["Lux:2", "Surf:1"], Counts(all, "brands"));
        Assert.Equal(["Shampoo:1", "Soap:2"], Counts(all, "categories"));
        Assert.Equal(["Lux:2", "Surf:1"], Counts(luxPicked, "brands"));
        Assert.Equal(["Shampoo:1", "Soap:1"], Counts(luxPicked, "categories"));
    }

    [Fact]
    public async Task Facets_never_count_another_distributors_products()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreateProductAsync(a, "A-1", "Lux", "Soap");
        var b = await SetUpCatalogueAsync();

        var facets = await GetAsync(a, "/api/v1/products/facets");

        Assert.Equal(["Lux:1"], Counts(facets, "brands"));
        Assert.Equal(["Soap:1"], Counts(facets, "categories"));
        Assert.NotEqual(a.TenantId, b.TenantId);
    }

    [Fact]
    public async Task Shop_filters_and_counts_only_active_products_on_the_retailers_list()
    {
        var admin = await SetUpCatalogueAsync();
        var client = Client(admin);
        var priced = await CreateProductAsync(admin, "DOVE-SOAP", "Dove", "Soap");
        var inactive = await CreateProductAsync(admin, "OLD-SOAP", "Old", "Soap");
        await CreateProductAsync(admin, "NOT-LISTED", "Hidden", "Soap");
        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{priced}", new { price = 40m });
        await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{inactive}", new { price = 10m });
        await client.PostAsync($"/api/v1/products/{inactive}/deactivate", null);
        var shop = await ShopClientAsync(client, priceList);

        var facets = await shop.GetFromJsonAsync<JsonElement>("/api/v1/shop/facets");
        var products = await shop.GetFromJsonAsync<JsonElement>("/api/v1/shop/products?brand=Dove");

        Assert.Equal(["Dove:1"], Counts(facets, "brands"));
        Assert.Equal(["Soap:1"], Counts(facets, "categories"));
        var dove = Assert.Single(products.GetProperty("items").EnumerateArray());
        Assert.Equal("Dove", dove.GetProperty("brand").GetString());
        Assert.Equal("Soap", dove.GetProperty("category").GetString());
    }

    [Fact]
    public async Task Staff_see_a_retailers_catalogue_with_the_same_prices_and_filters()
    {
        var admin = await SetUpCatalogueAsync();
        var client = Client(admin);
        var soap = await CreateProductAsync(admin, "DOVE-SOAP", "Dove", "Soap");
        var shampoo = await CreateProductAsync(admin, "DOVE-SHAMPOO", "Dove", "Shampoo");
        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{soap}", new { price = 40m });
        await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{shampoo}", new { price = 120m });
        var retailer = await CreateRetailerAsync(client, priceList);
        var sales = TestAuth.CreateClientWithToken(
            _factory, TestAuth.IssueToken(_factory, admin.TenantId, EmployeeRoles.SalesStaff));

        var products = await sales.GetFromJsonAsync<JsonElement>(
            $"/api/v1/retailers/{retailer}/catalogue?category=Soap");
        var facets = await sales.GetFromJsonAsync<JsonElement>($"/api/v1/retailers/{retailer}/catalogue/facets");

        var item = Assert.Single(products.GetProperty("items").EnumerateArray());
        Assert.Equal("DOVE-SOAP", item.GetProperty("sku").GetString());
        Assert.Equal(40m, item.GetProperty("price").GetDecimal());
        Assert.Equal(["Dove:2"], Counts(facets, "brands"));
    }

    [Fact]
    public async Task Cannot_browse_another_distributors_retailer_catalogue()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceListOfB = await PostForIdAsync(Client(b), "/api/v1/price-lists", new { name = "Retail" });
        var retailerOfB = await CreateRetailerAsync(Client(b), priceListOfB);

        var list = await Client(a).GetAsync($"/api/v1/retailers/{retailerOfB}/catalogue");
        var facets = await Client(a).GetAsync($"/api/v1/retailers/{retailerOfB}/catalogue/facets");

        Assert.Equal(HttpStatusCode.NotFound, list.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, facets.StatusCode);
    }

    [Fact]
    public async Task Brand_filter_longer_than_100_characters_returns_400()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await Client(admin).GetAsync($"/api/v1/products?brand={new string('a', 101)}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<RegisteredDistributor> SetUpCatalogueAsync()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreateProductAsync(admin, "LUX-SOAP", "Lux", "Soap");
        await CreateProductAsync(admin, "LUX-SHAMPOO", "Lux", "Shampoo");
        await CreateProductAsync(admin, "SURF-SOAP", "Surf", "Soap");
        await CreateProductAsync(admin, "PLAIN-1", null, null);
        return admin;
    }

    private static Task<Guid> CreateRetailerAsync(HttpClient admin, Guid priceList) =>
        PostForIdAsync(admin, "/api/v1/retailers",
            new { code = "RET-1", name = "Shop", phone = "+919876543210", priceListId = priceList });

    private async Task<HttpClient> ShopClientAsync(HttpClient admin, Guid priceList)
    {
        var retailer = await CreateRetailerAsync(admin, priceList);
        var link = await admin.PostAsync($"/api/v1/retailers/{retailer}/order-link", null);
        var linkToken = (await link.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!.Split('/').Last();
        var session = await _anonymous.PostAsJsonAsync("/api/v1/shop/session", new { token = linkToken });
        var token = (await session.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
        return TestAuth.CreateClientWithToken(_factory, token);
    }

    private async Task<Guid> CreateProductAsync(RegisteredDistributor admin, string sku, string? brand, string? category) =>
        await PostForIdAsync(Client(admin), "/api/v1/products",
            new { sku, name = sku, unit = ProductUnits.Piece, brand, category });

    private async Task<string[]> SkusAsync(RegisteredDistributor admin, string url) =>
        (await GetAsync(admin, url)).GetProperty("items").EnumerateArray()
            .Select(p => p.GetProperty("sku").GetString()!)
            .ToArray();

    private static string[] Counts(JsonElement facets, string name) =>
        facets.GetProperty(name).EnumerateArray()
            .Select(f => $"{f.GetProperty("value").GetString()}:{f.GetProperty("count").GetInt32()}")
            .ToArray();

    private Task<JsonElement> GetAsync(RegisteredDistributor admin, string url) =>
        Client(admin).GetFromJsonAsync<JsonElement>(url);

    private static async Task<Guid> PostForIdAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient Client(RegisteredDistributor admin) =>
        TestAuth.CreateClientWithToken(_factory, admin.AccessToken);
}
