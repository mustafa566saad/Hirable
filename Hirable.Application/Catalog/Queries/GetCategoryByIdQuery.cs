using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Queries;

public record GetCategoryByIdQuery(int Id) : IRequest<CategoryDto>;

public sealed class GetCategoryByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCategoryByIdQuery, CategoryDto>
{
    public async Task<CategoryDto> Handle(GetCategoryByIdQuery request, CancellationToken ct)
    {
        var category = await db.SkillCategories
            .AsNoTracking()
            .Where(c => c.Id == request.Id)
            .Select(c => new CategoryDto(
                c.Id,
                c.Name,
                c.IconUrl,
                c.SortOrder,
                c.Skills.Count(s => s.IsActive)))
            .FirstOrDefaultAsync(ct);

        if (category is null)
        {
            throw new NotFoundException("SkillCategory", request.Id);
        }

        return category;
    }
}
