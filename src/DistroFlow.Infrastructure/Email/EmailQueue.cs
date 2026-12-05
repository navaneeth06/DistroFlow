using System.Threading.Channels;
using DistroFlow.Application.Interfaces.Email;

namespace DistroFlow.Infrastructure.Email;

// Singleton: requests write, EmailSendingService reads.
public sealed class EmailQueue : IEmailQueue
{
    // Bounded, so a mail outage can't grow memory forever; when full, QueueAsync waits for room.
    private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(100);

    public ValueTask QueueAsync(EmailMessage message, CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(message, cancellationToken);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
