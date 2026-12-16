using System.Net;
using System.Net.Http.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.Infrastructure.Persistence;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Persistence;

public class DataProtectionKeyTests : IClassFixture<ApiIntegrationTestFactory>
{
    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public DataProtectionKeyTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Keys_that_protect_invite_links_are_stored_in_the_database()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var email = $"keys-{Guid.NewGuid():N}@example.com";

        var invite = await TestAuth.CreateClientWithToken(_factory, admin.AccessToken).PostAsJsonAsync("/api/v1/employees",
            new { fullName = "Anita Rao", email, roles = new[] { EmployeeRoles.SalesStaff } });
        Assert.Equal(HttpStatusCode.Created, invite.StatusCode);
        await _factory.Emails.SetPasswordLinkToAsync(email);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.NotEmpty(await db.DataProtectionKeys.ToListAsync());
    }
}
