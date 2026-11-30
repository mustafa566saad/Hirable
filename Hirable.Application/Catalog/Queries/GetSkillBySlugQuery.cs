using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Queries;

public record GetSkillBySlugQuery(string Slug) : IRequest<SkillDto>;

public sealed class GetSkillBySlugQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetSkillBySlugQuery, SkillDto>
{
    public async Task<SkillDto> Handle(GetSkillBySlugQuery request, CancellationToken ct)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();

        var skill = await db.Skills
            .AsNoTracking()
            .Include(s => s.Category)
            .Where(s => s.Slug.ToLower() == slug)
            .Select(s => new SkillDto(
                s.Id,
                s.CategoryId,
                s.Category.Name,
                s.Name,
                s.Slug,
                s.Description,
                s.IconUrl,
                s.DifficultyTier,
                s.IsActive))
            .FirstOrDefaultAsync(ct);

        if (skill is null)
        {
            throw new NotFoundException("Skill", request.Slug);
        }

        return skill;
    }
}
