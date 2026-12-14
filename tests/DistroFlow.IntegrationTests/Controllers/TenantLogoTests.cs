using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;

namespace DistroFlow.IntegrationTests.Controllers;

public class TenantLogoTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string LogoUrl = "/api/v1/tenant/logo";
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public TenantLogoTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Administrator_uploads_a_logo_that_every_employee_sees()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await UploadAsync(Client(admin), Png);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var url = await LogoUrlAsync(response);
        Assert.StartsWith("/media/", url);
        Assert.Equal(HttpStatusCode.OK, (await _anonymous.GetAsync(url)).StatusCode);

        var dispatch = Client(TestAuth.IssueToken(_factory, admin.TenantId, EmployeeRoles.DispatchStaff));
        var tenant = await dispatch.GetFromJsonAsync<JsonElement>("/api/v1/tenant");
        Assert.Equal(url, tenant.GetProperty("logoUrl").GetString());
    }

    [Fact]
    public async Task Replacing_or_removing_the_logo_deletes_the_old_file()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var first = await LogoUrlAsync(await UploadAsync(Client(admin), Png));
        var second = await LogoUrlAsync(await UploadAsync(Client(admin), Png));

        var removed = await Client(admin).DeleteAsync(LogoUrl);

        Assert.Equal(HttpStatusCode.NotFound, (await _anonymous.GetAsync(first)).StatusCode);
        Assert.Null(await LogoUrlAsync(removed));
        Assert.Equal(HttpStatusCode.NotFound, (await _anonymous.GetAsync(second)).StatusCode);
    }

    [Fact]
    public async Task Only_an_administrator_can_change_the_logo()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var sales = Client(TestAuth.IssueToken(_factory, admin.TenantId, EmployeeRoles.SalesStaff));

        var upload = await UploadAsync(sales, Png);
        var remove = await sales.DeleteAsync(LogoUrl);

        Assert.Equal(HttpStatusCode.Forbidden, upload.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, remove.StatusCode);
    }

    [Fact]
    public async Task A_file_that_is_not_an_image_returns_400()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await UploadAsync(Client(admin), Encoding.UTF8.GetBytes("<svg onload=\"alert(1)\"/>"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_logo_only_changes_the_callers_own_distributor()
    {
        var a = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var b = await TestAuth.RegisterAndLoginAsync(_anonymous);

        await UploadAsync(Client(a), Png);
        var tenantOfB = await Client(b).GetFromJsonAsync<JsonElement>("/api/v1/tenant");

        Assert.Equal(JsonValueKind.Null, tenantOfB.GetProperty("logoUrl").ValueKind);
    }

    [Fact]
    public async Task Retailers_see_the_distributors_logo_in_their_shop()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var client = Client(admin);
        var url = await LogoUrlAsync(await UploadAsync(client, Png));
        var priceList = await PostForIdAsync(client, "/api/v1/price-lists", new { name = "Retail" });
        var retailer = await PostForIdAsync(client, "/api/v1/retailers",
            new { code = "RET-1", name = "Shop", phone = "+919876543210", priceListId = priceList });
        var link = await client.PostAsync($"/api/v1/retailers/{retailer}/order-link", null);
        var linkToken = (await link.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!.Split('/').Last();

        var session = await _anonymous.PostAsJsonAsync("/api/v1/shop/session", new { token = linkToken });

        var body = await session.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(url, body.GetProperty("distributorLogoUrl").GetString());
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, byte[] content)
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return await client.PutAsync(LogoUrl, new MultipartFormDataContent { { file, "file", "logo.png" } });
    }

    private static async Task<string?> LogoUrlAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("logoUrl").GetString();

    private static async Task<Guid> PostForIdAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient Client(RegisteredDistributor admin) => Client(admin.AccessToken);

    private HttpClient Client(string token) => TestAuth.CreateClientWithToken(_factory, token);
}
