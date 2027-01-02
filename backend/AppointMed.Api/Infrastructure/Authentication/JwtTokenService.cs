using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AppointMed.Api.Infrastructure.Authentication;

public sealed class JwtTokenService
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _options.EnsureValid();
        _timeProvider = timeProvider;
    }

    public AccessToken CreateAccessToken(
        ApplicationUser user,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions,
        DateTimeOffset? issuedAtUtc = null)
    {
        var issuedAt = issuedAtUtc ?? _timeProvider.GetUtcNow();
        var expiresAt = issuedAt.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(CustomClaimTypes.Subject, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(CustomClaimTypes.Email, user.Email ?? string.Empty),
            new(CustomClaimTypes.GivenName, user.FirstName),
            new(CustomClaimTypes.FamilyName, user.LastName),
        };

        claims.AddRange(roles.Select(role => new Claim(CustomClaimTypes.Role, role)));
        claims.AddRange(permissions.Select(permission => new Claim(CustomClaimTypes.Permission, permission)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var encoded = new JwtSecurityTokenHandler().WriteToken(token);
        return new AccessToken(encoded, expiresAt, (int)(expiresAt - issuedAt).TotalSeconds);
    }
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAtUtc, int ExpiresInSeconds);
