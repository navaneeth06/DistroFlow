using System.Net;
using DistroFlow.Application.Interfaces.Email;

namespace DistroFlow.Application.Emails;

public static class AccessRemovedEmail
{
    public static EmailMessage Create(string to, string employeeName, string distributorName)
    {
        var name = WebUtility.HtmlEncode(employeeName);
        var distributor = WebUtility.HtmlEncode(distributorName);

        var subject = $"Your access to {distributorName} on DistroFlow was removed";

        var html = $"""
            <p>Hi {name},</p>
            <p>Your access to <strong>{distributor}</strong> on DistroFlow was removed, so you can no longer sign in.</p>
            <p>If you think this is a mistake, contact your administrator.</p>
            """;

        var text = $"""
            Hi {employeeName},

            Your access to {distributorName} on DistroFlow was removed, so you can no longer sign in.

            If you think this is a mistake, contact your administrator.
            """;

        return new EmailMessage(to, subject, html, text);
    }
}
