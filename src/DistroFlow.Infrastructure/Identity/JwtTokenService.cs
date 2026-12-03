using System.Security.Claims;
using System.Text;
using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DistroFlow.Infrastructure.Identity;

public class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly SigningCredentials _signingCredentials;
    private readonly JsonWebTokenHandler _handler = new();

    public JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
        _signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
            SecurityAlgorithms.HmacSha256);
    }

    public AccessToken CreateAccessToken(TokenSubject subject)
    {
        var claims = new List<Claim>
        {
            new(AppClaimTypes.UserId, subject.UserId.ToString()),
            new(AppClaimTypes.EmployeeId, subject.EmployeeId.ToString()),
            new(AppClaimTypes.TenantId, subject.TenantId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(subject.Roles.Select(role => new Claim(AppClaimTypes.Role, role)));

        return Create(claims);
    }

    // Same signing and lifetime as an employee token, but scoped to one retailer.
    public AccessToken CreateRetailerToken(Guid tenantId, Guid retailerId) =>
        Create(
        [
            new(AppClaimTypes.UserId, retailerId.ToString()),
            new(AppClaimTypes.RetailerId, retailerId.ToString()),
            new(AppClaimTypes.TenantId, tenantId.ToString()),
            new(AppClaimTypes.Role, AppRoles.Retailer),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        ]);

    private AccessToken Create(List<Claim> claims)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = _signingCredentials
        };

        return new AccessToken(_handler.CreateToken(descriptor), expiresAt);
    }
}
