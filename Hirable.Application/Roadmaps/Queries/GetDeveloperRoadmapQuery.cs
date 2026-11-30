using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Roadmaps.Dtos;
using Hirable.Application.Tracks.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Roadmaps.Queries;

public record GetDeveloperRoadmapQuery(Guid EnrollmentId) : IRequest<DeveloperRoadmapDetailDto>;

public sealed class GetDeveloperRoadmapQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetDeveloperRoadmapQuery, DeveloperRoadmapDetailDto>
{
    public async Task<DeveloperRoadmapDetailDto> Handle(GetDeveloperRoadmapQuery request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var profile = await db.DeveloperProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        var enrollment = await db.DeveloperTrackEnrollments
            .AsNoTracking()
            .Include(e => e.Track)
            .Include(e => e.RoadmapSteps)
                .ThenInclude(rs => rs.TrackSkill)
                    .ThenInclude(ts => ts.Skill)
                        .ThenInclude(s => s.Category)
            .Include(e => e.RoadmapSteps)
                .ThenInclude(rs => rs.TrackSkill)
                    .ThenInclude(ts => ts.Skill)
                        .ThenInclude(s => s.Exams)
            .Include(e => e.RoadmapSteps)
                .ThenInclude(rs => rs.TrackSkill)
                    .ThenInclude(ts => ts.Resources)
            .FirstOrDefaultAsync(e => e.Id == request.EnrollmentId && e.DeveloperProfileId == profile.Id, ct);

        if (enrollment is null)
        {
            throw new NotFoundException("DeveloperTrackEnrollment", request.EnrollmentId);
        }

        var steps = enrollment.RoadmapSteps
            .OrderBy(rs => rs.TrackSkill.StageOrder)
            .Select(rs =>
            {
                var skill = rs.TrackSkill.Skill;
                var activeExam = skill.Exams?.FirstOrDefault(e => e.IsActive);

                var resources = rs.TrackSkill.Resources
                    .OrderBy(r => r.SortOrder)
                    .Select(r => new RoadmapResourceDto(
                        r.Id,
                        r.TrackSkillId,
                        r.Title,
                        r.Url,
                        r.ResourceType.ToString(),
                        r.SortOrder))
                    .ToList();

                return new RoadmapStepDetailDto(
                    rs.Id,
                    rs.TrackSkillId,
                    skill.Id,
                    skill.Name,
                    skill.Slug,
                    skill.IconUrl,
                    skill.Category?.Name ?? string.Empty,
                    rs.TrackSkill.StageOrder,
                    rs.TrackSkill.IsMandatory,
                    rs.Status.ToString(),
                    rs.ScorePercent,
                    rs.ExamSessionId,
                    rs.UnlockedAt,
                    rs.CompletedAt,
                    resources,
                    activeExam?.Id);
            })
            .ToList();

        return new DeveloperRoadmapDetailDto(
            enrollment.Id,
            enrollment.Track.Id,
            enrollment.Track.Name,
            enrollment.Track.Slug,
            enrollment.Track.Description,
            enrollment.Status.ToString(),
            enrollment.ProgressPercent,
            enrollment.EnrolledAt,
            enrollment.CompletedAt,
            steps);
    }
}
