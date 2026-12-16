using DistroFlow.Application.Emails;

namespace DistroFlow.UnitTests.Emails;

public class AccessRemovedEmailTests
{
    [Fact]
    public void Names_the_distributor_and_has_no_sign_in_link()
    {
        var email = AccessRemovedEmail.Create("anita@example.com", "Anita Rao", "Sharma Traders");

        Assert.Equal("anita@example.com", email.To);
        Assert.Equal("Your access to Sharma Traders on DistroFlow was removed", email.Subject);
        Assert.Contains("Anita Rao", email.TextBody);
        Assert.DoesNotContain("href", email.HtmlBody);
    }

    [Fact]
    public void Html_body_encodes_names()
    {
        var email = AccessRemovedEmail.Create("anita@example.com", "<script>", "A & B Traders");

        Assert.Contains("&lt;script&gt;", email.HtmlBody);
        Assert.Contains("A &amp; B Traders", email.HtmlBody);
    }
}
