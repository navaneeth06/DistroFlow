using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using DistroFlow.Application.Interfaces.Email;

namespace DistroFlow.IntegrationTests.Infrastructure;

// A recipient containing FailingRecipientMarker simulates a mail server error.
public sealed class FakeEmailSender : IEmailSender
{
    public const string FailingRecipientMarker = "mail-server-down";

    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public IReadOnlyCollection<EmailMessage> Sent => _sent;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (message.To.Contains(FailingRecipientMarker, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Simulated SMTP failure.");
        }

        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    // Tests share one sender, so filter by recipient.
    public EmailMessage SingleTo(string recipient) =>
        Assert.Single(_sent, m => string.Equals(m.To, recipient, StringComparison.OrdinalIgnoreCase));

    public (Guid UserId, string Token) SetPasswordLinkTo(string recipient)
    {
        var latest = _sent.Last(m => string.Equals(m.To, recipient, StringComparison.OrdinalIgnoreCase));
        return ParseSetPasswordLink(latest.TextBody);
    }

    public static (Guid UserId, string Token) ParseSetPasswordLink(string text)
    {
        var match = Regex.Match(text, @"/set-password\?userId=(?<userId>[^&\s]+)&token=(?<token>\S+)");
        Assert.True(match.Success, "Email does not contain a set-password link.");
        return (Guid.Parse(match.Groups["userId"].Value), Uri.UnescapeDataString(match.Groups["token"].Value));
    }
}
