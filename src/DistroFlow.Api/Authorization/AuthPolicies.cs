namespace DistroFlow.Api.Authorization;

public static class AuthPolicies
{
    // A retailer's link-session token. Employee endpoints reject it through the default policy.
    public const string Retailer = "Retailer";
}
