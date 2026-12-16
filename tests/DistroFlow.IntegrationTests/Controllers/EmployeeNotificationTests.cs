using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.Infrastructure.Persistence;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Controllers;

public class EmployeeNotificationTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string EmployeesUrl = "/api/v1/employees";
    private const string Joined = "Anita Rao (Sales Staff) joined the team";
    private const string Deactivated = "Anita Rao (Sales Staff) was deactivated by Ravi Sharma";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public EmployeeNotificationTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Setting_the_invite_password_notifies_administrators()
    {
        var owner = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var other = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var invitee = await InviteAsync(owner);
        var (userId, token) = await _factory.Emails.SetPasswordLinkToAsync(invitee.Email);

        var response = await SetPasswordAsync(userId, token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var bell = Assert.Single((await AsUser(owner).GetFromJsonAsync<JsonElement>("/api/v1/notifications"))
            .GetProperty("items").EnumerateArray());
        Assert.Equal(Joined, bell.GetProperty("message").GetString());
        Assert.Equal($"/employees/{invitee.Id}", bell.GetProperty("link").GetString());
        Assert.Equal(0, await CountNotificationsAsync(other.EmployeeId));
    }

    [Fact]
    public async Task Invalid_invite_link_notifies_no_one()
    {
        var owner = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var invitee = await InviteAsync(owner);
        var (userId, _) = await _factory.Emails.SetPasswordLinkToAsync(invitee.Email);

        var response = await SetPasswordAsync(userId, "not-the-token");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await CountNotificationsAsync(owner.EmployeeId));
    }

    [Fact]
    public async Task Deactivating_notifies_administrators_and_emails_the_employee()
    {
        var owner = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var invitee = await InviteAsync(owner);

        var response = await AsUser(owner).PostAsync($"{EmployeesUrl}/{invitee.Id}/deactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, await CountNotificationsAsync(owner.EmployeeId, Deactivated));
        Assert.Equal(0, await CountNotificationsAsync(invitee.Id));

        var emails = await _factory.Emails.WaitForAsync(invitee.Email, count: 2);
        Assert.Contains(emails, e => e.Subject == $"Your access to {owner.BusinessName} on DistroFlow was removed");
    }

    [Fact]
    public async Task Refused_deactivation_notifies_no_one()
    {
        var owner = await TestAuth.RegisterAndLoginAsync(_anonymous);

        var response = await AsUser(owner).PostAsync($"{EmployeesUrl}/{owner.EmployeeId}/deactivate", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0, await CountNotificationsAsync(owner.EmployeeId));
        Assert.DoesNotContain(_factory.Emails.Sent, e => e.To == owner.Email);
    }

    private sealed record Invitee(Guid Id, string Email);

    private async Task<Invitee> InviteAsync(RegisteredDistributor admin)
    {
        var email = $"joiner-{Guid.NewGuid():N}@example.com";
        var response = await AsUser(admin).PostAsJsonAsync(EmployeesUrl,
            new { fullName = "Anita Rao", email, roles = new[] { EmployeeRoles.SalesStaff } });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return new Invitee((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(), email);
    }

    private Task<HttpResponseMessage> SetPasswordAsync(Guid userId, string token) =>
        _anonymous.PostAsJsonAsync("/api/v1/auth/set-password", new { userId, token, newPassword = "Inv1ted!Passw0rd" });

    // Outside a request there is no tenant, so read past the filter.
    private async Task<int> CountNotificationsAsync(Guid employeeId, string? message = null)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await db.Notifications.IgnoreQueryFilters()
            .CountAsync(n => n.EmployeeId == employeeId && (message == null || n.Message == message));
    }

    private HttpClient AsUser(RegisteredDistributor user) => TestAuth.CreateClientWithToken(_factory, user.AccessToken);
}
