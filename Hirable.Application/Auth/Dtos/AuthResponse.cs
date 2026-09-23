namespace Hirable.Application.Auth.Dtos;

/// <summary>
/// Returned by all auth endpoints that produce tokens (login, register, refresh).
/// </summary>
public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAt,
    string[] Roles);
