using System.Net;
using DistroFlow.Application.Interfaces.Email;

namespace DistroFlow.Application.Emails;

public static class NotificationEmail
{
    public static EmailMessage Create(string to, string message, string pageUrl)
    {
        // The message can contain retailer names, which are user input.
        var html = $"""
            <p>{WebUtility.HtmlEncode(message)}</p>
            <p><a href="{WebUtility.HtmlEncode(pageUrl)}">Open in DistroFlow</a></p>
            """;

        var text = $"""
            {message}

            Open in DistroFlow: {pageUrl}
            """;

        return new EmailMessage(to, message, html, text);
    }
}
