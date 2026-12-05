using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Dtos;
using Hirable.Application.Exams.Policies;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Queries;

public record GetSessionResultQuery(Guid SessionId) : IRequest<ExamResultDto>;

public sealed class GetSessionResultQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetSessionResultQuery, ExamResultDto>
{
    public async Task<ExamResultDto> Handle(GetSessionResultQuery request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var session = await db.ExamSessions
            .AsNoTracking()
            .Include(s => s.Exam)
                .ThenInclude(e => e.Skill)
            .Include(s => s.DeveloperProfile)
            .Include(s => s.Answers)
                .ThenInclude(a => a.Question)
            .FirstOrDefaultAsync(s => s.Id == request.SessionId, ct);

        if (session is null)
        {
            throw new NotFoundException("ExamSession", request.SessionId);
        }

        if (session.DeveloperProfile.UserId != currentUser.UserId.Value && !currentUser.IsInRole("Admin"))
        {
            throw new ForbiddenException("You cannot view results for another developer's exam session.");
        }

        if (session.Status != ExamSessionStatus.Completed)
        {
            throw new BusinessRuleException(
                $"Exam results are not available while session status is {session.Status}.");
        }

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
            session.FinishedAt ?? session.StartedAt,
            session.Answers.Count,
            correctCount,
            questions,
            feedback);
    }
}
