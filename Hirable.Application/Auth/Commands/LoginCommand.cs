using FluentValidation;
using Hirable.Application.Auth.Dtos;
using Hirable.Application.Common.Interfaces;
using Hirable.Core.Entities.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Hirable.Application.Auth.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>Authenticates a user and returns JWT access + refresh tokens.</summary>
public record LoginCommand(
    string Email,
    string Password) : IRequest<AuthResponse>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email or username is required.");
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class LoginCommandHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ITokenService tokenService,
    ILogger<LoginCommandHandler> logger)
    : IRequestHandler<LoginCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken ct)
    {
        // 1. Find user by email or username
        var identifier = request.Email.Trim();
        var user = await userManager.FindByEmailAsync(identifier)
            ?? await userManager.FindByNameAsync(identifier)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

        // 2. Validate password (checkPasswordSignInAsync does NOT set auth cookies)
        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
            throw new UnauthorizedAccessException("Account is temporarily locked. Please try again later.");

        if (result.IsNotAllowed)
            throw new UnauthorizedAccessException("Account is not allowed to sign in. Please confirm your email.");

        if (!result.Succeeded)
            throw new UnauthorizedAccessException("Invalid email or password.");

        // 3. Update last login timestamp
        user.LastLoginAt = DateTimeOffset.UtcNow;
        await userManager.UpdateAsync(user);

        // 4. Fetch roles and issue tokens
        var roles = await userManager.GetRolesAsync(user);
        var accessToken = tokenService.GenerateAccessToken(user, roles);
        var refreshToken = await tokenService.GenerateRefreshTokenAsync(user.Id, ct);

        logger.LogInformation("User logged in: UserId={UserId}, Email={Email}", user.Id, user.Email);

        return new AuthResponse(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiresAt: DateTimeOffset.UtcNow.Add(tokenService.AccessTokenExpiry),
            Roles: roles.ToArray());
    }
}
