using DistroFlow.Application.Emails;

namespace DistroFlow.UnitTests.Emails;

public class NotificationEmailTests
{
    private const string PageUrl = "https://app.example.com/orders/42";

    [Fact]
    public void Message_is_the_subject_and_the_page_is_linked()
    {
        var email = NotificationEmail.Create("anita@example.com", "New order ORD-000001", PageUrl);

        Assert.Equal("anita@example.com", email.To);
        Assert.Equal("New order ORD-000001", email.Subject);
        Assert.Contains($"href=\"{PageUrl}\"", email.HtmlBody);
        Assert.Contains(PageUrl, email.TextBody);
    }

    [Fact]
    public void Html_body_encodes_the_message()
    {
        var email = NotificationEmail.Create("anita@example.com", "New order from <b>Shop</b>", PageUrl);

        Assert.Contains("&lt;b&gt;Shop&lt;/b&gt;", email.HtmlBody);
        Assert.DoesNotContain("<b>", email.HtmlBody);
    }
}
