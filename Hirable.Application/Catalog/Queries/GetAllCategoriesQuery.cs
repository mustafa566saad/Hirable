using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Queries;

public record GetAllCategoriesQuery : IRequest<List<CategoryDto>>;

public sealed class GetAllCategoriesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetAllCategoriesQuery, List<CategoryDto>>
{
    public async Task<List<CategoryDto>> Handle(GetAllCategoriesQuery request, CancellationToken ct)
    {
        return await db.SkillCategories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryDto(
                c.Id,
                c.Name,
                c.IconUrl,
                c.SortOrder,
                c.Skills.Count(s => s.IsActive)))
            .ToListAsync(ct);
    }
}
