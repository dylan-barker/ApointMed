using System.Security.Cryptography;
using System.Text;
using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace AppointMed.Api.Infrastructure.Authentication;

public sealed class AuthSessionService : IAuthSessionService
{
    private const int RefreshTokenByteLength = 64;

    private readonly AppDbContext _db;
    private readonly JwtTokenService _jwtTokenService;
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuthSessionService> _logger;

    public AuthSessionService(
        AppDbContext db,
        JwtTokenService jwtTokenService,
        IOptions<JwtOptions> options,
        TimeProvider timeProvider,
        ILogger<AuthSessionService> logger)
    {
        _db = db;
        _jwtTokenService = jwtTokenService;
        _options = options.Value;
        _options.EnsureValid();
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<AuthResponse> IssueAsync(ApplicationUser user, CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var (rawToken, tokenHash) = GenerateRefreshToken();
        var refreshExpiresAtUtc = now.UtcDateTime.AddDays(_options.RefreshTokenDays);

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            FamilyId = Guid.NewGuid(),
            ExpiresAtUtc = refreshExpiresAtUtc,
        });
        await _db.SaveChangesAsync(cancellationToken);

        var (roles, permissions) = await GetRolesAndPermissionsAsync(user.Id, cancellationToken);
        var accessToken = _jwtTokenService.CreateAccessToken(user, roles, permissions, now);

        return BuildResponse(user, roles, accessToken, rawToken, refreshExpiresAtUtc);
    }

    public async Task<Result<AuthResponse>> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Result<AuthResponse>.Failure(InvalidRefreshToken());
        }

        var now = _timeProvider.GetUtcNow();
        var nowUtc = now.UtcDateTime;
        var tokenHash = HashToken(refreshToken);

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        await LockTokensAsync(
            """SELECT "Id" FROM "RefreshTokens" WHERE "TokenHash" = @key FOR UPDATE""",
            tokenHash,
            cancellationToken);

        var token = await _db.RefreshTokens
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken);

        if (token is null)
        {
            return Result<AuthResponse>.Failure(InvalidRefreshToken());
        }

        if (token.RevokedAtUtc is not null)
        {
            await LockTokensAsync(
                """SELECT "Id" FROM "RefreshTokens" WHERE "FamilyId" = @key ORDER BY "Id" FOR UPDATE""",
                token.FamilyId,
                cancellationToken);
            await RevokeFamilyAsync(token.FamilyId, nowUtc, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogWarning(
                "Refresh token replay detected for user {UserId} in token family {FamilyId}; the family was revoked.",
                token.UserId,
                token.FamilyId);
            return Result<AuthResponse>.Failure(InvalidRefreshToken());
        }

        if (token.ExpiresAtUtc <= nowUtc)
        {
            _logger.LogInformation(
                "Expired refresh token presented for user {UserId} in token family {FamilyId}.",
                token.UserId,
                token.FamilyId);
            return Result<AuthResponse>.Failure(InvalidRefreshToken());
        }

        var user = token.User;
        if (user is null || !user.IsActive)
        {
            await RevokeFamilyAsync(token.FamilyId, nowUtc, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result<AuthResponse>.Failure(InvalidRefreshToken());
        }

        var (newRawToken, newTokenHash) = GenerateRefreshToken();
        var newExpiresAtUtc = nowUtc.AddDays(_options.RefreshTokenDays);

        token.RevokedAtUtc = nowUtc;
        token.ReplacedByTokenHash = newTokenHash;
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newTokenHash,
            FamilyId = token.FamilyId,
            ExpiresAtUtc = newExpiresAtUtc,
        });

        await _db.SaveChangesAsync(cancellationToken);

        var (roles, permissions) = await GetRolesAndPermissionsAsync(user.Id, cancellationToken);
        var accessToken = _jwtTokenService.CreateAccessToken(user, roles, permissions, now);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Refresh token rotated for user {UserId} in token family {FamilyId}.",
            user.Id,
            token.FamilyId);

        return Result<AuthResponse>.Success(
            BuildResponse(user, roles, accessToken, newRawToken, newExpiresAtUtc));
    }

    public async Task<Result> LogoutAsync(
        Guid currentUserId,
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Result.Success();
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var tokenHash = HashToken(refreshToken);

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        await LockTokensAsync(
            """SELECT "Id" FROM "RefreshTokens" WHERE "TokenHash" = @key FOR UPDATE""",
            tokenHash,
            cancellationToken);

        var token = await _db.RefreshTokens
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken);

        if (token is null)
        {
            return Result.Success();
        }

        if (token.UserId != currentUserId)
        {
            return Result.Failure(Error.Forbidden(
                OwnershipChecks.ForbiddenCode,
                "You may only access your own data."));
        }

        await RevokeFamilyAsync(token.FamilyId, nowUtc, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "User {UserId} logged out; token family {FamilyId} was revoked.",
            currentUserId,
            token.FamilyId);
        return Result.Success();
    }

    public Task RevokeAllSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        return _db.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(token => token.RevokedAtUtc, nowUtc)
                    .SetProperty(token => token.UpdatedAtUtc, nowUtc),
                cancellationToken);
    }

    private static AuthResponse BuildResponse(
        ApplicationUser user,
        IReadOnlyList<string> roles,
        AccessToken accessToken,
        string refreshToken,
        DateTime refreshExpiresAtUtc) =>
        new(
            accessToken.Value,
            "Bearer",
            accessToken.ExpiresAtUtc.UtcDateTime,
            accessToken.ExpiresInSeconds,
            refreshToken,
            refreshExpiresAtUtc,
            new AuthUserResponse(
                user.Id,
                user.Email ?? string.Empty,
                user.FirstName,
                user.LastName,
                roles));

    private async Task<(IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions)> GetRolesAndPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var roleIds = await _db.UserRoles
            .AsNoTracking()
            .Where(userRole => userRole.UserId == userId)
            .Select(userRole => userRole.RoleId)
            .ToListAsync(cancellationToken);

        if (roleIds.Count == 0)
        {
            return ([], []);
        }

        var roles = await _db.Roles
            .AsNoTracking()
            .Where(role => roleIds.Contains(role.Id))
            .Select(role => role.Name!)
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

        var permissions = await _db.RolePermissions
            .AsNoTracking()
            .Where(rolePermission => roleIds.Contains(rolePermission.RoleId))
            .Select(rolePermission => rolePermission.Permission.Name)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

        return (roles, permissions);
    }

    private Task<int> RevokeFamilyAsync(Guid familyId, DateTime revokedAtUtc, CancellationToken cancellationToken) =>
        _db.RefreshTokens
            .Where(token => token.FamilyId == familyId && token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(token => token.RevokedAtUtc, revokedAtUtc)
                    .SetProperty(token => token.UpdatedAtUtc, revokedAtUtc),
                cancellationToken);

    private async Task LockTokensAsync(string sql, object parameterValue, CancellationToken cancellationToken)
    {
        var connection = _db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText = sql;

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@key";
        parameter.Value = parameterValue;
        command.Parameters.Add(parameter);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
        }
    }

    private static (string RawToken, string TokenHash) GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(RefreshTokenByteLength);
        var rawToken = Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        return (rawToken, HashToken(rawToken));
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static Error InvalidRefreshToken() =>
        Error.Unauthorized("invalid_refresh_token", "The refresh token is invalid or has expired.");
}
