using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Queries;

public record GetDeveloperExamHistoryQuery : IRequest<List<DeveloperExamHistoryItemDto>>;

public sealed class GetDeveloperExamHistoryQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetDeveloperExamHistoryQuery, List<DeveloperExamHistoryItemDto>>
{
    public async Task<List<DeveloperExamHistoryItemDto>> Handle(GetDeveloperExamHistoryQuery request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var profile = await db.DeveloperProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        return await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.DeveloperProfileId == profile.Id)
            .Include(s => s.Exam)
                .ThenInclude(e => e.Skill)
            .OrderByDescending(s => s.StartedAt)
            .Select(s => new DeveloperExamHistoryItemDto(
                s.Id,
                s.ExamId,
                s.Exam.Title,
                s.Exam.Skill.Name,
                s.ScorePercent,
                s.Passed,
                s.Status.ToString(),
                s.StartedAt,
                s.FinishedAt))
            .ToListAsync(ct);
    }
}
