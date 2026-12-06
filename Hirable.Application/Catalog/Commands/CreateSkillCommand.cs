using FluentValidation;
using Hirable.Application.Common;
using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Core.Entities.Catalog;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record CreateSkillCommand(
    int CategoryId,
    string Name,
    string? Slug = null,
    string? Description = null,
    string? IconUrl = null,
    int DifficultyTier = 1) : IRequest<SkillDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class CreateSkillCommandValidator : AbstractValidator<CreateSkillCommand>
{
    public CreateSkillCommandValidator()
    {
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

public sealed class CreateSkillCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateSkillCommand, SkillDto>
{
    public async Task<SkillDto> Handle(CreateSkillCommand request, CancellationToken ct)
    {
        var category = await db.SkillCategories
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, ct);

        if (category is null)
        {
            throw new NotFoundException("SkillCategory", request.CategoryId);
        }

        var normalizedName = request.Name.Trim();
        var rawSlug = string.IsNullOrWhiteSpace(request.Slug) ? normalizedName : request.Slug.Trim();
        var slug = SlugHelper.Normalize(rawSlug);

        // Check uniqueness of slug and name
        var duplicate = await db.Skills
            .AnyAsync(s => s.Slug == slug || s.Name.ToLower() == normalizedName.ToLower(), ct);

        if (duplicate)
        {
            throw new BusinessRuleException($"Skill with name '{normalizedName}' or slug '{slug}' already exists.");
        }

        var skill = new Skill
        {
            CategoryId = category.Id,
            Name = normalizedName,
            Slug = slug,
            Description = request.Description?.Trim(),
            IconUrl = request.IconUrl?.Trim(),
            DifficultyTier = request.DifficultyTier,
            IsActive = true
        };

        db.Skills.Add(skill);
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

}
