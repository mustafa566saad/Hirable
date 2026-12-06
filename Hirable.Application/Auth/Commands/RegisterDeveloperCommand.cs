using FluentValidation;
using Hirable.Application.Auth.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Microsoft.Extensions.Configuration;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Hirable.Application.Auth.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>Registers a new developer account and dispatches an email verification link.</summary>
public record RegisterDeveloperCommand(
    string Email,
    string Password,
    string FirstName,
    string LastName) : IRequest<RegistrationResponse>;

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
    IEmailService emailService,
    IApplicationDbContext db,
    IConfiguration configuration,
    ILogger<RegisterDeveloperCommandHandler> logger,
    ICacheService? cache = null)
    : IRequestHandler<RegisterDeveloperCommand, RegistrationResponse>
{
    private const string DeveloperRole = "Developer";
    private const string AcceptedMessage =
        "If this email is eligible, a confirmation link has been sent. Please verify your email before signing in.";

    public async Task<RegistrationResponse> Handle(RegisterDeveloperCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim();

        // 1. Check uniqueness without leaking account existence (anti-enumeration)
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return new RegistrationResponse(AcceptedMessage);

        // 2. Atomically provision Identity user, Developer role, and DeveloperProfile
        var user = await db.ExecuteInSerializableTransactionAsync(async innerCt =>
        {
            var newUser = new ApplicationUser
            {
                UserName = email,
                Email = email,
            };

            var identityResult = await userManager.CreateAsync(newUser, request.Password);
            if (!identityResult.Succeeded)
            {
                var errors = string.Join(", ", identityResult.Errors.Select(e => e.Description));
                throw new BusinessRuleException($"Failed to create user: {errors}");
            }

            var roleResult = await userManager.AddToRoleAsync(newUser, DeveloperRole);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                throw new BusinessRuleException($"Failed to assign role: {errors}");
            }

            var profile = new DeveloperProfile
            {
                UserId = newUser.Id,
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
            };

            db.DeveloperProfiles.Add(profile);
            await db.SaveChangesAsync(innerCt);
            return newUser;
        }, ct);

        logger.LogInformation("Developer registered (pending email confirmation): UserId={UserId}", user.Id);

        // 3. Send email verification (never issue JWT before EmailConfirmed)
        await SendVerificationEmailAsync(user, ct);

        return new RegistrationResponse(AcceptedMessage);
    }

    private async Task SendVerificationEmailAsync(ApplicationUser user, CancellationToken ct)
    {
        if (cache is not null)
        {
            try
            {
                await cache.TrySetIfNotExistsAsync(
                    $"auth:resend-cooldown:{user.Id}",
                    "1",
                    TimeSpan.FromSeconds(60),
                    ct);
            }
            catch { /* non-fatal */ }
        }

        try
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = EmailConfirmationLinkBuilder.Build(configuration, user.Id, token);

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
