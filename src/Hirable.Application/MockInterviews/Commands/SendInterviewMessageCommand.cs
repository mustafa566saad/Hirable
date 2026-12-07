using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.MockInterviews.Dtos;
using Hirable.Core.Entities.MockInterview;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.MockInterviews.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record SendInterviewMessageCommand(Guid SessionId, string Message) : IRequest<MockInterviewTurnResponseDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class SendInterviewMessageCommandValidator : AbstractValidator<SendInterviewMessageCommand>
{
    public SendInterviewMessageCommandValidator()
    {
        RuleFor(x => x.SessionId)
            .NotEmpty();

        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("Answer message cannot be empty.")
            .MaximumLength(4000);
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class SendInterviewMessageCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IAiInterviewService aiInterviewService,
    ICacheService? cache = null)
    : IRequestHandler<SendInterviewMessageCommand, MockInterviewTurnResponseDto>
{
    public async Task<MockInterviewTurnResponseDto> Handle(SendInterviewMessageCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
            throw new ForbiddenException("Authentication is required.");

        var turnLockKey = $"mock-interview:turn-lock:{request.SessionId}";
        var lockAcquired = false;
        if (cache is not null)
        {
            try
            {
                lockAcquired = await cache.TrySetIfNotExistsAsync(turnLockKey, "1", TimeSpan.FromSeconds(30), ct);
                if (!lockAcquired)
                    throw new BusinessRuleException("Another message is currently being processed for this session. Please retry.");
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch
            {
                // Fall back to optimistic concurrency + unique index if Redis is unavailable
            }
        }

        try
        {
            var session = await db.MockInterviewSessions
                .Include(s => s.DeveloperProfile)
                .Include(s => s.Messages)
                .FirstOrDefaultAsync(s => s.Id == request.SessionId, ct);

            if (session is null)
                throw new NotFoundException("MockInterviewSession", request.SessionId);

            if (session.DeveloperProfile.UserId != currentUser.UserId.Value)
                throw new ForbiddenException("You cannot access another developer's mock interview session.");

            if (session.Status != MockInterviewStatus.InProgress)
                throw new BusinessRuleException("This mock interview session has already ended.");

            if (session.TurnCount >= session.MaxTurns)
                throw new BusinessRuleException($"Maximum turns ({session.MaxTurns}) reached. Finish the interview to get your evaluation report.");

            var now = DateTimeOffset.UtcNow;
            var nextTurn = session.TurnCount + 1;

            var candidateMessage = new MockInterviewMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Role = MockInterviewRole.Candidate,
                Content = request.Message.Trim(),
                TurnNumber = nextTurn,
                CreatedAt = now
            };

            session.TurnCount = nextTurn;
            db.MockInterviewMessages.Add(candidateMessage);

            // Persist TurnCount increment + Candidate message BEFORE external Gemini call (optimistic concurrency + unique index)
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                throw new BusinessRuleException("Concurrent turn update detected for this session. Please retry.");
            }

            MockInterviewMessage? interviewerMessage = null;
            var canContinue = session.TurnCount < session.MaxTurns;

            if (canContinue)
            {
                var history = session.Messages
                    .Append(candidateMessage)
                    .OrderBy(m => m.CreatedAt)
                    .Select(m => new AiInterviewTurnInput(m.Role.ToString(), m.Content))
                    .ToList();

                var followUpText = await aiInterviewService.GenerateFollowUpAsync(
                    session.TargetRole,
                    session.DifficultyLevel,
                    history,
                    ct);

                interviewerMessage = new MockInterviewMessage
                {
                    Id = Guid.NewGuid(),
                    SessionId = session.Id,
                    Role = MockInterviewRole.Interviewer,
                    Content = followUpText,
                    TurnNumber = nextTurn,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                db.MockInterviewMessages.Add(interviewerMessage);
                await db.SaveChangesAsync(ct);
            }

            return new MockInterviewTurnResponseDto(
                session.Id,
                session.TurnCount,
                session.MaxTurns,
                canContinue,
                new MockInterviewMessageDto(
                    candidateMessage.Id,
                    candidateMessage.Role.ToString(),
                    candidateMessage.Content,
                    candidateMessage.TurnNumber,
                    candidateMessage.CreatedAt),
                interviewerMessage is null
                    ? null
                    : new MockInterviewMessageDto(
                        interviewerMessage.Id,
                        interviewerMessage.Role.ToString(),
                        interviewerMessage.Content,
                        interviewerMessage.TurnNumber,
                        interviewerMessage.CreatedAt));
        }
        finally
        {
            if (lockAcquired && cache is not null)
            {
                try { await cache.RemoveAsync(turnLockKey, ct); }
                catch { /* non-critical lock cleanup */ }
            }
        }
    }
}
