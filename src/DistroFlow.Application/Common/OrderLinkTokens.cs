using System.Buffers.Text;
using System.Security.Cryptography;

namespace DistroFlow.Application.Common;

public static class OrderLinkTokens
{
    // 256 random bits: unguessable, so a fast hash is enough (no salt or bcrypt needed).
    public static (string Token, string Hash) Create()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (token, Hash(token));
    }

    public static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
}
