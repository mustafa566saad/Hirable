using FluentValidation;
using Hirable.Application.Auth.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Hirable.Core.Entities.Company;
using Hirable.Core.Entities.Identity;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Net;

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
    string? KycDocumentUrl) : IRequest<AuthResponse>;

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
    ITokenService tokenService,
    IEmailService emailService,
    IApplicationDbContext db,
    IConfiguration configuration,
    ILogger<RegisterCompanyCommandHandler> logger)
    : IRequestHandler<RegisterCompanyCommand, AuthResponse>
{
    private const string HrRole = "HR";

    public async Task<AuthResponse> Handle(RegisterCompanyCommand request, CancellationToken ct)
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

        // 3. Assign HR role (KYC pending — elevated to ApprovedHR after admin review)
        await userManager.AddToRoleAsync(user, HrRole);

        // 4. Create CompanyProfile with KYC data
        var profile = new CompanyProfile
        {
            UserId = user.Id,
            CompanyName = request.CompanyName,
            CompanyWebsite = request.CompanyWebsite,
            TaxId = request.TaxId,
            CommercialRegNumber = request.CommercialRegNumber,
            KycDocumentUrl = request.KycDocumentUrl,
            KycStatus = KycStatus.Pending,
            KycSubmittedAt = request.KycDocumentUrl is not null ? DateTimeOffset.UtcNow : null,
        };

        db.CompanyProfiles.Add(profile);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Company registered: UserId={UserId}, Company={CompanyName}, KycStatus=Pending",
            user.Id, request.CompanyName);

        // 5. Send email verification
        await SendVerificationEmailAsync(user, ct);

        // 6. Issue tokens
        var roles = new List<string> { HrRole };
        var accessToken = tokenService.GenerateAccessToken(user, roles);
        var refreshToken = await tokenService.GenerateRefreshTokenAsync(user.Id, ct);

        return new AuthResponse(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiresAt: DateTimeOffset.UtcNow.Add(tokenService.AccessTokenExpiry),
            Roles: [HrRole]);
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
