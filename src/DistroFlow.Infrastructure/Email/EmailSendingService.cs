using DistroFlow.Application.Interfaces.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DistroFlow.Infrastructure.Email;

// Runs for the lifetime of the app and sends queued emails one at a time.
public sealed class EmailSendingService : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailSendingService> _logger;

    public EmailSendingService(EmailQueue queue, IServiceScopeFactory scopeFactory, ILogger<EmailSendingService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                // The sender is scoped, and a BackgroundService has no request scope of its own.
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IEmailSender>().SendAsync(message, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One bad email must not stop the worker. No address in the log (personal data).
                _logger.LogError(ex, "Queued email \"{Subject}\" could not be sent", message.Subject);
            }
        }
    }
}
