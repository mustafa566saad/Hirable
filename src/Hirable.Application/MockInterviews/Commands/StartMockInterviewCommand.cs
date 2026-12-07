using FluentValidation;
using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.MockInterviews.Dtos;
using Hirable.Application.MockInterviews.Policies;
using Hirable.Core.Entities.MockInterview;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Hirable.Application.MockInterviews.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record StartMockInterviewCommand(
    int? TrackId = null,
    string? TargetRole = null,
    string DifficultyLevel = "Junior") : IRequest<MockInterviewSessionDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class StartMockInterviewCommandValidator : AbstractValidator<StartMockInterviewCommand>
{
    public StartMockInterviewCommandValidator()
    {
        RuleFor(x => x.DifficultyLevel)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.TargetRole)
            .MaximumLength(150);
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class StartMockInterviewCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IAiInterviewService aiInterviewService,
    IOptions<MockInterviewSettingsOptions> settingsOptions,
    ICacheService? cache = null)
    : IRequestHandler<StartMockInterviewCommand, MockInterviewSessionDto>
{
    public async Task<MockInterviewSessionDto> Handle(StartMockInterviewCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
            throw new ForbiddenException("Authentication is required.");

        if (!currentUser.EmailConfirmed)
            throw new ForbiddenException("Please confirm your email address before starting an AI mock interview.");

        var profile = await db.DeveloperProfiles
            .Include(p => p.Skills)
                .ThenInclude(ds => ds.Skill)
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);

        string targetRole = request.TargetRole?.Trim() ?? string.Empty;
        if (request.TrackId.HasValue)
        {
            var track = await db.LearningTracks
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.TrackId.Value && t.IsActive, ct);

            if (track is null)
                throw new NotFoundException("LearningTrack", request.TrackId.Value);

            if (string.IsNullOrWhiteSpace(targetRole))
                targetRole = track.Name;
        }

        if (string.IsNullOrWhiteSpace(targetRole))
            targetRole = "Software Developer";

        var focusSkills = profile.Skills
            .Select(s => s.Skill.Name)
            .Take(5)
            .ToList();

        var settings = settingsOptions.Value;
        var maxTurns = settings.MaxTurnsPerSession > 0 ? settings.MaxTurnsPerSession : 6;
        var now = DateTimeOffset.UtcNow;

        var startLockKey = $"mock-interview:start-lock:{profile.Id}";
        var lockAcquired = false;
        if (cache is not null)
        {
            try
            {
                lockAcquired = await cache.TrySetIfNotExistsAsync(startLockKey, "1", TimeSpan.FromSeconds(30), ct);
                if (!lockAcquired)
                    throw new BusinessRuleException("A mock interview start request is already in progress. Please retry shortly.");
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch
            {
                // Fall back to Serializable DB transaction if Redis is unavailable
            }
        }

        try
        {
            // Reserve the quota slot in SQL BEFORE invoking external Gemini API
            var session = await db.ExecuteInSerializableTransactionAsync(async innerCt =>
            {
                var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
                var nextMonthStart = monthStart.AddMonths(1);

                var sessionsThisMonth = await db.MockInterviewSessions
                    .AsNoTracking()
                    .CountAsync(s =>
                        s.DeveloperProfileId == profile.Id &&
                        s.StartedAt >= monthStart &&
                        s.StartedAt < nextMonthStart, innerCt);

                MockInterviewQuotaPolicy.EnsureWithinMonthlyQuota(sessionsThisMonth, settings.MonthlyFreeQuota, now);

                var reserved = new MockInterviewSession
                {
                    Id = Guid.NewGuid(),
                    DeveloperProfileId = profile.Id,
                    TrackId = request.TrackId,
                    TargetRole = targetRole,
                    DifficultyLevel = request.DifficultyLevel,
                    Status = MockInterviewStatus.InProgress,
                    TurnCount = 0,
                    MaxTurns = maxTurns,
                    StartedAt = now
                };

                db.MockInterviewSessions.Add(reserved);
                await db.SaveChangesAsync(innerCt);
                return reserved;
            }, ct);

            string openingQuestion;
            try
            {
                openingQuestion = await aiInterviewService.GenerateOpeningQuestionAsync(
                    targetRole,
                    request.DifficultyLevel,
                    focusSkills,
                    ct);
            }
            catch
            {
                // Release reserved slot if opening question generation fails so transient AI errors do not burn user quota
                db.MockInterviewSessions.Remove(session);
                await db.SaveChangesAsync(CancellationToken.None);
                throw;
            }

            var openingMessage = new MockInterviewMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Role = MockInterviewRole.Interviewer,
                Content = openingQuestion,
                TurnNumber = 0,
                CreatedAt = now
            };

            db.MockInterviewMessages.Add(openingMessage);
            await db.SaveChangesAsync(ct);

            return new MockInterviewSessionDto(
                session.Id,
                session.TrackId,
                session.TargetRole,
                session.DifficultyLevel,
                session.Status.ToString(),
                session.TurnCount,
                session.MaxTurns,
                session.StartedAt,
                session.FinishedAt,
                [
                    new MockInterviewMessageDto(
                        openingMessage.Id,
                        openingMessage.Role.ToString(),
                        openingMessage.Content,
                        openingMessage.TurnNumber,
                        openingMessage.CreatedAt)
                ]);
        }
        finally
        {
            if (lockAcquired && cache is not null)
            {
                try { await cache.RemoveAsync(startLockKey, ct); }
                catch { /* non-critical lock cleanup */ }
            }
        }
    }
}
