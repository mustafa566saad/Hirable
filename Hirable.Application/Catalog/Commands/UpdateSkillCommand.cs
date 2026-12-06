using System.Text.RegularExpressions;
using FluentValidation;
using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record UpdateSkillCommand(
    int Id,
    int CategoryId,
    string Name,
    string? Slug = null,
    string? Description = null,
    string? IconUrl = null,
    int DifficultyTier = 1,
    bool IsActive = true) : IRequest<SkillDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class UpdateSkillCommandValidator : AbstractValidator<UpdateSkillCommand>
{
    public UpdateSkillCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Invalid skill ID.");

        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("A valid category ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Skill name is required.")
            .MaximumLength(100).WithMessage("Skill name cannot exceed 100 characters.");

        RuleFor(x => x.DifficultyTier)
            .InclusiveBetween(1, 5).WithMessage("Difficulty tier must be between 1 and 5.");

        RuleFor(x => x.IconUrl)
            .MaximumLength(500).WithMessage("Icon URL cannot exceed 500 characters.")
            .Must(UrlValidationHelper.IsValidHttpUrl).WithMessage("Icon URL must be a valid http/https URL.")
            .When(x => !string.IsNullOrEmpty(x.IconUrl));

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("Description cannot exceed 2000 characters.")
            .When(x => !string.IsNullOrEmpty(x.Description));
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class UpdateSkillCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateSkillCommand, SkillDto>
{
    public async Task<SkillDto> Handle(UpdateSkillCommand request, CancellationToken ct)
    {
        var skill = await db.Skills
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == request.Id, ct);

        if (skill is null)
        {
            throw new NotFoundException("Skill", request.Id);
        }

        var category = await db.SkillCategories
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, ct);

        if (category is null)
        {
            throw new NotFoundException("SkillCategory", request.CategoryId);
        }

        var normalizedName = request.Name.Trim();
        var rawSlug = string.IsNullOrWhiteSpace(request.Slug) ? normalizedName : request.Slug.Trim();
        var slug = NormalizeSlug(rawSlug);

        // Check uniqueness of slug and name against other skills
        var duplicate = await db.Skills
            .AnyAsync(s => s.Id != request.Id && (s.Slug == slug || s.Name.ToLower() == normalizedName.ToLower()), ct);

        if (duplicate)
        {
            throw new BusinessRuleException($"Another skill with name '{normalizedName}' or slug '{slug}' already exists.");
        }

        skill.CategoryId = category.Id;
        skill.Name = normalizedName;
        skill.Slug = slug;
        skill.Description = request.Description?.Trim();
        skill.IconUrl = request.IconUrl?.Trim();
        skill.DifficultyTier = request.DifficultyTier;
        skill.IsActive = request.IsActive;

        await db.SaveChangesAsync(ct);

        return new SkillDto(
            skill.Id,
            category.Id,
            category.Name,
            skill.Name,
            skill.Slug,
            skill.Description,
            skill.IconUrl,
            skill.DifficultyTier,
            skill.IsActive);
    }

    private static string NormalizeSlug(string input)
    {
        var slug = input.Trim().ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"[\s-]+", "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
    }
}
