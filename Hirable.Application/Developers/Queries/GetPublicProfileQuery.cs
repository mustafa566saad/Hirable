using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Developers.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Developers.Queries;

public record GetPublicProfileQuery(string CandidateNumber) : IRequest<PublicProfileDto>;

public sealed class GetPublicProfileQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetPublicProfileQuery, PublicProfileDto>
{
    public async Task<PublicProfileDto> Handle(GetPublicProfileQuery request, CancellationToken ct)
    {
        var candidateNumber = request.CandidateNumber.Trim();

        var profile = await db.DeveloperProfiles
            .AsNoTracking()
            .Include(p => p.Skills)
                .ThenInclude(ds => ds.Skill)
                    .ThenInclude(s => s.Category)
            .FirstOrDefaultAsync(p => p.CandidateNumber == candidateNumber, ct);

        if (profile is null || !profile.IsProfilePublic)
        {
            throw new NotFoundException("PublicProfile", candidateNumber);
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

        return new PublicProfileDto(
            profile.CandidateNumber,
            profile.FirstName,
            profile.LastName,
            profile.AvatarUrl,
            profile.CountryCode,
            profile.City,
            profile.Bio,
            profile.YearsOfExperience,
            profile.GithubUrl,
            profile.LinkedInUrl,
            profile.PortfolioUrl,
            skills);
    }
}
