using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Tracks.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Tracks.Queries;

public record GetTrackByIdQuery(int Id) : IRequest<TrackDetailDto>;

public sealed class GetTrackByIdQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService? currentUser = null)
    : IRequestHandler<GetTrackByIdQuery, TrackDetailDto>
{
    public async Task<TrackDetailDto> Handle(GetTrackByIdQuery request, CancellationToken ct)
    {
        var isAdmin = currentUser?.IsInRole("Admin") == true;

        var track = await db.LearningTracks
            .AsNoTracking()
            .Include(t => t.TrackSkills)
                .ThenInclude(ts => ts.Skill)
                    .ThenInclude(s => s.Category)
            .Include(t => t.TrackSkills)
                .ThenInclude(ts => ts.Resources)
            .FirstOrDefaultAsync(t => t.Id == request.Id && (isAdmin || t.IsActive), ct);

        if (track is null)
        {
            throw new NotFoundException("LearningTrack", request.Id);
        }

        var skills = track.TrackSkills
            .Where(ts => isAdmin || ts.Skill.IsActive)
            .OrderBy(ts => ts.StageOrder)
            .Select(ts => new TrackSkillDetailDto(
                ts.Id,
                ts.TrackId,
                ts.SkillId,
                ts.Skill.Name,
                ts.Skill.Slug,
                ts.Skill.IconUrl,
                ts.Skill.Category.Name,
                ts.StageOrder,
                ts.IsMandatory,
                ts.Skill.DifficultyTier,
                ts.Resources
                    .OrderBy(r => r.SortOrder)
                    .Select(r => new RoadmapResourceDto(
                        r.Id,
                        r.TrackSkillId,
                        r.Title,
                        r.Url,
                        r.ResourceType.ToString(),
                        r.SortOrder))
                    .ToList()))
            .ToList();

        return new TrackDetailDto(
            track.Id,
            track.Name,
            track.Slug,
            track.Description,
            track.IconUrl,
            track.IsActive,
            skills);
    }
}
