using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class ProductsControllerTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string ProductsUrl = "/api/v1/products";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public ProductsControllerTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Administrator_creates_a_product()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await AsAdmin(admin).PostAsJsonAsync(ProductsUrl, new
        {
            sku = "soap-100g",
            name = "  Lux Soap 100g ",
            description = "",
            unit = ProductUnits.Piece,
            brand = "",
            category = "  Personal care "
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("SOAP-100G", product.GetProperty("sku").GetString());
        Assert.Equal("Lux Soap 100g", product.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, product.GetProperty("description").ValueKind);
        Assert.Equal("PCS", product.GetProperty("unit").GetString());
        Assert.Equal(JsonValueKind.Null, product.GetProperty("brand").ValueKind);
        Assert.Equal("Personal care", product.GetProperty("category").GetString());
        Assert.True(product.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Any_employee_can_view_products()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateAsync(admin, "OIL-1L", "Sunflower Oil 1L");
        var dispatch = AsRole(admin, EmployeeRoles.DispatchStaff);

        var list = await dispatch.GetFromJsonAsync<JsonElement>(ProductsUrl);
        var single = await dispatch.GetAsync($"{ProductsUrl}/{id}");

        Assert.Single(list.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, single.StatusCode);
    }

    [Fact]
    public async Task Only_an_administrator_can_create_or_update_products()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateAsync(admin, "RICE-5KG", "Rice 5kg");
        var sales = AsRole(admin, EmployeeRoles.SalesStaff);

        var create = await sales.PostAsJsonAsync(ProductsUrl, Request("SUGAR-1KG", "Sugar 1kg"));
        var update = await sales.PutAsJsonAsync($"{ProductsUrl}/{id}", Request("RICE-5KG", "Changed"));

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
    }

    [Fact]
    public async Task Administrator_updates_a_product()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateAsync(admin, "TEA-250G", "Tea 250g");

        var response = await AsAdmin(admin).PutAsJsonAsync($"{ProductsUrl}/{id}", new
        {
            sku = "TEA-500G",
            name = "Tea 500g",
            description = "Assam leaf",
            unit = ProductUnits.Box
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("TEA-500G", product.GetProperty("sku").GetString());
        Assert.Equal("Assam leaf", product.GetProperty("description").GetString());
        Assert.Equal("BOX", product.GetProperty("unit").GetString());
        Assert.NotEqual(JsonValueKind.Null, product.GetProperty("updatedAtUtc").ValueKind);
    }

    [Fact]
    public async Task Sku_is_unique_per_distributor_ignoring_case()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreateAsync(a, "SALT-1KG", "Salt 1kg");

        var sameDistributor = await AsAdmin(a).PostAsJsonAsync(ProductsUrl, Request("salt-1kg", "Other salt"));
        var otherDistributor = await AsAdmin(b).PostAsJsonAsync(ProductsUrl, Request("SALT-1KG", "Salt 1kg"));

        Assert.Equal(HttpStatusCode.Conflict, sameDistributor.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherDistributor.StatusCode);
    }

    [Fact]
    public async Task Updating_to_a_sku_already_in_use_returns_409()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreateAsync(admin, "DAL-1KG", "Dal 1kg");
        var id = await CreateAsync(admin, "DAL-2KG", "Dal 2kg");

        var response = await AsAdmin(admin).PutAsJsonAsync($"{ProductsUrl}/{id}", Request("DAL-1KG", "Dal 2kg"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("", "Valid name", "PCS")]
    [InlineData("BAD SKU", "Valid name", "PCS")]
    [InlineData("SKU-1", "", "PCS")]
    [InlineData("SKU-1", "Valid name", "DOZEN")]
    public async Task Invalid_product_returns_400(string sku, string name, string unit)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await AsAdmin(admin).PostAsJsonAsync(ProductsUrl, new { sku, name, unit });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Administrator_sets_stock_on_hand()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateAsync(admin, "SOAP-1", "Soap");

        var response = await AsAdmin(admin).PutAsJsonAsync($"{ProductsUrl}/{id}/stock", new { stockOnHand = 120 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(120, product.GetProperty("stockOnHand").GetInt32());
        Assert.Equal(0, product.GetProperty("stockReserved").GetInt32());
        Assert.Equal(120, product.GetProperty("stockAvailable").GetInt32());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_000_001)]
    public async Task Stock_out_of_range_returns_400(int stockOnHand)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateAsync(admin, "SOAP-1", "Soap");

        var response = await AsAdmin(admin).PutAsJsonAsync($"{ProductsUrl}/{id}/stock", new { stockOnHand });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Only_an_administrator_sets_stock_and_only_for_their_own_products()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var productOfA = await CreateAsync(a, "SOAP-1", "Soap");
        var productOfB = await CreateAsync(b, "SOAP-1", "Soap");

        var sales = await AsRole(a, EmployeeRoles.SalesStaff).PutAsJsonAsync($"{ProductsUrl}/{productOfA}/stock", new { stockOnHand = 5 });
        var otherTenant = await AsAdmin(a).PutAsJsonAsync($"{ProductsUrl}/{productOfB}/stock", new { stockOnHand = 5 });

        Assert.Equal(HttpStatusCode.Forbidden, sales.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherTenant.StatusCode);
    }

    [Fact]
    public async Task Brand_longer_than_100_characters_returns_400()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await AsAdmin(admin).PostAsJsonAsync(ProductsUrl, new
        {
            sku = "SOAP-1",
            name = "Soap",
            unit = ProductUnits.Piece,
            brand = new string('a', 101)
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Another_distributors_product_is_not_visible_or_editable()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var productOfB = await CreateAsync(b, "COFFEE-200G", "Coffee 200g");

        var list = await AsAdmin(a).GetFromJsonAsync<JsonElement>(ProductsUrl);
        var get = await AsAdmin(a).GetAsync($"{ProductsUrl}/{productOfB}");
        var update = await AsAdmin(a).PutAsJsonAsync($"{ProductsUrl}/{productOfB}", Request("HACKED", "Hacked"));

        Assert.Empty(list.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);

        var unchanged = await AsAdmin(b).GetFromJsonAsync<JsonElement>($"{ProductsUrl}/{productOfB}");
        Assert.Equal("COFFEE-200G", unchanged.GetProperty("sku").GetString());
    }

    [Fact]
    public async Task List_is_paged_and_ordered_by_name()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreateAsync(admin, "C-1", "Cumin 100g");
        await CreateAsync(admin, "A-1", "Atta 5kg");
        await CreateAsync(admin, "B-1", "Basmati 1kg");

        var page2 = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{ProductsUrl}?page=2&pageSize=2");

        Assert.Equal(2, page2.GetProperty("page").GetInt32());
        Assert.Equal(2, page2.GetProperty("pageSize").GetInt32());
        Assert.Equal(3, page2.GetProperty("totalCount").GetInt32());
        var item = Assert.Single(page2.GetProperty("items").EnumerateArray());
        Assert.Equal("Cumin 100g", item.GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task Invalid_paging_returns_400(string query)
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await AsAdmin(admin).GetAsync($"{ProductsUrl}?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Administrator_deactivates_and_reactivates_a_product()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateAsync(admin, "GHEE-1L", "Ghee 1L");

        var deactivated = await AsAdmin(admin).PostAsync($"{ProductsUrl}/{id}/deactivate", null);
        var again = await AsAdmin(admin).PostAsync($"{ProductsUrl}/{id}/deactivate", null);

        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.False((await deactivated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);

        var activated = await AsAdmin(admin).PostAsync($"{ProductsUrl}/{id}/activate", null);

        Assert.True((await activated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Only_an_administrator_can_change_product_status()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateAsync(admin, "JAM-500G", "Jam 500g");

        var response = await AsRole(admin, EmployeeRoles.SalesStaff).PostAsync($"{ProductsUrl}/{id}/deactivate", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Cannot_change_status_of_another_distributors_product()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var productOfB = await CreateAsync(b, "MILK-1L", "Milk 1L");

        var response = await AsAdmin(a).PostAsync($"{ProductsUrl}/{productOfB}/deactivate", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var unchanged = await AsAdmin(b).GetFromJsonAsync<JsonElement>($"{ProductsUrl}/{productOfB}");
        Assert.True(unchanged.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Products_require_login()
    {
        var response = await _anonymous.GetAsync(ProductsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Search_matches_name_or_sku_ignoring_case()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreateAsync(admin, "RICE-5KG", "Basmati Rice 5kg");
        await CreateAsync(admin, "OIL-1L", "Sunflower Oil 1L");
        await CreateAsync(admin, "SOAP-100", "Bath Soap");

        var byName = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{ProductsUrl}?search=rice");
        var bySku = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{ProductsUrl}?search=oil-1");
        var blank = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{ProductsUrl}?search=%20%20");

        Assert.Equal("Basmati Rice 5kg", Assert.Single(byName.GetProperty("items").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal("OIL-1L", Assert.Single(bySku.GetProperty("items").EnumerateArray()).GetProperty("sku").GetString());
        Assert.Equal(3, blank.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Search_treats_percent_and_underscore_as_plain_text()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreateAsync(admin, "TEA-1", "Tea 50% extra");
        await CreateAsync(admin, "TEA-2", "Tea 500g");

        // Unescaped, "50%" would be a wildcard and match both.
        var percent = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{ProductsUrl}?search=50%25");
        var underscore = await AsAdmin(admin).GetFromJsonAsync<JsonElement>($"{ProductsUrl}?search=tea_");

        Assert.Equal("TEA-1", Assert.Single(percent.GetProperty("items").EnumerateArray()).GetProperty("sku").GetString());
        Assert.Empty(underscore.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Search_never_returns_another_distributors_products()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        await CreateAsync(b, "RICE-1", "Rice of B");

        var result = await AsAdmin(a).GetFromJsonAsync<JsonElement>($"{ProductsUrl}?search=rice");

        Assert.Empty(result.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Search_longer_than_100_characters_returns_400()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await AsAdmin(admin).GetAsync($"{ProductsUrl}?search={new string('a', 101)}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static object Request(string sku, string name) => new { sku, name, unit = ProductUnits.Piece };

    private async Task<Guid> CreateAsync(RegisteredDistributor admin, string sku, string name)
    {
        var response = await AsAdmin(admin).PostAsJsonAsync(ProductsUrl, Request(sku, name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient AsAdmin(RegisteredDistributor admin) =>
        TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

    private HttpClient AsRole(RegisteredDistributor distributor, string role) =>
        TestAuth.CreateClientWithToken(_factory, TestAuth.IssueToken(_factory, distributor.TenantId, role));
}
