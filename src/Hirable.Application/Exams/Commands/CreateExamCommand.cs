using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Dtos;
using Hirable.Core.Entities.Exam;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record CreateExamCommand(
    int SkillId,
    string Title,
    string? Description = null,
    int DurationMinutes = 30,
    int PassingScorePercent = 70,
    int TotalQuestions = 20,
    string DifficultyLevel = "Mid") : IRequest<ExamDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class CreateExamCommandValidator : AbstractValidator<CreateExamCommand>
{
    public CreateExamCommandValidator()
    {
        RuleFor(x => x.SkillId)
            .GreaterThan(0).WithMessage("Valid skill ID is required.");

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

public sealed class CreateExamCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateExamCommand, ExamDto>
{
    public async Task<ExamDto> Handle(CreateExamCommand request, CancellationToken ct)
    {
        var skill = await db.Skills
            .FirstOrDefaultAsync(s => s.Id == request.SkillId && s.IsActive, ct);

        if (skill is null)
        {
            throw new NotFoundException("Skill", request.SkillId);
        }

        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            DurationMinutes = request.DurationMinutes,
            PassingScorePercent = request.PassingScorePercent,
            TotalQuestions = request.TotalQuestions,
            DifficultyLevel = request.DifficultyLevel.Trim(),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Exams.Add(exam);
        await db.SaveChangesAsync(ct);

        return new ExamDto(
            exam.Id,
            skill.Id,
            skill.Name,
            exam.Title,
            exam.Description,
            exam.DurationMinutes,
            exam.PassingScorePercent,
            exam.TotalQuestions,
            exam.DifficultyLevel,
            exam.IsActive,
            QuestionCount: 0);
    }
}
