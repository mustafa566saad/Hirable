using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Application.Developers.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Developers.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record UpdateDeveloperProfileCommand(
    string? FirstName,
    string? LastName,
    string? Phone,
    string? AvatarUrl,
    string? CountryCode,
    string? City,
    string? Bio,
    int YearsOfExperience,
    string? GithubUrl,
    string? LinkedInUrl,
    string? PortfolioUrl,
    bool IsProfilePublic) : IRequest<DeveloperProfileDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class UpdateDeveloperProfileCommandValidator : AbstractValidator<UpdateDeveloperProfileCommand>
{
    public UpdateDeveloperProfileCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .MaximumLength(100).WithMessage("First name cannot exceed 100 characters.");

        RuleFor(x => x.LastName)
            .MaximumLength(100).WithMessage("Last name cannot exceed 100 characters.");

        RuleFor(x => x.Phone)
            .MaximumLength(30).WithMessage("Phone number cannot exceed 30 characters.");

        RuleFor(x => x.AvatarUrl)
            .MaximumLength(500).WithMessage("Avatar URL cannot exceed 500 characters.")
            .Must(UrlValidationHelper.IsValidHttpUrl).WithMessage("Avatar URL must be a valid http/https URL.")
            .When(x => !string.IsNullOrEmpty(x.AvatarUrl));

        RuleFor(x => x.CountryCode)
            .MaximumLength(5).WithMessage("Country code cannot exceed 5 characters.");

        RuleFor(x => x.City)
            .MaximumLength(100).WithMessage("City cannot exceed 100 characters.");

        RuleFor(x => x.Bio)
            .MaximumLength(2000).WithMessage("Bio cannot exceed 2000 characters.");

        RuleFor(x => x.YearsOfExperience)
            .InclusiveBetween(0, 50).WithMessage("Years of experience must be between 0 and 50.");

        RuleFor(x => x.GithubUrl)
            .MaximumLength(255).WithMessage("GitHub URL cannot exceed 255 characters.")
            .Must(UrlValidationHelper.IsValidHttpUrl).WithMessage("GitHub URL must be a valid http/https URL.")
            .When(x => !string.IsNullOrEmpty(x.GithubUrl));

        RuleFor(x => x.LinkedInUrl)
            .MaximumLength(255).WithMessage("LinkedIn URL cannot exceed 255 characters.")
            .Must(UrlValidationHelper.IsValidHttpUrl).WithMessage("LinkedIn URL must be a valid http/https URL.")
            .When(x => !string.IsNullOrEmpty(x.LinkedInUrl));

        RuleFor(x => x.PortfolioUrl)
            .MaximumLength(255).WithMessage("Portfolio URL cannot exceed 255 characters.")
            .Must(UrlValidationHelper.IsValidHttpUrl).WithMessage("Portfolio URL must be a valid http/https URL.")
            .When(x => !string.IsNullOrEmpty(x.PortfolioUrl));
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class UpdateDeveloperProfileCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateDeveloperProfileCommand, DeveloperProfileDto>
{
    public async Task<DeveloperProfileDto> Handle(UpdateDeveloperProfileCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var profile = await db.DeveloperProfiles
            .Include(p => p.User)
            .Include(p => p.Skills)
                .ThenInclude(ds => ds.Skill)
                    .ThenInclude(s => s.Category)
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        profile.FirstName = request.FirstName?.Trim();
        profile.LastName = request.LastName?.Trim();
        profile.Phone = request.Phone?.Trim();
        profile.AvatarUrl = request.AvatarUrl?.Trim();
        profile.CountryCode = request.CountryCode?.Trim();
        profile.City = request.City?.Trim();
        profile.Bio = request.Bio?.Trim();
        profile.YearsOfExperience = request.YearsOfExperience;
        profile.GithubUrl = request.GithubUrl?.Trim();
        profile.LinkedInUrl = request.LinkedInUrl?.Trim();
        profile.PortfolioUrl = request.PortfolioUrl?.Trim();
        profile.IsProfilePublic = request.IsProfilePublic;
        profile.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);

        var skills = profile.Skills
            .OrderByDescending(s => s.VerificationStatus)
            .ThenByDescending(s => s.BestScore)
            .Select(s => new DeveloperSkillDto(
                s.Id,
                s.SkillId,
                s.Skill.Name,
                s.Skill.Slug,
                s.Skill.IconUrl,
                s.Skill.Category.Name,
                s.VerificationStatus.ToString(),
                s.BestScore,
                s.VerifiedAt))
            .ToList();

        return new DeveloperProfileDto(
            profile.Id,
            profile.UserId,
            profile.CandidateNumber,
            profile.User.Email ?? string.Empty,
            profile.FirstName,
            profile.LastName,
            profile.Phone,
            profile.AvatarUrl,
            profile.CountryCode,
            profile.City,
            profile.Bio,
            profile.YearsOfExperience,
            profile.GithubUrl,
            profile.LinkedInUrl,
            profile.PortfolioUrl,
            profile.IsProfilePublic,
            profile.CreatedAt,
            skills);
    }
}
