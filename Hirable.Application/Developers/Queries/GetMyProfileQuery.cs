using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Developers.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Developers.Queries;

public record GetMyProfileQuery : IRequest<DeveloperProfileDto>;

public sealed class GetMyProfileQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMyProfileQuery, DeveloperProfileDto>
{
    public async Task<DeveloperProfileDto> Handle(GetMyProfileQuery request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var profile = await db.DeveloperProfiles
            .AsNoTracking()
            .Include(p => p.User)
            .Include(p => p.Skills)
                .ThenInclude(ds => ds.Skill)
                    .ThenInclude(s => s.Category)
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        var skills = profile.Skills
            .OrderByDescending(s => s.VerificationStatus)
            .ThenByDescending(s => s.BestScore)
            .Select(s => new DeveloperSkillDto(
                s.Id,
                s.SkillId,
                s.Skill.Name,
                s.Skill.Slug,
                s.Skill.IconUrl,
                s.Skill.Category.Name,
                s.VerificationStatus.ToString(),
                s.BestScore,
                s.VerifiedAt))
            .ToList();

        return new DeveloperProfileDto(
            profile.Id,
            profile.UserId,
            profile.CandidateNumber,
            profile.User.Email ?? string.Empty,
            profile.FirstName,
            profile.LastName,
            profile.Phone,
            profile.AvatarUrl,
            profile.CountryCode,
            profile.City,
            profile.Bio,
            profile.YearsOfExperience,
            profile.GithubUrl,
            profile.LinkedInUrl,
            profile.PortfolioUrl,
            profile.IsProfilePublic,
            profile.CreatedAt,
            skills);
    }
}
