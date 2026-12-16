using DistroFlow.Application.Interfaces.Email;
using Hangfire;

namespace DistroFlow.Infrastructure.Email;

public sealed class HangfireEmailQueue : IEmailQueue
{
    private readonly IBackgroundJobClient _jobs;

    public HangfireEmailQueue(IBackgroundJobClient jobs)
    {
        _jobs = jobs;
    }

    public ValueTask QueueAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        // Hangfire swaps CancellationToken.None for its own shutdown token.
        _jobs.Enqueue<IEmailSender>(sender => sender.SendAsync(message, CancellationToken.None));
        return ValueTask.CompletedTask;
    }
}
