using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Dtos;
using Hirable.Application.Exams.Policies;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Entities.System;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record FinishExamSessionCommand(Guid ExamSessionId) : IRequest<ExamResultDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class FinishExamSessionCommandValidator : AbstractValidator<FinishExamSessionCommand>
{
    public FinishExamSessionCommandValidator()
    {
        RuleFor(x => x.ExamSessionId)
            .NotEmpty().WithMessage("Valid exam session ID is required.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class FinishExamSessionCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    ICacheService cache)
    : IRequestHandler<FinishExamSessionCommand, ExamResultDto>
{
    public async Task<ExamResultDto> Handle(FinishExamSessionCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var session = await db.ExamSessions
            .Include(s => s.Exam)
                .ThenInclude(e => e.Skill)
            .Include(s => s.Exam)
                .ThenInclude(e => e.Questions)
            .Include(s => s.DeveloperProfile)
                .ThenInclude(dp => dp.Skills)
            .Include(s => s.Answers)
                .ThenInclude(a => a.Question)
            .FirstOrDefaultAsync(s => s.Id == request.ExamSessionId, ct);

        if (session is null)
        {
            throw new NotFoundException("ExamSession", request.ExamSessionId);
        }

        if (session.DeveloperProfile.UserId != currentUser.UserId.Value)
        {
            throw new ForbiddenException("You cannot finish another developer's exam session.");
        }

        var now = DateTimeOffset.UtcNow;

        if (session.Status == ExamSessionStatus.Completed)
        {
            return MapToResultDto(session);
        }

        if (session.Status == ExamSessionStatus.Terminated)
        {
            throw new BusinessRuleException("This exam session was terminated and cannot be completed or graded.");
        }

        if (session.Status == ExamSessionStatus.Expired)
        {
            throw new BusinessRuleException("This exam session has expired and cannot be graded.");
        }

        var expiresAt = session.StartedAt.AddMinutes(session.Exam.DurationMinutes);
        if (now > expiresAt)
        {
            session.Status = ExamSessionStatus.Expired;
            session.FinishedAt = expiresAt;
            await db.SaveChangesAsync(ct);
            throw new BusinessRuleException("The exam time limit has expired.");
        }

        if (!session.Exam.IsActive || !session.Exam.Skill.IsActive)
        {
            throw new BusinessRuleException("This exam or its associated skill is no longer active.");
        }

        // Only Started / InProgress sessions within time limit proceed to grading
        var exam = session.Exam;
        var answeredQuestions = session.Answers.ToList();

        // Total points must cover ALL questions assigned to this session (not only answered ones)
        var assignedIds = SessionQuestionHelper.ParseAssignedQuestionIds(session.AssignedQuestionIdsJson)?.ToHashSet();
        var totalPossiblePoints = assignedIds is { Count: > 0 }
            ? exam.Questions
                .Where(q => q.IsActive && assignedIds.Contains(q.Id))
                .Sum(q => q.Points)
            : exam.Questions
                .Where(q => q.IsActive)
                .Take(exam.TotalQuestions > 0 ? exam.TotalQuestions : exam.Questions.Count(q => q.IsActive))
                .Sum(q => q.Points);

        var pointsEarned = answeredQuestions
            .Where(a => a.Question.IsActive && (assignedIds is null || assignedIds.Contains(a.QuestionId)))
            .Sum(a => a.PointsAwarded);
        var scorePercent = totalPossiblePoints > 0
            ? (int)Math.Round((decimal)pointsEarned * 100 / totalPossiblePoints, MidpointRounding.AwayFromZero)
            : 0;
        var passed = scorePercent >= exam.PassingScorePercent;

        session.Status = ExamSessionStatus.Completed;
        session.FinishedAt = now;
        session.ScorePercent = scorePercent;
        session.Passed = passed;

        // Update DeveloperSkill verification
        var devSkill = session.DeveloperProfile.Skills
            .FirstOrDefault(ds => ds.SkillId == exam.SkillId);

        if (devSkill is null)
        {
            devSkill = new DeveloperSkill
            {
                DeveloperProfileId = session.DeveloperProfileId,
                SkillId = exam.SkillId,
                VerificationStatus = passed ? VerificationStatus.Passed : VerificationStatus.Failed,
                BestScore = scorePercent,
                VerifiedByExamSessionId = passed ? session.Id : null,
                VerifiedAt = passed ? now : null
            };
            db.DeveloperSkills.Add(devSkill);
        }
        else
        {
            if (passed)
            {
                devSkill.VerificationStatus = VerificationStatus.Passed;
                devSkill.VerifiedByExamSessionId = session.Id;
                devSkill.VerifiedAt = now;
            }
            else if (devSkill.VerificationStatus != VerificationStatus.Passed)
            {
                devSkill.VerificationStatus = VerificationStatus.Failed;
            }

            if (scorePercent > devSkill.BestScore)
            {
                devSkill.BestScore = scorePercent;
            }
        }

        // If passed, also unlock any matching roadmap steps for active enrollments
        if (passed)
        {
            var matchingSteps = await db.RoadmapSteps
                .Include(rs => rs.Enrollment)
                    .ThenInclude(e => e.RoadmapSteps)
                        .ThenInclude(s => s.TrackSkill)
                .Include(rs => rs.TrackSkill)
                .Where(rs =>
                    rs.Enrollment.DeveloperProfileId == session.DeveloperProfileId &&
                    rs.TrackSkill.SkillId == exam.SkillId &&
                    rs.Status != RoadmapStepStatus.Verified)
                .ToListAsync(ct);

            foreach (var step in matchingSteps)
            {
                step.Status = RoadmapStepStatus.Verified;
                step.ScorePercent = scorePercent;
                step.ExamSessionId = session.Id;
                step.CompletedAt = now;

                var enrollment = step.Enrollment;
                var orderedSteps = enrollment.RoadmapSteps.OrderBy(s => s.TrackSkill.StageOrder).ToList();
                var nextLocked = orderedSteps
                    .FirstOrDefault(s => s.TrackSkill.StageOrder > step.TrackSkill.StageOrder && s.Status == RoadmapStepStatus.Locked);

                if (nextLocked is not null)
                {
                    nextLocked.Status = RoadmapStepStatus.Available;
                    nextLocked.UnlockedAt = now;
                }

                var total = orderedSteps.Count;
                var verified = orderedSteps.Count(s => s.Status == RoadmapStepStatus.Verified);
                enrollment.ProgressPercent = total > 0 ? (verified * 100) / total : 0;
                if (total > 0 && verified == total)
                {
                    enrollment.Status = TrackEnrollmentStatus.Completed;
                    enrollment.CompletedAt = now;
                }
            }
        }

        // Create in-app notification
        db.Notifications.Add(new Notification
        {
            UserId = session.DeveloperProfile.UserId,
            Type = NotificationType.ExamResult,
            Title = $"Exam Result: {exam.Title}",
            Body = $"You scored {scorePercent}%. {(passed ? "Congratulations! Your skill is verified." : "Keep practicing and try again!")}",
            ActionUrl = $"/exams/results/{session.Id}",
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);

        // Clean up Redis lock
        try
        {
            await cache.RemoveAsync($"exam:lock:{session.DeveloperProfileId}:{exam.Id}");
        }
        catch { /* non-critical */ }

        return MapToResultDto(session);
    }

    private static ExamResultDto MapToResultDto(ExamSession session)
    {
        var questions = session.Answers
            .Select(a => new QuestionResultDto(
                a.QuestionId,
                a.Question.QuestionText,
                a.SubmittedAnswer,
                a.IsCorrect,
                a.PointsAwarded,
                a.Question.Points,
                a.Question.Explanation))
            .ToList();

        var correctCount = session.Answers.Count(a => a.IsCorrect);
        var scorePercent = session.ScorePercent ?? 0;
        var feedback = ExamFeedbackCalculator.Build(
            session.Exam.Skill.Name,
            scorePercent,
            session.Exam.PassingScorePercent,
            questions);

        return new ExamResultDto(
            session.Id,
            session.ExamId,
            session.Exam.Title,
            session.Exam.Skill.Name,
            scorePercent,
            session.Passed ?? false,
            session.Exam.PassingScorePercent,
            session.StartedAt,
            session.FinishedAt ?? DateTimeOffset.UtcNow,
            session.Answers.Count,
            correctCount,
            questions,
            feedback);
    }
}
