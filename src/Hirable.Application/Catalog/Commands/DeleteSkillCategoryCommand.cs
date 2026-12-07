using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Commands;

public record DeleteSkillCategoryCommand(int Id) : IRequest;

public sealed class DeleteSkillCategoryCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteSkillCategoryCommand>
{
    public async Task Handle(DeleteSkillCategoryCommand request, CancellationToken ct)
    {
        var category = await db.SkillCategories
            .Include(c => c.Skills)
            .FirstOrDefaultAsync(c => c.Id == request.Id, ct);

        if (category is null)
        {
            throw new NotFoundException("SkillCategory", request.Id);
        }

        if (category.Skills.Count != 0)
        {
            throw new BusinessRuleException(
                $"Cannot delete category '{category.Name}' because it contains {category.Skills.Count} associated skill(s). Reassign or delete those skills first.");
        }

        db.SkillCategories.Remove(category);
        await db.SaveChangesAsync(ct);
    }
}
