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

    // Emails are sent by a background worker, so wait for them. Tests share one sender: filter by recipient.
    public async Task<IReadOnlyList<EmailMessage>> WaitForAsync(string recipient, int count = 1)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (true)
        {
            var found = _sent.Where(m => string.Equals(m.To, recipient, StringComparison.OrdinalIgnoreCase)).ToList();
            if (found.Count >= count || DateTime.UtcNow > deadline)
            {
                Assert.True(found.Count >= count, $"Expected {count} email(s), got {found.Count}.");
                return found;
            }

            await Task.Delay(20);
        }
    }

    public async Task<EmailMessage> SingleToAsync(string recipient) =>
        Assert.Single(await WaitForAsync(recipient));

    public async Task<(Guid UserId, string Token)> SetPasswordLinkToAsync(string recipient, int count = 1) =>
        ParseSetPasswordLink((await WaitForAsync(recipient, count)).Last().TextBody);

    public static (Guid UserId, string Token) ParseSetPasswordLink(string text)
    {
        var match = Regex.Match(text, @"/set-password\?userId=(?<userId>[^&\s]+)&token=(?<token>\S+)");
        Assert.True(match.Success, "Email does not contain a set-password link.");
        return (Guid.Parse(match.Groups["userId"].Value), Uri.UnescapeDataString(match.Groups["token"].Value));
    }
}
