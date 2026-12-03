using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class ShopErrors
{
    // Same message for unknown and revoked links, so neither can be told apart.
    // The token is valid but its retailer is gone, e.g. deleted after the session started.
    public static readonly Error RetailerNotFound = Error.NotFound("Retailer not found.");

    public static readonly Error InvalidLink = Error.Unauthorized("This ordering link is invalid or has been revoked.");
}
