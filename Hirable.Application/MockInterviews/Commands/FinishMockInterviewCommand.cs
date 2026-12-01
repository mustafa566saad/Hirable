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

        var history = session.Messages
            .OrderBy(m => m.CreatedAt)
            .Select(m => new AiInterviewTurnInput(m.Role.ToString(), m.Content))
            .ToList();

        var evaluation = await aiInterviewService.EvaluateInterviewAsync(
            session.TargetRole,
            session.DifficultyLevel,
            history,
            ct);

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
        await db.SaveChangesAsync(ct);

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
