using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Hirable.Application.Common.Interfaces;
using Hirable.Core.Entities.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Hirable.Infrastructure.Auth;

/// <summary>
/// JWT access token generation and Redis-backed refresh token lifecycle.
/// </summary>
public sealed class JwtTokenService(
    IOptions<JwtOptions> options,
    ICacheService cache)
    : ITokenService
{
    private readonly JwtOptions _opts = options.Value;

    /// <inheritdoc />
    public TimeSpan AccessTokenExpiry => TimeSpan.FromMinutes(_opts.AccessTokenExpiryMinutes);

    /// <inheritdoc />
    public string GenerateAccessToken(ApplicationUser user, IList<string> roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64),
            // Standard OIDC claim — avoids an extra DB round-trip on GET /auth/me
            new("email_verified", user.EmailConfirmed.ToString().ToLowerInvariant(),
                ClaimValueTypes.Boolean),
        };

        // Add all roles as individual claims
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _opts.Issuer,
            audience: _opts.Audience,
            claims: claims,
            expires: DateTime.UtcNow.Add(AccessTokenExpiry),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <inheritdoc />
    public async Task<string> GenerateRefreshTokenAsync(Guid userId, CancellationToken ct = default)
    {
        // Generate a cryptographically secure random token
        var bytes = RandomNumberGenerator.GetBytes(64);
        var token = Convert.ToBase64String(bytes);

        // Store in Redis: key = "refresh:{token}", value = userId, TTL = 7d
        var key = RefreshKey(token);
        var expiry = TimeSpan.FromDays(_opts.RefreshTokenExpiryDays);
        await cache.SetAsync(key, userId.ToString(), expiry, ct);

        return token;
    }

    /// <inheritdoc />
    public async Task<Guid> ValidateRefreshTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        var key = RefreshKey(refreshToken);
        var userIdStr = await cache.GetAsync(key, ct);

        if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
            throw new UnauthorizedAccessException("Refresh token is invalid or has expired.");

        return userId;
    }

    /// <inheritdoc />
    public async Task<Guid> ConsumeRefreshTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        var key = RefreshKey(refreshToken);
        var userIdStr = await cache.GetAndRemoveAsync(key, ct);

        if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
            throw new UnauthorizedAccessException("Refresh token is invalid or has expired.");

        return userId;
    }

    /// <inheritdoc />
    public async Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        await cache.RemoveAsync(RefreshKey(refreshToken), ct);
    }

    private static string RefreshKey(string token) => $"refresh:{token}";
}

/// <summary>JWT configuration options, bound from appsettings.json "Jwt" section.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;

    /// <summary>HMAC-SHA256 secret key — must be at least 32 characters.</summary>
    public string SecretKey { get; init; } = string.Empty;

    /// <summary>Access token lifetime in minutes. Default: 15.</summary>
    public int AccessTokenExpiryMinutes { get; init; } = 15;

    /// <summary>Refresh token lifetime in days. Default: 7.</summary>
    public int RefreshTokenExpiryDays { get; init; } = 7;
}
