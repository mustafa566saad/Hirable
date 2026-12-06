using FluentValidation;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Core.Entities.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace Hirable.Application.Auth.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>
/// Re-sends the email confirmation link to the specified email address.
/// Safe to call multiple times — does nothing if the email is already confirmed.
/// </summary>
public record ResendConfirmationEmailCommand(string Email) : IRequest;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class ResendConfirmationEmailCommandValidator : AbstractValidator<ResendConfirmationEmailCommand>
{
    public ResendConfirmationEmailCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class ResendConfirmationEmailCommandHandler(
    UserManager<ApplicationUser> userManager,
    IEmailService emailService,
    IConfiguration configuration,
    ICacheService? cache = null)
    : IRequestHandler<ResendConfirmationEmailCommand>
{
    public async Task Handle(ResendConfirmationEmailCommand request, CancellationToken ct)
    {
        // Lookup user — intentionally return success even if email doesn't exist
        // to prevent user enumeration attacks.
        var user = await userManager.FindByEmailAsync(request.Email.Trim());

        // Already confirmed or user doesn't exist — return silently (idempotent + safe)
        if (user is null || user.EmailConfirmed)
            return;

        if (cache is not null)
        {
            try
            {
                var acquired = await cache.TrySetIfNotExistsAsync(
                    $"auth:resend-cooldown:{user.Id}",
                    "1",
                    TimeSpan.FromSeconds(60),
                    ct);
                if (!acquired)
                    return;
            }
            catch
            {
                // Non-fatal if Redis is unavailable; IP rate-limiter still applies
            }
        }

        try
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = EmailConfirmationLinkBuilder.Build(configuration, user.Id, token);

            var html = $"""
                <h2>Confirm Your Email</h2>
                <p>Click the link below to verify your email address:</p>
                <p><a href="{link}" style="padding:10px 20px;background:#4F46E5;color:white;border-radius:6px;text-decoration:none;">Confirm Email</a></p>
                <p>This link expires in 24 hours.</p>
                <p>If you did not create an account, you can ignore this email.</p>
                """;

            await emailService.SendEmailAsync(user.Email!, "Confirm your Hirable account", html, ct);
        }
        catch (Exception)
        {
            // Non-fatal: log but don't reveal errors to caller (security)
        }
    }
}
