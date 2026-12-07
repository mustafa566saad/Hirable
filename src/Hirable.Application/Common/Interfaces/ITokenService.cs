using Hirable.Core.Entities.Identity;

namespace Hirable.Application.Common.Interfaces;

/// <summary>
/// Generates and validates JWT access tokens and refresh tokens.
/// Refresh tokens are stored / validated against Redis.
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Generates a short-lived JWT access token for the given user and roles.
    /// </summary>
    /// <param name="user">The user for whom the token is generated.</param>
    /// <param name="roles">The user's current roles to embed as claims.</param>
    string GenerateAccessToken(ApplicationUser user, IList<string> roles);

    /// <summary>
    /// Generates a cryptographically random refresh token, persists it in Redis,
    /// and returns the raw token string.
    /// </summary>
    Task<string> GenerateRefreshTokenAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Validates the refresh token against Redis.
    /// Returns the owner's UserId on success, throws <see cref="UnauthorizedAccessException"/> on failure.
    /// </summary>
    Task<Guid> ValidateRefreshTokenAsync(string refreshToken, CancellationToken ct = default);

    /// <summary>
    /// Atomically validates and consumes (deletes) the refresh token in a single operation
    /// to prevent concurrent replay races during rotation.
    /// </summary>
    Task<Guid> ConsumeRefreshTokenAsync(string refreshToken, CancellationToken ct = default);

    /// <summary>
    /// Revokes a refresh token by removing it from Redis.
    /// </summary>
    Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken ct = default);

    /// <summary>The configured access token lifetime.</summary>
    TimeSpan AccessTokenExpiry { get; }
}
