using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Controllers;

public class NotificationsControllerTests : IClassFixture<ApiIntegrationTestFactory>
{
    private const string NotificationsUrl = "/api/v1/notifications";

    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public NotificationsControllerTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Lists_only_my_notifications_newest_first()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var colleague = await InviteAsync(admin);
        var now = DateTime.UtcNow;
        await SeedAsync(admin.TenantId, admin.EmployeeId, "Older", now.AddMinutes(-5));
        await SeedAsync(admin.TenantId, admin.EmployeeId, "Newer", now);
        await SeedAsync(admin.TenantId, colleague, "For a colleague", now);

        var client = TestAuth.CreateClientWithToken(_factory, admin.AccessToken);
        var page = await client.GetFromJsonAsync<JsonElement>(NotificationsUrl);

        var messages = page.GetProperty("items").EnumerateArray()
            .Select(n => n.GetProperty("message").GetString())
            .ToList();
        Assert.Equal(["Newer", "Older"], messages);
        Assert.Equal(2, await UnreadCountAsync(client));
    }

    [Fact]
    public async Task Marking_one_read_lowers_the_unread_count()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await SeedAsync(admin.TenantId, admin.EmployeeId, "Order placed", DateTime.UtcNow);
        await SeedAsync(admin.TenantId, admin.EmployeeId, "Stock low", DateTime.UtcNow);
        var client = TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

        var response = await client.PostAsync($"{NotificationsUrl}/{id}/read", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(1, await UnreadCountAsync(client));
        var listed = (await client.GetFromJsonAsync<JsonElement>(NotificationsUrl)).GetProperty("items")
            .EnumerateArray().Single(n => n.GetProperty("id").GetGuid() == id);
        Assert.True(listed.GetProperty("isRead").GetBoolean());
    }

    [Fact]
    public async Task Cannot_mark_a_colleagues_notification_read()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var colleague = await InviteAsync(admin);
        var id = await SeedAsync(admin.TenantId, colleague, "Not yours", DateTime.UtcNow);

        var response = await TestAuth.CreateClientWithToken(_factory, admin.AccessToken)
            .PostAsync($"{NotificationsUrl}/{id}/read", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Mark_all_read_leaves_colleagues_unread()
    {
        var admin = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var colleague = await InviteAsync(admin);
        await SeedAsync(admin.TenantId, admin.EmployeeId, "One", DateTime.UtcNow);
        await SeedAsync(admin.TenantId, admin.EmployeeId, "Two", DateTime.UtcNow);
        var colleaguesId = await SeedAsync(admin.TenantId, colleague, "Theirs", DateTime.UtcNow);
        var client = TestAuth.CreateClientWithToken(_factory, admin.AccessToken);

        var response = await client.PostAsync($"{NotificationsUrl}/read-all", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, await UnreadCountAsync(client));
        Assert.Null((await FindAsync(colleaguesId))!.ReadAtUtc);
    }

    [Fact]
    public async Task Another_distributor_cannot_read_or_mark_my_notifications()
    {
        var mine = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var other = await TestAuth.RegisterAndLoginAsync(_anonymous);
        var id = await SeedAsync(mine.TenantId, mine.EmployeeId, "Private", DateTime.UtcNow);
        var otherClient = TestAuth.CreateClientWithToken(_factory, other.AccessToken);

        var page = await otherClient.GetFromJsonAsync<JsonElement>(NotificationsUrl);
        var mark = await otherClient.PostAsync($"{NotificationsUrl}/{id}/read", null);

        Assert.Empty(page.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, mark.StatusCode);
        Assert.Null((await FindAsync(id))!.ReadAtUtc);
    }

    [Fact]
    public async Task Requires_login()
    {
        var response = await _anonymous.GetAsync($"{NotificationsUrl}/unread-count");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<Guid> InviteAsync(RegisteredDistributor admin)
    {
        var response = await TestAuth.CreateClientWithToken(_factory, admin.AccessToken).PostAsJsonAsync("/api/v1/employees",
            new { fullName = "Anita Rao", email = $"colleague-{Guid.NewGuid():N}@example.com", roles = new[] { EmployeeRoles.SalesStaff } });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> SeedAsync(Guid tenantId, Guid employeeId, string message, DateTime createdAtUtc)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var notification = Notification.Create(tenantId, employeeId, message, null, createdAtUtc);
        db.Notifications.Add(notification);
        await db.SaveChangesAsync();

        return notification.Id;
    }

    // Outside a request there is no tenant, so read past the filter to check the stored row.
    private async Task<Notification?> FindAsync(Guid id)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await db.Notifications.IgnoreQueryFilters().FirstOrDefaultAsync(n => n.Id == id);
    }

    private static async Task<int> UnreadCountAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>($"{NotificationsUrl}/unread-count")).GetProperty("count").GetInt32();
}
