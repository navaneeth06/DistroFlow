namespace DistroFlow.Application.Interfaces.Email;

public interface IEmailSender
{
    // Throws if the mail server does not accept the message.
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string TextBody);
