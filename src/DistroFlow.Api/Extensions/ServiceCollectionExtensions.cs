using System.Text;
using System.Threading.RateLimiting;
using DistroFlow.Api.Authorization;
using DistroFlow.Application.Common;
using DistroFlow.Api.RateLimiting;
using DistroFlow.Api.Services;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Domain.Constants;
using DistroFlow.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DistroFlow.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        services.AddControllers();

        // RFC 9457 error bodies, also for validation, 401/403 and unhandled exceptions.
        services.AddProblemDetails();

        return services;
    }

    public static IServiceCollection AddFrontendLinks(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<FrontendOptions>()
            .Bind(configuration.GetSection(FrontendOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    // Slows down password guessing and sign-up spam: a fixed number of auth calls per IP per window.
    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AuthRateLimitOptions>()
            .Bind(configuration.GetSection(AuthRateLimitOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(AuthRateLimitOptions.PolicyName, httpContext =>
            {
                var limit = httpContext.RequestServices.GetRequiredService<IOptions<AuthRateLimitOptions>>().Value;

                return RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limit.PermitLimit,
                        Window = TimeSpan.FromSeconds(limit.WindowSeconds)
                    });
            });
        });

        return services;
    }

    public static IServiceCollection AddCurrentTenant(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();

        services.AddScoped<ICurrentTenant, HttpCurrentTenant>();
        services.AddScoped<ICurrentEmployee, HttpCurrentEmployee>();

        return services;
    }

    // Uses the same JwtOptions as token issuing, so the two can't drift apart.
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

                // Keep claim names as issued ("sub", "tenant_id") instead of long XML-namespace URIs.
                bearer.MapInboundClaims = false;

                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    // Blocks algorithm-confusion attacks.
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = AppClaimTypes.UserId,
                    RoleClaimType = AppClaimTypes.Role
                };
            });

        // Secure by default: [Authorize], or no attribute at all, means "an employee".
        // An endpoint is public only with [AllowAnonymous]; other callers need a policy named on purpose.
        var employeesOnly = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireRole(EmployeeRoles.All)
            .Build();

        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(employeesOnly)
            .SetFallbackPolicy(employeesOnly)
            .AddPolicy(AuthPolicies.Retailer, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AppRoles.Retailer)
                .RequireClaim(AppClaimTypes.RetailerId));

        return services;
    }
}
