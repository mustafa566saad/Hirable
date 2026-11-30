using Hirable.Application.Auth.Commands;
using Hirable.Application.Common.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hirable.UnitTests;

public class GoogleLoginTests
{
    private readonly GoogleLoginCommandValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validator_EmptyIdToken_Fails(string idToken)
    {
        var result = _validator.Validate(new GoogleLoginCommand(idToken));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GoogleLoginCommand.IdToken));
    }

    [Fact]
    public void Validator_NonEmptyIdToken_Passes()
    {
        var result = _validator.Validate(new GoogleLoginCommand("valid-token-value"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Handler_InvalidToken_ThrowsUnauthorized()
    {
        var handler = new GoogleLoginCommandHandler(
            new FakeGoogleAuthService(null),
            userManager: null!,
            tokenService: null!,
            db: null!,
            NullLogger<GoogleLoginCommandHandler>.Instance);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new GoogleLoginCommand("bad-token"), CancellationToken.None));
    }

    [Fact]
    public async Task Handler_UnverifiedEmail_ThrowsUnauthorized()
    {
        var unverifiedUser = new GoogleUserInfo(
            Subject: "sub-123",
            Email: "dev@gmail.com",
            EmailVerified: false,
            FirstName: "Dev",
            LastName: "User");

        var handler = new GoogleLoginCommandHandler(
            new FakeGoogleAuthService(unverifiedUser),
            userManager: null!,
            tokenService: null!,
            db: null!,
            NullLogger<GoogleLoginCommandHandler>.Instance);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new GoogleLoginCommand("unverified-token"), CancellationToken.None));
    }

    private sealed class FakeGoogleAuthService(GoogleUserInfo? result) : IGoogleAuthService
    {
        public Task<GoogleUserInfo?> ValidateIdTokenAsync(string idToken, CancellationToken ct = default)
            => Task.FromResult(result);
    }
}
