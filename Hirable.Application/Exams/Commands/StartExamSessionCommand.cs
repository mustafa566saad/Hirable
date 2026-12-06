using System.Text.Json;
using FluentValidation;
using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Dtos;
using Hirable.Application.Exams.Policies;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Hirable.Application.Exams.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record StartExamSessionCommand(Guid ExamId) : IRequest<ExamSessionInitDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class StartExamSessionCommandValidator : AbstractValidator<StartExamSessionCommand>
{
    public StartExamSessionCommandValidator()
    {
        RuleFor(x => x.ExamId)
            .NotEmpty().WithMessage("Valid exam ID is required.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class StartExamSessionCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    ICacheService cache,
    IOptions<ExamSettingsOptions> examSettings)
    : IRequestHandler<StartExamSessionCommand, ExamSessionInitDto>
{
    public async Task<ExamSessionInitDto> Handle(StartExamSessionCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        if (!currentUser.EmailConfirmed)
        {
            throw new ForbiddenException("Please confirm your email address before taking a verification exam.");
        }

        var profile = await db.DeveloperProfiles
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        var exam = await db.Exams
            .Include(e => e.Skill)
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == request.ExamId && e.IsActive && e.Skill.IsActive, ct);

        if (exam is null)
        {
            throw new NotFoundException("Exam", request.ExamId);
        }

        var activeQuestions = exam.Questions.Where(q => q.IsActive).ToList();
        if (activeQuestions.Count == 0)
        {
            throw new BusinessRuleException("This exam currently does not have any active questions.");
        }

        // Acquire short-lived per-developer/exam lock to prevent concurrent start/cooldown TOCTOU races
        var startLockKey = $"exam:start-lock:{profile.Id}:{exam.Id}";
        var lockAcquired = false;
        try
        {
            lockAcquired = await cache.TrySetIfNotExistsAsync(
                startLockKey,
                "1",
                TimeSpan.FromSeconds(15),
                ct);

            if (!lockAcquired)
            {
                throw new BusinessRuleException("An exam start request is already being processed. Please retry shortly.");
            }
        }
        catch (BusinessRuleException)
        {
            throw;
        }
        catch
        {
            // Fall back to DB Serializable transaction + filtered unique index if Redis is unavailable
        }

        try
        {
            return await db.ExecuteInSerializableTransactionAsync(async innerCt =>
            {
                var now = DateTimeOffset.UtcNow;

                // Transition any timed-out active sessions to Expired so filtered unique active index remains satisfied
                var staleSessions = await db.ExamSessions
                    .Where(s =>
                        s.DeveloperProfileId == profile.Id &&
                        s.ExamId == exam.Id &&
                        (s.Status == ExamSessionStatus.Started || s.Status == ExamSessionStatus.InProgress) &&
                        s.StartedAt.AddMinutes(exam.DurationMinutes) <= now)
                    .ToListAsync(innerCt);

                foreach (var stale in staleSessions)
                {
                    stale.Status = ExamSessionStatus.Expired;
                    stale.FinishedAt = stale.StartedAt.AddMinutes(exam.DurationMinutes);
                }

                // Check for an ongoing non-expired active session
                var ongoingSession = await db.ExamSessions
                    .FirstOrDefaultAsync(s =>
                        s.DeveloperProfileId == profile.Id &&
                        s.ExamId == exam.Id &&
                        (s.Status == ExamSessionStatus.Started || s.Status == ExamSessionStatus.InProgress) &&
                        s.StartedAt.AddMinutes(exam.DurationMinutes) > now, innerCt);

                if (ongoingSession is not null)
                {
                    var resumeQuestions = ResolveAssignedQuestions(ongoingSession, exam, activeQuestions);
                    if (staleSessions.Count > 0)
                        await db.SaveChangesAsync(innerCt);

                    return MapToInitDto(ongoingSession, exam, resumeQuestions);
                }

                // Enforce attempt limit & rolling cooldown
                var settings = examSettings.Value;
                var windowHours = settings.CooldownHours > 0 ? settings.CooldownHours : 24;
                var windowStart = now.AddHours(-windowHours);

                var recentAttempts = await db.ExamSessions
                    .AsNoTracking()
                    .Where(s =>
                        s.DeveloperProfileId == profile.Id &&
                        s.ExamId == exam.Id &&
                        s.StartedAt >= windowStart)
                    .Select(s => s.StartedAt)
                    .ToListAsync(innerCt);

                ExamAttemptPolicy.EnsureCanStart(recentAttempts, settings, now);

                // Select and persist assigned questions before committing so resume/submit/finish share one snapshot
                var selectedQuestions = activeQuestions
                    .OrderBy(_ => Guid.NewGuid())
                    .Take(exam.TotalQuestions > 0 ? exam.TotalQuestions : activeQuestions.Count)
                    .ToList();

                var session = new ExamSession
                {
                    Id = Guid.NewGuid(),
                    DeveloperProfileId = profile.Id,
                    ExamId = exam.Id,
                    Status = ExamSessionStatus.InProgress,
                    StartedAt = now,
                    AssignedQuestionIdsJson = SessionQuestionHelper.SerializeQuestionIds(selectedQuestions.Select(q => q.Id))
                };

                db.ExamSessions.Add(session);
                await db.SaveChangesAsync(innerCt);

                return MapToInitDto(session, exam, selectedQuestions);
            }, ct);
        }
        finally
        {
            if (lockAcquired)
            {
                try { await cache.RemoveAsync(startLockKey, ct); }
                catch { /* non-critical lock cleanup */ }
            }
        }
    }

    private static List<ExamQuestion> ResolveAssignedQuestions(
        ExamSession session,
        Exam exam,
        List<ExamQuestion> activeQuestions)
    {
        var assignedIds = SessionQuestionHelper.ParseAssignedQuestionIds(session.AssignedQuestionIdsJson);
        if (assignedIds is null)
        {
            return activeQuestions
                .Take(exam.TotalQuestions > 0 ? exam.TotalQuestions : activeQuestions.Count)
                .ToList();
        }

        var byId = activeQuestions.ToDictionary(q => q.Id);
        var resolved = new List<ExamQuestion>(assignedIds.Count);
        foreach (var id in assignedIds)
        {
            if (byId.TryGetValue(id, out var q))
                resolved.Add(q);
        }

        return resolved;
    }

    private static ExamSessionInitDto MapToInitDto(
        ExamSession session,
        Exam exam,
        List<ExamQuestion> questions)
    {
        var expiresAt = session.StartedAt.AddMinutes(exam.DurationMinutes);

        var studentQuestions = questions
            .Select((q, index) =>
            {
                List<string>? options = null;
                if (!string.IsNullOrEmpty(q.OptionsJson))
                {
                    try { options = JsonSerializer.Deserialize<List<string>>(q.OptionsJson); }
                    catch { /* fallback */ }
                }

                return new QuestionStudentDto(
                    q.Id,
                    q.QuestionText,
                    q.QuestionType.ToString(),
                    options,
                    q.Points,
                    index + 1);
            })
            .ToList();

        return new ExamSessionInitDto(
            session.Id,
            exam.Id,
            exam.Title,
            exam.Skill.Name,
            exam.DurationMinutes,
            session.StartedAt,
            expiresAt,
            studentQuestions);
    }
}
