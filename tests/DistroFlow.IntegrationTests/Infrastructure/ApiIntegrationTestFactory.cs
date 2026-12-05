using DistroFlow.Application.Interfaces.Email;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace DistroFlow.IntegrationTests.Infrastructure;

public class ApiIntegrationTestFactory
    : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:18")
            .WithDatabase("distroflow_test")
            .WithUsername("test_user")
            .WithPassword("test_password")
            .Build();

    public string ConnectionString => _postgres.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        using var client = CreateClient();

        using var scope = Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        await dbContext.Database.MigrateAsync();
    }

    public const string JwtSigningKey = "integration-tests-signing-key-not-a-real-secret-0123456789";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Jwt:SigningKey", JwtSigningKey);

        // Every test request comes from the same "IP", so the real limit would trip other tests.
        builder.UseSetting("AuthRateLimit:PermitLimit", "10000");

        builder.UseSetting("FileStorage:RootPath", MediaPath);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_postgres.GetConnectionString()));

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    public FakeEmailSender Emails { get; } = new();

    public string MediaPath { get; } = Path.Combine(Path.GetTempPath(), "distroflow-tests", Guid.NewGuid().ToString("N"));

    public new async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await base.DisposeAsync();

        if (Directory.Exists(MediaPath))
            Directory.Delete(MediaPath, recursive: true);
    }
}
