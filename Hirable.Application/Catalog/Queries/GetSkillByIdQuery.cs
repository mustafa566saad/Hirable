using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Queries;

public record GetSkillByIdQuery(int Id) : IRequest<SkillDto>;

public sealed class GetSkillByIdQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService? currentUser = null)
    : IRequestHandler<GetSkillByIdQuery, SkillDto>
{
    public async Task<SkillDto> Handle(GetSkillByIdQuery request, CancellationToken ct)
    {
        var isAdmin = currentUser?.IsInRole("Admin") == true;

        var skill = await db.Skills
            .AsNoTracking()
            .Include(s => s.Category)
            .Where(s => s.Id == request.Id && (isAdmin || s.IsActive))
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
            throw new NotFoundException("Skill", request.Id);
        }

        return skill;
    }
}
