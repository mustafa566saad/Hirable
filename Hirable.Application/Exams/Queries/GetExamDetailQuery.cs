using System.Text.Json;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Queries;

public record GetExamDetailQuery(Guid Id) : IRequest<ExamDetailDto>;

public sealed class GetExamDetailQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetExamDetailQuery, ExamDetailDto>
{
    public async Task<ExamDetailDto> Handle(GetExamDetailQuery request, CancellationToken ct)
    {
        var exam = await db.Exams
            .AsNoTracking()
            .Include(e => e.Skill)
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == request.Id, ct);

        if (exam is null)
        {
            throw new NotFoundException("Exam", request.Id);
        }

        var questions = exam.Questions
            .OrderBy(q => q.SortOrder)
            .Select(q =>
            {
                List<string>? options = null;
                if (!string.IsNullOrEmpty(q.OptionsJson))
                {
                    try { options = JsonSerializer.Deserialize<List<string>>(q.OptionsJson); }
                    catch { /* fallback */ }
                }

                return new QuestionAdminDto(
                    q.Id,
                    q.ExamId,
                    q.QuestionText,
                    q.QuestionType.ToString(),
                    options,
                    q.Points,
                    q.SortOrder,
                    q.Explanation,
                    q.IsActive);
            })
            .ToList();

        return new ExamDetailDto(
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
            questions);
    }
}
