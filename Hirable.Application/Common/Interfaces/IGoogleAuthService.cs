namespace Hirable.Application.Common.Interfaces;

public sealed record GoogleUserInfo(
    string Subject,
    string Email,
    bool EmailVerified,
    string FirstName,
    string LastName);

public interface IGoogleAuthService
{
    Task<GoogleUserInfo?> ValidateIdTokenAsync(string idToken, CancellationToken ct = default);
}
