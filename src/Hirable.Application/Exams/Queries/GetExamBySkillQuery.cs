using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Queries;

public record GetExamBySkillQuery(int? SkillId = null, bool IncludeInactive = false)
    : IRequest<List<ExamDto>>;

public sealed class GetExamBySkillQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService? currentUser = null)
    : IRequestHandler<GetExamBySkillQuery, List<ExamDto>>
{
    public async Task<List<ExamDto>> Handle(GetExamBySkillQuery request, CancellationToken ct)
    {
        var allowInactive = request.IncludeInactive && currentUser?.IsInRole("Admin") == true;

        var query = db.Exams
            .AsNoTracking()
            .Include(e => e.Skill)
            .Include(e => e.Questions)
            .AsQueryable();

        if (!allowInactive)
        {
            query = query.Where(e => e.IsActive && e.Skill.IsActive);
        }

        if (request.SkillId.HasValue)
        {
            query = query.Where(e => e.SkillId == request.SkillId.Value);
        }

        return await query
            .OrderBy(e => e.Skill.Name)
            .ThenBy(e => e.Title)
            .Select(e => new ExamDto(
                e.Id,
                e.SkillId,
                e.Skill.Name,
                e.Title,
                e.Description,
                e.DurationMinutes,
                e.PassingScorePercent,
                e.TotalQuestions,
                e.DifficultyLevel,
                e.IsActive,
                e.Questions.Count(q => q.IsActive)))
            .ToListAsync(ct);
    }
}
