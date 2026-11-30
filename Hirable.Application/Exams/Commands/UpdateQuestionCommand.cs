using System.Text.Json;
using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Application.Exams.Dtos;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record UpdateQuestionCommand(
    Guid Id,
    string QuestionText,
    QuestionType QuestionType,
    List<string>? Options,
    string? CorrectAnswer = null,
    int Points = 10,
    int SortOrder = 0,
    string? Explanation = null,
    bool IsActive = true) : IRequest<QuestionAdminDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class UpdateQuestionCommandValidator : AbstractValidator<UpdateQuestionCommand>
{
    public UpdateQuestionCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Valid question ID is required.");

        RuleFor(x => x.QuestionText)
            .NotEmpty().WithMessage("Question text is required.");

        RuleFor(x => x.Points)
            .GreaterThan(0).WithMessage("Points must be greater than 0.");

        RuleFor(x => x.Options)
            .NotEmpty().WithMessage("MCQ questions require at least two options.")
            .Must(o => o != null && o.Count >= 2).WithMessage("At least two options are required.")
            .When(x => x.QuestionType == QuestionType.MCQ);
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class UpdateQuestionCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateQuestionCommand, QuestionAdminDto>
{
    public async Task<QuestionAdminDto> Handle(UpdateQuestionCommand request, CancellationToken ct)
    {
        var question = await db.ExamQuestions
            .FirstOrDefaultAsync(q => q.Id == request.Id, ct);

        if (question is null)
        {
            throw new NotFoundException("ExamQuestion", request.Id);
        }

        question.QuestionText = request.QuestionText.Trim();
        question.QuestionType = request.QuestionType;

        if (request.Options is not null && request.Options.Count != 0)
        {
            question.OptionsJson = JsonSerializer.Serialize(request.Options);
        }

        if (!string.IsNullOrWhiteSpace(request.CorrectAnswer))
        {
            question.CorrectAnswerHash = AnswerHasher.Hash(request.CorrectAnswer, question.Id);
        }

        question.Points = request.Points;
        if (request.SortOrder > 0)
        {
            question.SortOrder = request.SortOrder;
        }
        question.Explanation = request.Explanation?.Trim();
        question.IsActive = request.IsActive;

        await db.SaveChangesAsync(ct);

        List<string>? parsedOptions = null;
        if (!string.IsNullOrEmpty(question.OptionsJson))
        {
            try { parsedOptions = JsonSerializer.Deserialize<List<string>>(question.OptionsJson); }
            catch { /* fallback */ }
        }

        return new QuestionAdminDto(
            question.Id,
            question.ExamId,
            question.QuestionText,
            question.QuestionType.ToString(),
            parsedOptions,
            question.Points,
            question.SortOrder,
            question.Explanation,
            question.IsActive);
    }
}
