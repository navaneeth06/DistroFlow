namespace DistroFlow.Application.Interfaces.Email;

// Hands an email to a background worker so the request doesn't wait on the mail server.
// In memory: anything still queued is lost on restart, which is fine for invites (they can be resent).
public interface IEmailQueue
{
    ValueTask QueueAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
