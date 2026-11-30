using System.Text;
using DistroFlow.Application.Common;
using DistroFlow.Api.Services;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DistroFlow.Api.Extensions;

/// <summary>HTTP-layer registrations: controllers and how incoming requests are authenticated.</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        services.AddControllers();

        // Errors (including validation, 401/403/404 and unhandled exceptions) use RFC 9457 ProblemDetails.
        services.AddProblemDetails();

        return services;
    }

    /// <summary>Frontend base URL, used to build links in emails. Validated at startup.</summary>
    public static IServiceCollection AddFrontendLinks(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<FrontendOptions>()
            .Bind(configuration.GetSection(FrontendOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    /// <summary>Who is calling: the current tenant, read from the request's JWT.</summary>
    public static IServiceCollection AddCurrentTenant(this IServiceCollection services)
    {
        // Makes IHttpContextAccessor injectable, so services can reach the current request.
        services.AddHttpContextAccessor();

        // Scoped = one per HTTP request, matching the request it reads from.
        services.AddScoped<ICurrentTenant, HttpCurrentTenant>();

        return services;
    }

    /// <summary>
    /// Validates incoming bearer tokens with the same validated <see cref="JwtOptions"/>
    /// used to issue them, so issuing and validation can never drift apart.
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                // Keep claim names exactly as issued ("sub", "role", "tenant_id") instead of
                // remapping them to long XML-namespace URIs.
                bearer.MapInboundClaims = false;

                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    // Only accept the algorithm we sign with (blocks algorithm-confusion attacks).
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    // Default tolerance is 5 minutes; 30 seconds is enough for clock drift.
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = AppClaimTypes.UserId,
                    RoleClaimType = AppClaimTypes.Role
                };
            });

        // Secure by default: every endpoint requires an authenticated user unless it
        // explicitly opts out with [AllowAnonymous] / .AllowAnonymous().
        // Forgetting [Authorize] on a new endpoint therefore cannot expose it.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build());

        return services;
    }
}
