namespace Hirable.Application.Auth.Dtos;

/// <summary>
/// Returned by token-issuing auth endpoints (login, Google login, refresh).
/// </summary>
public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAt,
    string[] Roles);

/// <summary>
/// Enumeration-safe response returned by registration endpoints prior to email verification.
/// </summary>
public record RegistrationResponse(string Message);
