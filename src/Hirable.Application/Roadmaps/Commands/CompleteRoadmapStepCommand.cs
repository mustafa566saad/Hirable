using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Roadmaps.Dtos;
using Hirable.Application.Tracks.Dtos;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Roadmaps.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record CompleteRoadmapStepCommand(
    Guid EnrollmentId,
    int TrackSkillId,
    int ScorePercent,
    Guid? ExamSessionId = null) : IRequest<DeveloperRoadmapDetailDto>;

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class CompleteRoadmapStepCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<CompleteRoadmapStepCommand, DeveloperRoadmapDetailDto>
{
    public async Task<DeveloperRoadmapDetailDto> Handle(CompleteRoadmapStepCommand request, CancellationToken ct)
    {
        var enrollment = await db.DeveloperTrackEnrollments
            .Include(e => e.Track)
            .Include(e => e.DeveloperProfile)
                .ThenInclude(dp => dp.Skills)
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
            .FirstOrDefaultAsync(e => e.Id == request.EnrollmentId, ct);

        if (enrollment is null)
        {
            throw new NotFoundException("DeveloperTrackEnrollment", request.EnrollmentId);
        }

        // Verify ownership if caller is a developer
        if (currentUser.UserId.HasValue &&
            enrollment.DeveloperProfile.UserId != currentUser.UserId.Value &&
            !currentUser.IsInRole("Admin"))
        {
            throw new ForbiddenException("You can only update your own roadmap enrollment.");
        }

        var step = enrollment.RoadmapSteps
            .FirstOrDefault(rs => rs.TrackSkillId == request.TrackSkillId);

        if (step is null)
        {
            throw new NotFoundException("RoadmapStep", request.TrackSkillId);
        }

        var now = DateTimeOffset.UtcNow;

        // 1. Mark this step as Verified
        step.Status = RoadmapStepStatus.Verified;
        step.ScorePercent = request.ScorePercent;
        step.ExamSessionId = request.ExamSessionId;
        step.CompletedAt = now;

        // 2. Also ensure DeveloperSkill entity reflects verified status
        var skillId = step.TrackSkill.SkillId;
        var devSkill = enrollment.DeveloperProfile.Skills
            .FirstOrDefault(ds => ds.SkillId == skillId);

        if (devSkill is null)
        {
            devSkill = new DeveloperSkill
            {
                DeveloperProfileId = enrollment.DeveloperProfileId,
                SkillId = skillId,
                VerificationStatus = VerificationStatus.Passed,
                BestScore = request.ScorePercent,
                VerifiedByExamSessionId = request.ExamSessionId,
                VerifiedAt = now
            };
            db.DeveloperSkills.Add(devSkill);
        }
        else
        {
            devSkill.VerificationStatus = VerificationStatus.Passed;
            if (request.ScorePercent > devSkill.BestScore)
            {
                devSkill.BestScore = request.ScorePercent;
            }
            devSkill.VerifiedByExamSessionId = request.ExamSessionId ?? devSkill.VerifiedByExamSessionId;
            devSkill.VerifiedAt = now;
        }

        // 3. Unlock next sequential step(s) in this enrollment
        var orderedSteps = enrollment.RoadmapSteps
            .OrderBy(rs => rs.TrackSkill.StageOrder)
            .ToList();

        var currentOrder = step.TrackSkill.StageOrder;
        var nextLockedStep = orderedSteps
            .FirstOrDefault(rs => rs.TrackSkill.StageOrder > currentOrder && rs.Status == RoadmapStepStatus.Locked);

        if (nextLockedStep is not null)
        {
            nextLockedStep.Status = RoadmapStepStatus.Available;
            nextLockedStep.UnlockedAt = now;
        }

        // 4. Recalculate progress
        var totalCount = orderedSteps.Count;
        var verifiedCount = orderedSteps.Count(rs => rs.Status == RoadmapStepStatus.Verified);
        var progressPercent = totalCount > 0 ? (verifiedCount * 100) / totalCount : 0;

        enrollment.ProgressPercent = progressPercent;

        if (totalCount > 0 && verifiedCount == totalCount)
        {
            enrollment.Status = TrackEnrollmentStatus.Completed;
            enrollment.CompletedAt = now;
        }

        await db.SaveChangesAsync(ct);

        // Map to detail DTO
        var mappedSteps = orderedSteps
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
            mappedSteps);
    }
}
