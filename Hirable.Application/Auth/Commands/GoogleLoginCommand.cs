using FluentValidation;
using Hirable.Application.Auth.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Hirable.Application.Auth.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>Authenticates or registers a developer account using a Google ID token.</summary>
public record GoogleLoginCommand(string IdToken) : IRequest<AuthResponse>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class GoogleLoginCommandValidator : AbstractValidator<GoogleLoginCommand>
{
    public GoogleLoginCommandValidator()
    {
        RuleFor(x => x.IdToken)
            .NotEmpty().WithMessage("Google ID token is required.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class GoogleLoginCommandHandler(
    IGoogleAuthService googleAuthService,
    UserManager<ApplicationUser> userManager,
    ITokenService tokenService,
    IApplicationDbContext db,
    ILogger<GoogleLoginCommandHandler> logger)
    : IRequestHandler<GoogleLoginCommand, AuthResponse>
{
    private const string DeveloperRole = "Developer";
    private const string GoogleProvider = "Google";

    public async Task<AuthResponse> Handle(GoogleLoginCommand request, CancellationToken ct)
    {
        var googleUser = await googleAuthService.ValidateIdTokenAsync(request.IdToken, ct);
        if (googleUser is null || !googleUser.EmailVerified || string.IsNullOrWhiteSpace(googleUser.Email))
            throw new UnauthorizedAccessException("Invalid or unverified Google ID token.");

        var email = googleUser.Email.Trim();
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                LastLoginAt = DateTimeOffset.UtcNow
            };

            var createResult = await userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new BusinessRuleException($"Failed to create user via Google Sign-In: {errors}");
            }

            await userManager.AddToRoleAsync(user, DeveloperRole);
            await userManager.AddLoginAsync(user, new UserLoginInfo(GoogleProvider, googleUser.Subject, GoogleProvider));

            var profile = new DeveloperProfile
            {
                UserId = user.Id,
                FirstName = string.IsNullOrWhiteSpace(googleUser.FirstName) ? "Developer" : googleUser.FirstName,
                LastName = string.IsNullOrWhiteSpace(googleUser.LastName) ? string.Empty : googleUser.LastName
            };

            db.DeveloperProfiles.Add(profile);
            await db.SaveChangesAsync(ct);

            logger.LogInformation("Developer registered via Google: UserId={UserId}, Email={Email}", user.Id, user.Email);
        }
        else
        {
            if (await userManager.IsLockedOutAsync(user))
                throw new UnauthorizedAccessException("Account is temporarily locked. Please try again later.");

            if (!user.EmailConfirmed)
                user.EmailConfirmed = true;

            user.LastLoginAt = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);

            var existingLogins = await userManager.GetLoginsAsync(user);
            if (!existingLogins.Any(l => l.LoginProvider == GoogleProvider))
            {
                await userManager.AddLoginAsync(user, new UserLoginInfo(GoogleProvider, googleUser.Subject, GoogleProvider));
            }

            logger.LogInformation("User logged in via Google: UserId={UserId}, Email={Email}", user.Id, user.Email);
        }

        var roles = await userManager.GetRolesAsync(user);
        var accessToken = tokenService.GenerateAccessToken(user, roles);
        var refreshToken = await tokenService.GenerateRefreshTokenAsync(user.Id, ct);

        return new AuthResponse(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiresAt: DateTimeOffset.UtcNow.Add(tokenService.AccessTokenExpiry),
            Roles: roles.ToArray());
    }
}
