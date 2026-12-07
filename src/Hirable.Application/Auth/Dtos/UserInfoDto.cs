namespace Hirable.Application.Auth.Dtos;

/// <summary>
/// Returned by the /api/auth/me endpoint.
/// </summary>
public record UserInfoDto(
    Guid Id,
    string Email,
    bool EmailConfirmed,
    string[] Roles);
