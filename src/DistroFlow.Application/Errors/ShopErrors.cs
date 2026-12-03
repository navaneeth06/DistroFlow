using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class ShopErrors
{
    // Same message for unknown and revoked links, so neither can be told apart.
    public static readonly Error InvalidLink = Error.Unauthorized("This ordering link is invalid or has been revoked.");
}
