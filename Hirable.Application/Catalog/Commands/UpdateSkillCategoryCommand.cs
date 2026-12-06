using FluentValidation;
using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record UpdateSkillCategoryCommand(
    int Id,
    string Name,
    string? IconUrl = null,
    int SortOrder = 0) : IRequest<CategoryDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class UpdateSkillCategoryCommandValidator : AbstractValidator<UpdateSkillCategoryCommand>
{
    public UpdateSkillCategoryCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Invalid category ID.");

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

public sealed class UpdateSkillCategoryCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateSkillCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(UpdateSkillCategoryCommand request, CancellationToken ct)
    {
        var category = await db.SkillCategories
            .Include(c => c.Skills)
            .FirstOrDefaultAsync(c => c.Id == request.Id, ct);

        if (category is null)
        {
            throw new NotFoundException("SkillCategory", request.Id);
        }

        var normalizedName = request.Name.Trim();
        var duplicateExists = await db.SkillCategories
            .AnyAsync(c => c.Id != request.Id && c.Name.ToLower() == normalizedName.ToLower(), ct);

        if (duplicateExists)
        {
            throw new BusinessRuleException($"Another skill category with name '{normalizedName}' already exists.");
        }

        category.Name = normalizedName;
        category.IconUrl = request.IconUrl?.Trim();
        category.SortOrder = request.SortOrder;

        await db.SaveChangesAsync(ct);

        return new CategoryDto(
            category.Id,
            category.Name,
            category.IconUrl,
            category.SortOrder,
            category.Skills.Count);
    }
}
