using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DistroFlow.IntegrationTests.Infrastructure;

public class LoggingSetupTests : IClassFixture<ApiIntegrationTestFactory>
{
    private readonly ApiIntegrationTestFactory _factory;

    public LoggingSetupTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void Application_logs_go_through_serilog()
    {
        var loggerFactory = _factory.Services.GetRequiredService<ILoggerFactory>();

        Assert.Equal("SerilogLoggerFactory", loggerFactory.GetType().Name);
    }
}
