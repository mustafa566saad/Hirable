using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Application.Exams.Dtos;
using Hirable.Application.Exams.Policies;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record SubmitAnswerCommand(
    Guid ExamSessionId,
    Guid QuestionId,
    string SubmittedAnswer) : IRequest<SubmitAnswerResponseDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class SubmitAnswerCommandValidator : AbstractValidator<SubmitAnswerCommand>
{
    public SubmitAnswerCommandValidator()
    {
        RuleFor(x => x.ExamSessionId)
            .NotEmpty().WithMessage("Valid exam session ID is required.");

        RuleFor(x => x.QuestionId)
            .NotEmpty().WithMessage("Valid question ID is required.");

        RuleFor(x => x.SubmittedAnswer)
            .NotEmpty().WithMessage("Submitted answer cannot be empty.")
            .MaximumLength(10_000).WithMessage("Submitted answer cannot exceed 10,000 characters.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class SubmitAnswerCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<SubmitAnswerCommand, SubmitAnswerResponseDto>
{
    public async Task<SubmitAnswerResponseDto> Handle(SubmitAnswerCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var session = await db.ExamSessions
            .Include(s => s.Exam)
                .ThenInclude(e => e.Skill)
            .Include(s => s.DeveloperProfile)
            .Include(s => s.Answers)
            .FirstOrDefaultAsync(s => s.Id == request.ExamSessionId, ct);

        if (session is null)
        {
            throw new NotFoundException("ExamSession", request.ExamSessionId);
        }

        if (session.DeveloperProfile.UserId != currentUser.UserId.Value)
        {
            throw new ForbiddenException("You cannot submit answers for another developer's exam session.");
        }

        if (!session.Exam.IsActive || !session.Exam.Skill.IsActive)
        {
            throw new BusinessRuleException("This exam or its associated skill is no longer active.");
        }

        if (session.Status != ExamSessionStatus.Started && session.Status != ExamSessionStatus.InProgress)
        {
            throw new BusinessRuleException($"Exam session is closed ({session.Status}). Answers cannot be submitted.");
        }

        var now = DateTimeOffset.UtcNow;
        var expiresAt = session.StartedAt.AddMinutes(session.Exam.DurationMinutes);
        if (now > expiresAt)
        {
            session.Status = ExamSessionStatus.Expired;
            session.FinishedAt = expiresAt;
            await db.SaveChangesAsync(ct);
            throw new BusinessRuleException("The exam time limit has expired.");
        }

        var assignedIds = SessionQuestionHelper.ParseAssignedQuestionIds(session.AssignedQuestionIdsJson);
        if (assignedIds is not null && !assignedIds.Contains(request.QuestionId))
        {
            throw new BusinessRuleException("Question is not part of this exam session.");
        }

        var question = await db.ExamQuestions
            .FirstOrDefaultAsync(q => q.Id == request.QuestionId && q.ExamId == session.ExamId && q.IsActive, ct);

        if (question is null)
        {
            throw new NotFoundException("ExamQuestion", request.QuestionId);
        }

        var isCorrect = AnswerHasher.Verify(request.SubmittedAnswer, question.CorrectAnswerHash, question.Id);
        var pointsAwarded = isCorrect ? question.Points : 0;

        var existingAnswer = session.Answers.FirstOrDefault(a => a.QuestionId == question.Id);

        if (existingAnswer is not null)
        {
            existingAnswer.SubmittedAnswer = request.SubmittedAnswer.Trim();
            existingAnswer.IsCorrect = isCorrect;
            existingAnswer.PointsAwarded = pointsAwarded;
            existingAnswer.AnsweredAt = now;
        }
        else
        {
            existingAnswer = new ExamAnswer
            {
                Id = Guid.NewGuid(),
                ExamSessionId = session.Id,
                QuestionId = question.Id,
                SubmittedAnswer = request.SubmittedAnswer.Trim(),
                IsCorrect = isCorrect,
                PointsAwarded = pointsAwarded,
                AnsweredAt = now
            };
            db.ExamAnswers.Add(existingAnswer);
        }

        await db.SaveChangesAsync(ct);

        return new SubmitAnswerResponseDto(existingAnswer.Id, question.Id, IsRecorded: true);
    }
}
