using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class ProductImageTests : IClassFixture<ApiIntegrationTestFactory>
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public ProductImageTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Administrator_uploads_an_image_that_is_served_without_a_token()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateProductAsync(admin, "SOAP-1");

        var response = await UploadAsync(AsAdmin(admin), id, Png, "soap.png", "image/png");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var url = await ImageUrlAsync(response);
        Assert.StartsWith("/media/", url);
        Assert.EndsWith(".png", url);

        var image = await _anonymous.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", image.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(Png, await image.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Replacing_an_image_deletes_the_old_file()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateProductAsync(admin, "SOAP-1");
        var oldUrl = await ImageUrlAsync(await UploadAsync(AsAdmin(admin), id, Png, "a.png", "image/png"));

        var newUrl = await ImageUrlAsync(await UploadAsync(AsAdmin(admin), id, Png, "b.png", "image/png"));

        Assert.NotEqual(oldUrl, newUrl);
        Assert.Equal(HttpStatusCode.NotFound, (await _anonymous.GetAsync(oldUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _anonymous.GetAsync(newUrl)).StatusCode);
    }

    [Fact]
    public async Task A_file_that_only_claims_to_be_an_image_returns_400()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateProductAsync(admin, "SOAP-1");
        var svg = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>");

        var response = await UploadAsync(AsAdmin(admin), id, svg, "soap.png", "image/png");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(Directory.Exists(_factory.MediaPath) ? Directory.GetFiles(_factory.MediaPath, "*.svg") : []);
    }

    [Fact]
    public async Task An_image_over_1_mb_or_a_missing_file_returns_400()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateProductAsync(admin, "SOAP-1");
        var large = new byte[1024 * 1024 + 1];
        Png.CopyTo(large, 0);

        var tooLarge = await UploadAsync(AsAdmin(admin), id, large, "big.png", "image/png");
        var missing = await AsAdmin(admin).PutAsync($"/api/v1/products/{id}/image", new MultipartFormDataContent());

        Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
    }

    [Fact]
    public async Task Only_an_administrator_can_change_the_image()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateProductAsync(admin, "SOAP-1");
        var sales = TestAuth.CreateClientWithToken(
            _factory, TestAuth.IssueToken(_factory, admin.TenantId, EmployeeRoles.SalesStaff));

        var upload = await UploadAsync(sales, id, Png, "soap.png", "image/png");
        var remove = await sales.DeleteAsync($"/api/v1/products/{id}/image");

        Assert.Equal(HttpStatusCode.Forbidden, upload.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, remove.StatusCode);
    }

    [Fact]
    public async Task Cannot_change_the_image_of_another_distributors_product()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var productOfB = await CreateProductAsync(b, "SOAP-1");

        var upload = await UploadAsync(AsAdmin(a), productOfB, Png, "soap.png", "image/png");
        var remove = await AsAdmin(a).DeleteAsync($"/api/v1/products/{productOfB}/image");

        Assert.Equal(HttpStatusCode.NotFound, upload.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, remove.StatusCode);
    }

    [Fact]
    public async Task Removing_the_image_clears_it_and_deletes_the_file()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await CreateProductAsync(admin, "SOAP-1");
        var url = await ImageUrlAsync(await UploadAsync(AsAdmin(admin), id, Png, "soap.png", "image/png"));

        var response = await AsAdmin(admin).DeleteAsync($"/api/v1/products/{id}/image");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(await ImageUrlAsync(response));
        Assert.Equal(HttpStatusCode.NotFound, (await _anonymous.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Retailer_sees_the_product_image_in_the_shop()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var client = AsAdmin(admin);
        var id = await CreateProductAsync(admin, "SOAP-1");
        var url = await ImageUrlAsync(await UploadAsync(client, id, Png, "soap.png", "image/png"));
        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        await client.PutAsJsonAsync($"/api/v1/price-lists/{priceList}/items/{id}", new { price = 32m });
        var retailer = await PostForIdAsync(client, "/api/v1/retailers", new
        {
            code = "RET-1", name = "Shop", phone = "+919876543210", priceListId = priceList
        });
        var link = await client.PostAsync($"/api/v1/retailers/{retailer}/order-link", null);
        var linkToken = (await link.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!.Split('/').Last();
        var session = await _anonymous.PostAsJsonAsync("/api/v1/shop/session", new { token = linkToken });
        var shopToken = (await session.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;

        var products = await TestAuth.CreateClientWithToken(_factory, shopToken)
            .GetFromJsonAsync<JsonElement>("/api/v1/shop/products");

        Assert.Equal(url, products.GetProperty("items")[0].GetProperty("imageUrl").GetString());
    }

    private static async Task<HttpResponseMessage> UploadAsync(
        HttpClient client, Guid productId, byte[] content, string fileName, string contentType)
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        var form = new MultipartFormDataContent { { file, "file", fileName } };
        return await client.PutAsync($"/api/v1/products/{productId}/image", form);
    }

    private static async Task<string?> ImageUrlAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("imageUrl").GetString();

    private async Task<Guid> CreateProductAsync(RegisteredDistributor admin, string sku) =>
        await PostForIdAsync(AsAdmin(admin), "/api/v1/products", new { sku, name = sku, unit = ProductUnits.Piece });

    private static async Task<Guid> PostForIdAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient AsAdmin(RegisteredDistributor admin) =>
        TestAuth.CreateClientWithToken(_factory, admin.AccessToken);
}
