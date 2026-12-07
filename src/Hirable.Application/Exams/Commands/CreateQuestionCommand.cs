using System.Text.Json;
using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Application.Exams.Dtos;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record CreateQuestionCommand(
    Guid ExamId,
    string QuestionText,
    QuestionType QuestionType,
    List<string>? Options,
    string CorrectAnswer,
    int Points = 10,
    int SortOrder = 0,
    string? Explanation = null) : IRequest<QuestionAdminDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class CreateQuestionCommandValidator : AbstractValidator<CreateQuestionCommand>
{
    public CreateQuestionCommandValidator()
    {
        RuleFor(x => x.ExamId)
            .NotEmpty().WithMessage("Valid exam ID is required.");

        RuleFor(x => x.QuestionText)
            .NotEmpty().WithMessage("Question text is required.");

        RuleFor(x => x.CorrectAnswer)
            .NotEmpty().WithMessage("Correct answer is required.");

        RuleFor(x => x.Points)
            .GreaterThan(0).WithMessage("Points must be greater than 0.");

        RuleFor(x => x.Options)
            .NotEmpty().WithMessage("MCQ questions require at least two options.")
            .Must(o => o != null && o.Count >= 2).WithMessage("At least two options are required.")
            .When(x => x.QuestionType == QuestionType.MCQ);
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class CreateQuestionCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateQuestionCommand, QuestionAdminDto>
{
    public async Task<QuestionAdminDto> Handle(CreateQuestionCommand request, CancellationToken ct)
    {
        var exam = await db.Exams
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == request.ExamId, ct);

        if (exam is null)
        {
            throw new NotFoundException("Exam", request.ExamId);
        }

        var maxSortOrder = exam.Questions.Count != 0 ? exam.Questions.Max(q => q.SortOrder) : 0;
        var sortOrder = request.SortOrder > 0 ? request.SortOrder : maxSortOrder + 1;

        var optionsJson = request.Options is not null && request.Options.Count != 0
            ? JsonSerializer.Serialize(request.Options)
            : null;

        var questionId = Guid.NewGuid();
        var question = new ExamQuestion
        {
            Id = questionId,
            ExamId = exam.Id,
            QuestionText = request.QuestionText.Trim(),
            QuestionType = request.QuestionType,
            OptionsJson = optionsJson,
            // Salt the hash with the question ID to prevent rainbow-table attacks on common answers
            CorrectAnswerHash = AnswerHasher.Hash(request.CorrectAnswer, questionId),
            Points = request.Points,
            SortOrder = sortOrder,
            Explanation = request.Explanation?.Trim(),
            IsActive = true
        };

        db.ExamQuestions.Add(question);
        await db.SaveChangesAsync(ct);

        return new QuestionAdminDto(
            question.Id,
            question.ExamId,
            question.QuestionText,
            question.QuestionType.ToString(),
            request.Options,
            question.Points,
            question.SortOrder,
            question.Explanation,
            question.IsActive);
    }
}
