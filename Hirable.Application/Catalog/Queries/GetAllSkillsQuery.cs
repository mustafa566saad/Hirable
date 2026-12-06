using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Queries;

public record GetAllSkillsQuery(
    int? CategoryId = null,
    string? Search = null,
    bool IncludeInactive = false) : IRequest<List<SkillSummaryDto>>;

public sealed class GetAllSkillsQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService? currentUser = null)
    : IRequestHandler<GetAllSkillsQuery, List<SkillSummaryDto>>
{
    public async Task<List<SkillSummaryDto>> Handle(GetAllSkillsQuery request, CancellationToken ct)
    {
        var allowInactive = request.IncludeInactive && currentUser?.IsInRole("Admin") == true;

        var query = db.Skills
            .AsNoTracking()
            .Include(s => s.Category)
            .AsQueryable();

        if (!allowInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        if (request.CategoryId.HasValue)
        {
            query = query.Where(s => s.CategoryId == request.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var searchLower = request.Search.Trim().ToLower();
            query = query.Where(s => s.Name.ToLower().Contains(searchLower) || s.Slug.ToLower().Contains(searchLower));
        }

        return await query
            .OrderBy(s => s.Category.SortOrder)
            .ThenBy(s => s.Name)
            .Select(s => new SkillSummaryDto(
                s.Id,
                s.CategoryId,
                s.Category.Name,
                s.Name,
                s.Slug,
                s.IconUrl,
                s.DifficultyTier))
            .ToListAsync(ct);
    }
}
