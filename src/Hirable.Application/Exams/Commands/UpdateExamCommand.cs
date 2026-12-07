using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Dtos;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record UpdateExamCommand(
    Guid Id,
    string Title,
    string? Description = null,
    int DurationMinutes = 30,
    int PassingScorePercent = 70,
    int TotalQuestions = 20,
    string DifficultyLevel = "Mid",
    bool IsActive = true) : IRequest<ExamDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class UpdateExamCommandValidator : AbstractValidator<UpdateExamCommand>
{
    public UpdateExamCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Valid exam ID is required.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Exam title is required.")
            .MaximumLength(200).WithMessage("Title cannot exceed 200 characters.");

        RuleFor(x => x.DurationMinutes)
            .InclusiveBetween(5, 180).WithMessage("Duration must be between 5 and 180 minutes.");

        RuleFor(x => x.PassingScorePercent)
            .InclusiveBetween(1, 100).WithMessage("Passing score percent must be between 1 and 100.");

        RuleFor(x => x.TotalQuestions)
            .InclusiveBetween(1, 100).WithMessage("Total questions must be between 1 and 100.");

        RuleFor(x => x.DifficultyLevel)
            .NotEmpty().WithMessage("Difficulty level is required.")
            .MaximumLength(50).WithMessage("Difficulty level cannot exceed 50 characters.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class UpdateExamCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateExamCommand, ExamDto>
{
    public async Task<ExamDto> Handle(UpdateExamCommand request, CancellationToken ct)
    {
        var exam = await db.Exams
            .Include(e => e.Skill)
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == request.Id, ct);

        if (exam is null)
        {
            throw new NotFoundException("Exam", request.Id);
        }

        if (request.IsActive && !exam.Skill.IsActive)
        {
            throw new BusinessRuleException("Cannot activate an exam whose associated skill is inactive.");
        }

        exam.Title = request.Title.Trim();
        exam.Description = request.Description?.Trim();
        exam.DurationMinutes = request.DurationMinutes;
        exam.PassingScorePercent = request.PassingScorePercent;
        exam.TotalQuestions = request.TotalQuestions;
        exam.DifficultyLevel = request.DifficultyLevel.Trim();
        exam.IsActive = request.IsActive;

        if (!request.IsActive)
        {
            var now = DateTimeOffset.UtcNow;
            var activeSessions = await db.ExamSessions
                .Where(s =>
                    s.ExamId == exam.Id &&
                    (s.Status == ExamSessionStatus.Started || s.Status == ExamSessionStatus.InProgress))
                .ToListAsync(ct);

            foreach (var session in activeSessions)
            {
                session.Status = ExamSessionStatus.Terminated;
                session.FinishedAt = now;
                session.TerminationReason = "Exam deactivated by administrator.";
            }
        }

        await db.SaveChangesAsync(ct);

        return new ExamDto(
            exam.Id,
            exam.SkillId,
            exam.Skill.Name,
            exam.Title,
            exam.Description,
            exam.DurationMinutes,
            exam.PassingScorePercent,
            exam.TotalQuestions,
            exam.DifficultyLevel,
            exam.IsActive,
            exam.Questions.Count(q => q.IsActive));
    }
}
