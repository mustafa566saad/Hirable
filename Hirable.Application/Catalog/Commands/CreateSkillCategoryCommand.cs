using FluentValidation;
using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Core.Entities.Catalog;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record CreateSkillCategoryCommand(
    string Name,
    string? IconUrl = null,
    int SortOrder = 0) : IRequest<CategoryDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class CreateSkillCategoryCommandValidator : AbstractValidator<CreateSkillCategoryCommand>
{
    public CreateSkillCategoryCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(100).WithMessage("Category name cannot exceed 100 characters.");

        RuleFor(x => x.IconUrl)
            .MaximumLength(500).WithMessage("Icon URL cannot exceed 500 characters.")
            .Must(UrlValidationHelper.IsValidHttpUrl).WithMessage("Icon URL must be a valid http/https URL.")
            .When(x => !string.IsNullOrEmpty(x.IconUrl));
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class CreateSkillCategoryCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateSkillCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(CreateSkillCategoryCommand request, CancellationToken ct)
    {
        var normalizedName = request.Name.Trim();
        var exists = await db.SkillCategories
            .AnyAsync(c => c.Name.ToLower() == normalizedName.ToLower(), ct);

        if (exists)
        {
            throw new BusinessRuleException($"Skill category with name '{normalizedName}' already exists.");
        }

        var category = new SkillCategory
        {
            Name = normalizedName,
            IconUrl = request.IconUrl?.Trim(),
            SortOrder = request.SortOrder
        };

        db.SkillCategories.Add(category);
        await db.SaveChangesAsync(ct);

        return new CategoryDto(
            category.Id,
            category.Name,
            category.IconUrl,
            category.SortOrder,
            SkillsCount: 0);
    }
}
