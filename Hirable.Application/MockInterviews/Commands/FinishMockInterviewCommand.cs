using System.Text.Json;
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

public record FinishMockInterviewCommand(Guid SessionId) : IRequest<MockInterviewReportDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class FinishMockInterviewCommandValidator : AbstractValidator<FinishMockInterviewCommand>
{
    public FinishMockInterviewCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEmpty();
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class FinishMockInterviewCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IAiInterviewService aiInterviewService)
    : IRequestHandler<FinishMockInterviewCommand, MockInterviewReportDto>
{
    public async Task<MockInterviewReportDto> Handle(FinishMockInterviewCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
            throw new ForbiddenException("Authentication is required.");

        var session = await db.MockInterviewSessions
            .Include(s => s.DeveloperProfile)
            .Include(s => s.Messages)
            .Include(s => s.Report)
            .FirstOrDefaultAsync(s => s.Id == request.SessionId, ct);

        if (session is null)
            throw new NotFoundException("MockInterviewSession", request.SessionId);

        if (session.DeveloperProfile.UserId != currentUser.UserId.Value)
            throw new ForbiddenException("You cannot finish another developer's mock interview session.");

        if (session.Status == MockInterviewStatus.Completed && session.Report is not null)
            return MapReportDto(session.Report);

        if (session.Status == MockInterviewStatus.Evaluating)
            throw new BusinessRuleException("Evaluation is already in progress for this session.");

        if (session.Status != MockInterviewStatus.InProgress)
            throw new BusinessRuleException($"Cannot finish mock interview session in status {session.Status}.");

        // Atomically claim evaluation in DB BEFORE invoking paid external Gemini evaluation
        session.Status = MockInterviewStatus.Evaluating;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BusinessRuleException("Evaluation is already in progress for this session.");
        }

        var history = session.Messages
            .OrderBy(m => m.CreatedAt)
            .Select(m => new AiInterviewTurnInput(m.Role.ToString(), m.Content))
            .ToList();

        AiInterviewEvaluation evaluation;
        try
        {
            evaluation = await aiInterviewService.EvaluateInterviewAsync(
                session.TargetRole,
                session.DifficultyLevel,
                history,
                ct);
        }
        catch
        {
            // Revert claim on transient AI failure so the session is not stuck in Evaluating
            session.Status = MockInterviewStatus.InProgress;
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        var now = DateTimeOffset.UtcNow;
        session.Status = MockInterviewStatus.Completed;
        session.FinishedAt = now;

        var report = new MockInterviewReport
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            OverallScore = evaluation.OverallScore,
            ReadinessLevel = evaluation.ReadinessLevel,
            Summary = evaluation.Summary,
            StrengthsJson = JsonSerializer.Serialize(evaluation.Strengths),
            WeaknessesJson = JsonSerializer.Serialize(evaluation.Weaknesses),
            RecommendedStepsJson = JsonSerializer.Serialize(evaluation.RecommendedSteps),
            CreatedAt = now
        };

        db.MockInterviewReports.Add(report);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BusinessRuleException("Evaluation was already finalized for this session.");
        }

        return MapReportDto(report);
    }

    internal static MockInterviewReportDto MapReportDto(MockInterviewReport report) => new(
        report.SessionId,
        report.OverallScore,
        report.ReadinessLevel,
        report.Summary,
        DeserializeList(report.StrengthsJson),
        DeserializeList(report.WeaknessesJson),
        DeserializeList(report.RecommendedStepsJson),
        report.CreatedAt);

    private static List<string> DeserializeList(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
