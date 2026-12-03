using DistroFlow.Application.Common;

namespace DistroFlow.UnitTests.Common;

public class OrderLinkTokensTests
{
    [Fact]
    public void Each_token_is_different_and_url_safe()
    {
        var first = OrderLinkTokens.Create();
        var second = OrderLinkTokens.Create();

        Assert.NotEqual(first.Token, second.Token);
        Assert.Equal(43, first.Token.Length); // 32 bytes in base64url, no padding
        Assert.Matches("^[A-Za-z0-9_-]+$", first.Token);
    }

    [Fact]
    public void Hash_is_the_sha256_of_the_token_and_matches_on_lookup()
    {
        var (token, hash) = OrderLinkTokens.Create();

        Assert.Equal(64, hash.Length);
        Assert.Equal(hash, OrderLinkTokens.Hash(token));
        Assert.NotEqual(hash, OrderLinkTokens.Hash(token + "x"));
    }
}
