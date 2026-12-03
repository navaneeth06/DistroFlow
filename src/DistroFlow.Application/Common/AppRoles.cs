namespace DistroFlow.Application.Common;

public static class AppRoles
{
    // Not an Identity role (retailers have no login): it only appears in link-session tokens.
    public const string Retailer = "Retailer";
}
