using System.Net;
using DistroFlow.Application.Common;
using DistroFlow.Domain.Constants;
using DistroFlow.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.IntegrationTests.Controllers;

public class AuthorizationDefaultsTests : IClassFixture<ApiIntegrationTestFactory>
{
    private readonly ApiIntegrationTestFactory _factory;
    private readonly HttpClient _anonymous;

    public AuthorizationDefaultsTests(ApiIntegrationTestFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient();
    }

    [Fact]
    public async Task Fallback_policy_requires_an_authenticated_user()
    {
        var policyProvider = _factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();

        var fallback = await policyProvider.GetFallbackPolicyAsync();

        Assert.NotNull(fallback);
        Assert.Contains(fallback.Requirements, r => r is DenyAnonymousAuthorizationRequirement);
    }

    [Fact]
    public async Task Every_non_public_endpoint_requires_an_employee_role_or_is_a_retailer_shop_endpoint()
    {
        var policyProvider = _factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();

        foreach (var endpoint in endpoints.Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is null))
        {
            var policy = await AuthorizationPolicy.CombineAsync(
                             policyProvider, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>())
                         ?? await policyProvider.GetFallbackPolicyAsync();

            // All role requirements must pass, so each one must allow only the expected roles.
            string[] allowed = endpoint.RoutePattern.RawText!.StartsWith("api/v1/shop/")
                ? [AppRoles.Retailer]
                : [.. EmployeeRoles.All];
            var roleChecks = policy!.Requirements.OfType<RolesAuthorizationRequirement>().ToList();
            Assert.True(
                roleChecks.Count > 0 && roleChecks.All(r => r.AllowedRoles.All(allowed.Contains)),
                $"{endpoint.RoutePattern.RawText} does not require the right role.");
        }
    }

    [Theory]
    [InlineData("/api/v1/me")]
    [InlineData("/api/v1/tenant")]
    [InlineData("/api/v1/employees")]
    [InlineData("/api/v1/products")]
    [InlineData("/api/v1/price-lists")]
    [InlineData("/api/v1/retailers")]
    [InlineData("/api/v1/schemes")]
    [InlineData("/api/v1/orders")]
    public async Task A_valid_token_without_an_employee_role_is_forbidden(string url)
    {
        // E.g. a retailer's token: signed by us and for a real tenant, but not an employee.
        var token = TestAuth.IssueToken(_factory, Guid.NewGuid(), "Retailer");

        var response = await TestAuth.CreateClientWithToken(_factory, token).GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public void Only_the_expected_endpoints_are_public()
    {
        // A new public endpoint must be added here on purpose, so it shows up in review.
        string[] expectedPublic =
        [
            "ANY health/live",
            "ANY health/ready",
            "GET openapi/{documentName}.json",
            "POST api/v1/auth/login",
            "POST api/v1/auth/register",
            "POST api/v1/auth/set-password",
            "POST api/v1/shop/session"
        ];

        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints;

        var actualPublic = endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .SelectMany(e => (e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
                .Select(method => $"{method} {e.RoutePattern.RawText!.Trim('/')}"))
            .Order()
            .ToArray();

        Assert.Equal(expectedPublic, actualPublic);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_checks_are_reachable_without_a_token(string url)
    {
        var response = await _anonymous.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/me")]
    [InlineData("/api/v1/tenant")]
    public async Task Protected_endpoints_return_401_without_a_token(string url)
    {
        var response = await _anonymous.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Errors_are_returned_as_problem_details()
    {
        var response = await _anonymous.GetAsync("/api/v1/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
