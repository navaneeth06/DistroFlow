namespace DistroFlow.Application.Interfaces.Email;

// Hands an email to a background job so the request doesn't wait on the mail server.
public interface IEmailQueue
{
    ValueTask QueueAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
