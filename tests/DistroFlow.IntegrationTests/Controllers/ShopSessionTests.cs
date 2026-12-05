using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Application.Common;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DistroFlow.IntegrationTests.Controllers;

public class ShopSessionTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string SessionUrl = "/api/v1/shop/session";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public ShopSessionTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task A_valid_link_gives_a_token_scoped_to_that_retailer()
    {
        var (admin, retailer) = await SetUpAsync();
        var linkToken = await CreateLinkTokenAsync(admin, retailer);

        var response = await _anonymous.PostAsJsonAsync(SessionUrl, new { token = linkToken });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var session = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Raju Kirana Store", session.GetProperty("retailerName").GetString());
        Assert.Equal(retailer, session.GetProperty("retailerId").GetGuid());
        Assert.Equal(admin.BusinessName, session.GetProperty("distributorName").GetString());

        var jwt = new JsonWebToken(session.GetProperty("accessToken").GetString());
        Assert.Equal(admin.TenantId.ToString(), jwt.GetClaim(AppClaimTypes.TenantId).Value);
        Assert.Equal(retailer.ToString(), jwt.GetClaim(AppClaimTypes.RetailerId).Value);
        Assert.Equal(AppRoles.Retailer, jwt.GetClaim(AppClaimTypes.Role).Value);
    }

    [Fact]
    public async Task The_retailer_token_cannot_call_employee_endpoints()
    {
        var (admin, retailer) = await SetUpAsync();
        var session = await StartSessionAsync(await CreateLinkTokenAsync(admin, retailer));

        var orders = await TestAuth.CreateClientWithToken(_factory, session).GetAsync("/api/v1/orders");
        var retailers = await TestAuth.CreateClientWithToken(_factory, session).GetAsync("/api/v1/retailers");

        Assert.Equal(HttpStatusCode.Forbidden, orders.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, retailers.StatusCode);
    }

    [Fact]
    public async Task A_revoked_link_no_longer_works()
    {
        var (admin, retailer) = await SetUpAsync();
        var linkToken = await CreateLinkTokenAsync(admin, retailer);
        await AsAdmin(admin).DeleteAsync($"/api/v1/retailers/{retailer}/order-link");

        var response = await _anonymous.PostAsJsonAsync(SessionUrl, new { token = linkToken });

        await AssertInvalidLinkAsync(response);
    }

    [Fact]
    public async Task A_replaced_link_no_longer_works()
    {
        var (admin, retailer) = await SetUpAsync();
        var oldToken = await CreateLinkTokenAsync(admin, retailer);
        var newToken = await CreateLinkTokenAsync(admin, retailer);

        var oldResponse = await _anonymous.PostAsJsonAsync(SessionUrl, new { token = oldToken });
        var newResponse = await _anonymous.PostAsJsonAsync(SessionUrl, new { token = newToken });

        await AssertInvalidLinkAsync(oldResponse);
        Assert.Equal(HttpStatusCode.OK, newResponse.StatusCode);
    }

    [Fact]
    public async Task An_unknown_token_is_rejected_with_the_same_message()
    {
        var response = await _anonymous.PostAsJsonAsync(SessionUrl, new { token = OrderLinkTokens.Create().Token });

        await AssertInvalidLinkAsync(response);
    }

    [Fact]
    public async Task A_missing_token_returns_400()
    {
        var response = await _anonymous.PostAsJsonAsync(SessionUrl, new { token = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task AssertInvalidLinkAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("This ordering link is invalid or has been revoked.", problem.GetProperty("detail").GetString());
    }

    private async Task<string> StartSessionAsync(string linkToken)
    {
        var response = await _anonymous.PostAsJsonAsync(SessionUrl, new { token = linkToken });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }

    private async Task<string> CreateLinkTokenAsync(RegisteredDistributor admin, Guid retailer)
    {
        var response = await AsAdmin(admin).PostAsync($"/api/v1/retailers/{retailer}/order-link", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!
            .Split('/').Last();
    }

    private async Task<(RegisteredDistributor Admin, Guid Retailer)> SetUpAsync()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var priceList = await PostForIdAsync(admin, "/api/v1/price-lists", new { name = "Retail" });
        var retailer = await PostForIdAsync(admin, "/api/v1/retailers",
            new { code = "RET-001", name = "Raju Kirana Store", phone = "+919876543210", priceListId = priceList });
        return (admin, retailer);
    }

    private async Task<Guid> PostForIdAsync(RegisteredDistributor admin, string url, object body)
    {
        var response = await AsAdmin(admin).PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private HttpClient AsAdmin(RegisteredDistributor admin) =>
        TestAuth.CreateClientWithToken(_factory, admin.AccessToken);
}
