using System.Net;
using System.Net.Http.Json;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace DistroFlow.IntegrationTests.Controllers;

public class StrictRateLimitFactory : ApiIntegrationTestFactory
{
    public const int PermitLimit = 3;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("AuthRateLimit:PermitLimit", PermitLimit.ToString());
    }
}

public class AuthRateLimitTests : IClassFixture<StrictRateLimitFactory>
{
    private readonly HttpClient _client;

    public AuthRateLimitTests(StrictRateLimitFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Too_many_login_attempts_return_429()
    {
        var login = new { email = "nobody@example.com", password = "Wr0ng!Passw0rd" };

        for (var i = 0; i < StrictRateLimitFactory.PermitLimit; i++)
        {
            var allowed = await _client.PostAsJsonAsync("/api/v1/auth/login", login);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        var blocked = await _client.PostAsJsonAsync("/api/v1/auth/login", login);

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Equal("application/problem+json", blocked.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Other_endpoints_are_not_limited()
    {
        for (var i = 0; i <= StrictRateLimitFactory.PermitLimit; i++)
        {
            var response = await _client.GetAsync("/health/live");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}

// Its own class, so its own app and limiter: login and link attempts share one budget per IP.
public class ShopSessionRateLimitTests : IClassFixture<StrictRateLimitFactory>
{
    private readonly HttpClient _client;

    public ShopSessionRateLimitTests(StrictRateLimitFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Too_many_ordering_link_attempts_return_429()
    {
        var attempt = new { token = "guessed-token" };

        for (var i = 0; i < StrictRateLimitFactory.PermitLimit; i++)
        {
            var allowed = await _client.PostAsJsonAsync("/api/v1/shop/session", attempt);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        var blocked = await _client.PostAsJsonAsync("/api/v1/shop/session", attempt);

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }
}
