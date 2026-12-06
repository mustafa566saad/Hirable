using FluentValidation;
using Hirable.Application.Auth.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Microsoft.Extensions.Configuration;
using Hirable.Core.Entities.Company;
using Hirable.Core.Entities.Identity;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Hirable.Application.Auth.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>
/// Registers a new company / HR account.
/// KYC starts in <see cref="KycStatus.Pending"/> and requires admin review.
/// </summary>
public record RegisterCompanyCommand(
    string Email,
    string Password,
    string CompanyName,
    string? CompanyWebsite,
    string? TaxId,
    string? CommercialRegNumber,
    string? KycDocumentUrl) : IRequest<RegistrationResponse>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class RegisterCompanyCommandValidator : AbstractValidator<RegisterCompanyCommand>
{
    public RegisterCompanyCommandValidator()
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

        RuleFor(x => x.CompanyName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.CompanyWebsite)
            .MaximumLength(500)
            .Must(u => u is null || Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("Company website must be a valid URL.")
            .When(x => x.CompanyWebsite is not null);

        RuleFor(x => x.KycDocumentUrl)
            .MaximumLength(1000)
            .Must(u => u is null || Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("KYC document URL must be a valid URL.")
            .When(x => x.KycDocumentUrl is not null);
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class RegisterCompanyCommandHandler(
    UserManager<ApplicationUser> userManager,
    IEmailService emailService,
    IApplicationDbContext db,
    IConfiguration configuration,
    ILogger<RegisterCompanyCommandHandler> logger,
    ICacheService? cache = null)
    : IRequestHandler<RegisterCompanyCommand, RegistrationResponse>
{
    private const string HrRole = "HR";
    private const string AcceptedMessage =
        "If this email is eligible, a confirmation link has been sent. Please verify your email before signing in.";

    public async Task<RegistrationResponse> Handle(RegisterCompanyCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim();

        // 1. Check uniqueness without leaking account existence (anti-enumeration)
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return new RegistrationResponse(AcceptedMessage);

        // 2. Atomically provision Identity user, HR role, and CompanyProfile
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

            var roleResult = await userManager.AddToRoleAsync(newUser, HrRole);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                throw new BusinessRuleException($"Failed to assign role: {errors}");
            }

            var profile = new CompanyProfile
            {
                UserId = newUser.Id,
                CompanyName = request.CompanyName.Trim(),
                CompanyWebsite = request.CompanyWebsite,
                TaxId = request.TaxId,
                CommercialRegNumber = request.CommercialRegNumber,
                KycDocumentUrl = request.KycDocumentUrl,
                KycStatus = KycStatus.Pending,
                KycSubmittedAt = request.KycDocumentUrl is not null ? DateTimeOffset.UtcNow : null,
            };

            db.CompanyProfiles.Add(profile);
            await db.SaveChangesAsync(innerCt);
            return newUser;
        }, ct);

        logger.LogInformation("Company registered (pending email confirmation): UserId={UserId}, KycStatus=Pending",
            user.Id);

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
                <h2>Welcome to Hirable — Company Account</h2>
                <p>Please confirm your email address to activate your company account.</p>
                <p>Your KYC application is under review. You will receive a separate notification once it has been processed.</p>
                <p><a href="{link}" style="padding:10px 20px;background:#6366f1;color:#fff;border-radius:6px;text-decoration:none;">Confirm Email</a></p>
                """;

            await emailService.SendEmailAsync(user.Email!, "Confirm your Hirable company account", html, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send verification email to {Email}", user.Email);
        }
    }
}
