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

        var profile = await db.DeveloperProfiles
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        var exam = await db.Exams
            .Include(e => e.Skill)
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == request.ExamId && e.IsActive, ct);

        if (exam is null)
        {
            throw new NotFoundException("Exam", request.ExamId);
        }

        var activeQuestions = exam.Questions.Where(q => q.IsActive).ToList();
        if (activeQuestions.Count == 0)
        {
            throw new BusinessRuleException("This exam currently does not have any active questions.");
        }

        var now = DateTimeOffset.UtcNow;

        // Check for an ongoing active session
        var ongoingSession = await db.ExamSessions
            .Include(s => s.Exam)
                .ThenInclude(e => e.Skill)
            .Include(s => s.Exam)
                .ThenInclude(e => e.Questions)
            .FirstOrDefaultAsync(s =>
                s.DeveloperProfileId == profile.Id &&
                s.ExamId == exam.Id &&
                (s.Status == ExamSessionStatus.Started || s.Status == ExamSessionStatus.InProgress) &&
                s.StartedAt.AddMinutes(exam.DurationMinutes) > now, ct);

        if (ongoingSession is not null)
        {
            return MapToInitDto(ongoingSession, ongoingSession.Exam, activeQuestions);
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
            .ToListAsync(ct);

        ExamAttemptPolicy.EnsureCanStart(recentAttempts, settings, now);

        // Create new session
        var session = new ExamSession
        {
            Id = Guid.NewGuid(),
            DeveloperProfileId = profile.Id,
            ExamId = exam.Id,
            Status = ExamSessionStatus.InProgress,
            StartedAt = now
        };

        db.ExamSessions.Add(session);
        await db.SaveChangesAsync(ct);

        // Optional Redis session lock
        try
        {
            var lockKey = $"exam:lock:{profile.Id}:{exam.Id}";
            await cache.SetAsync(lockKey, session.Id.ToString(), TimeSpan.FromMinutes(exam.DurationMinutes + 5));
        }
        catch { /* Redis failure should not block exam start */ }

        // Select questions (randomized if more than TotalQuestions)
        var selectedQuestions = activeQuestions
            .OrderBy(_ => Guid.NewGuid())
            .Take(exam.TotalQuestions > 0 ? exam.TotalQuestions : activeQuestions.Count)
            .ToList();

        return MapToInitDto(session, exam, selectedQuestions);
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
