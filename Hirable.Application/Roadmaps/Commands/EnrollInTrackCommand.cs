using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Roadmaps.Dtos;
using Hirable.Application.Tracks.Dtos;
using Hirable.Core.Entities.Catalog;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Roadmaps.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record EnrollInTrackCommand(int TrackId) : IRequest<DeveloperRoadmapDetailDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class EnrollInTrackCommandValidator : AbstractValidator<EnrollInTrackCommand>
{
    public EnrollInTrackCommandValidator()
    {
        RuleFor(x => x.TrackId)
            .GreaterThan(0).WithMessage("Valid track ID is required.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class EnrollInTrackCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<EnrollInTrackCommand, DeveloperRoadmapDetailDto>
{
    public async Task<DeveloperRoadmapDetailDto> Handle(EnrollInTrackCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var profile = await db.DeveloperProfiles
            .Include(p => p.Skills)
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        var track = await db.LearningTracks
            .Include(t => t.TrackSkills)
                .ThenInclude(ts => ts.Skill)
                    .ThenInclude(s => s.Category)
            .Include(t => t.TrackSkills)
                .ThenInclude(ts => ts.Skill)
                    .ThenInclude(s => s.Exams)
            .Include(t => t.TrackSkills)
                .ThenInclude(ts => ts.Resources)
            .FirstOrDefaultAsync(t => t.Id == request.TrackId && t.IsActive, ct);

        if (track is null)
        {
            throw new NotFoundException("LearningTrack", request.TrackId);
        }

        // Check for existing active enrollment
        var existingEnrollment = await db.DeveloperTrackEnrollments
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
            .FirstOrDefaultAsync(e => e.DeveloperProfileId == profile.Id && e.TrackId == track.Id, ct);

        if (existingEnrollment is not null)
        {
            // Already enrolled — return current roadmap
            return MapToDetailDto(existingEnrollment, track);
        }

        var orderedTrackSkills = track.TrackSkills.OrderBy(ts => ts.StageOrder).ToList();
        var now = DateTimeOffset.UtcNow;

        var enrollment = new DeveloperTrackEnrollment
        {
            DeveloperProfileId = profile.Id,
            TrackId = track.Id,
            Status = TrackEnrollmentStatus.Active,
            EnrolledAt = now
        };

        db.DeveloperTrackEnrollments.Add(enrollment);

        var steps = new List<RoadmapStep>();
        var firstUnverifiedFound = false;

        foreach (var trackSkill in orderedTrackSkills)
        {
            var devSkill = profile.Skills.FirstOrDefault(ds => ds.SkillId == trackSkill.SkillId);
            var isPassed = devSkill?.VerificationStatus == VerificationStatus.Passed;

            RoadmapStepStatus status;
            int? score = null;
            DateTimeOffset? completedAt = null;
            DateTimeOffset? unlockedAt = null;

            if (isPassed)
            {
                status = RoadmapStepStatus.Verified;
                score = devSkill!.BestScore;
                completedAt = devSkill.VerifiedAt ?? now;
                unlockedAt = now;
            }
            else if (!firstUnverifiedFound)
            {
                status = RoadmapStepStatus.Available;
                unlockedAt = now;
                firstUnverifiedFound = true;
            }
            else
            {
                status = RoadmapStepStatus.Locked;
            }

            var step = new RoadmapStep
            {
                Enrollment = enrollment,
                TrackSkillId = trackSkill.Id,
                Status = status,
                ScorePercent = score,
                UnlockedAt = unlockedAt,
                CompletedAt = completedAt
            };

            steps.Add(step);
            db.RoadmapSteps.Add(step);
        }

        // Calculate progress
        var totalSteps = orderedTrackSkills.Count;
        var verifiedCount = steps.Count(s => s.Status == RoadmapStepStatus.Verified);
        var progressPercent = totalSteps > 0 ? (verifiedCount * 100) / totalSteps : 0;

        enrollment.ProgressPercent = progressPercent;
        if (totalSteps > 0 && verifiedCount == totalSteps)
        {
            enrollment.Status = TrackEnrollmentStatus.Completed;
            enrollment.CompletedAt = now;
        }

        await db.SaveChangesAsync(ct);

        return MapToDetailDto(enrollment, track);
    }

    private static DeveloperRoadmapDetailDto MapToDetailDto(
        DeveloperTrackEnrollment enrollment,
        LearningTrack track)
    {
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
            track.Id,
            track.Name,
            track.Slug,
            track.Description,
            enrollment.Status.ToString(),
            enrollment.ProgressPercent,
            enrollment.EnrolledAt,
            enrollment.CompletedAt,
            steps);
    }
}
