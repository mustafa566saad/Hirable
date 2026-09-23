using FluentValidation;
using Hirable.Application.Auth.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Net;

namespace Hirable.Application.Auth.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>Registers a new developer account and returns JWT tokens.</summary>
public record RegisterDeveloperCommand(
    string Email,
    string Password,
    string FirstName,
    string LastName) : IRequest<AuthResponse>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class RegisterDeveloperCommandValidator : AbstractValidator<RegisterDeveloperCommand>
{
    public RegisterDeveloperCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(256);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"\d").WithMessage("Password must contain at least one digit.")
            .Matches(@"[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.");

        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(100);
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class RegisterDeveloperCommandHandler(
    UserManager<ApplicationUser> userManager,
    ITokenService tokenService,
    IEmailService emailService,
    IApplicationDbContext db,
    IConfiguration configuration,
    ILogger<RegisterDeveloperCommandHandler> logger)
    : IRequestHandler<RegisterDeveloperCommand, AuthResponse>
{
    private const string DeveloperRole = "Developer";

    public async Task<AuthResponse> Handle(RegisterDeveloperCommand request, CancellationToken ct)
    {
        // 1. Ensure email is unique
        var existing = await userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            throw new BusinessRuleException($"Email '{request.Email}' is already registered.");

        // 2. Create the Identity user
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
        };

        var identityResult = await userManager.CreateAsync(user, request.Password);
        if (!identityResult.Succeeded)
        {
            var errors = string.Join(", ", identityResult.Errors.Select(e => e.Description));
            throw new BusinessRuleException($"Failed to create user: {errors}");
        }

        // 3. Assign Developer role
        await userManager.AddToRoleAsync(user, DeveloperRole);

        // 4. Create DeveloperProfile (CandidateNumber auto-assigned in entity)
        var profile = new DeveloperProfile
        {
            UserId = user.Id,
            FirstName = request.FirstName,
            LastName = request.LastName,
        };

        db.DeveloperProfiles.Add(profile);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Developer registered: UserId={UserId}, Email={Email}", user.Id, user.Email);

        // 5. Send email verification
        await SendVerificationEmailAsync(user, ct);

        // 6. Issue tokens
        var roles = new List<string> { DeveloperRole };
        var accessToken = tokenService.GenerateAccessToken(user, roles);
        var refreshToken = await tokenService.GenerateRefreshTokenAsync(user.Id, ct);

        return new AuthResponse(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiresAt: DateTimeOffset.UtcNow.Add(tokenService.AccessTokenExpiry),
            Roles: [DeveloperRole]);
    }

    private async Task SendVerificationEmailAsync(ApplicationUser user, CancellationToken ct)
    {
        try
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = WebUtility.UrlEncode(token); // UrlEncode converts '+' → '%2B', safe for browser clicks
            var appUrl = configuration["AppUrl"] ?? "http://localhost:5148";
            var link = $"{appUrl}/api/auth/confirm-email?userId={user.Id}&token={encodedToken}";

            var html = $"""
                <h2>Welcome to Hirable!</h2>
                <p>Please confirm your email address to activate your developer account.</p>
                <p><a href="{link}" style="padding:10px 20px;background:#6366f1;color:#fff;border-radius:6px;text-decoration:none;">Confirm Email</a></p>
                <p>If you did not register, please ignore this email.</p>
                """;

            await emailService.SendEmailAsync(user.Email!, "Confirm your Hirable account", html, ct);
        }
        catch (Exception ex)
        {
            // Non-fatal: log and continue — user can request a new verification link
            logger.LogWarning(ex, "Failed to send verification email to {Email}", user.Email);
        }
    }
}
