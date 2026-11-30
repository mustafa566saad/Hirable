using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Developers.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Developers.Queries;

public record GetMySkillsQuery : IRequest<List<DeveloperSkillDto>>;

public sealed class GetMySkillsQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMySkillsQuery, List<DeveloperSkillDto>>
{
    public async Task<List<DeveloperSkillDto>> Handle(GetMySkillsQuery request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var profile = await db.DeveloperProfiles
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        return await db.DeveloperSkills
            .AsNoTracking()
            .Where(ds => ds.DeveloperProfileId == profile.Id)
            .Include(ds => ds.Skill)
                .ThenInclude(s => s.Category)
            .OrderByDescending(ds => ds.VerificationStatus)
            .ThenByDescending(ds => ds.BestScore)
            .Select(ds => new DeveloperSkillDto(
                ds.Id,
                ds.SkillId,
                ds.Skill.Name,
                ds.Skill.Slug,
                ds.Skill.IconUrl,
                ds.Skill.Category.Name,
                ds.VerificationStatus.ToString(),
                ds.BestScore,
                ds.VerifiedAt))
            .ToListAsync(ct);
    }
}
