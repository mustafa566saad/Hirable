using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.MockInterviews.Commands;
using Hirable.Application.MockInterviews.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.MockInterviews.Queries;

public record GetMockInterviewHistoryQuery : IRequest<List<MockInterviewHistoryItemDto>>;

public sealed class GetMockInterviewHistoryQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMockInterviewHistoryQuery, List<MockInterviewHistoryItemDto>>
{
    public async Task<List<MockInterviewHistoryItemDto>> Handle(GetMockInterviewHistoryQuery request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
            throw new ForbiddenException("Authentication is required.");

        var profile = await db.DeveloperProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);

        return await db.MockInterviewSessions
            .AsNoTracking()
            .Include(s => s.Report)
            .Where(s => s.DeveloperProfileId == profile.Id)
            .OrderByDescending(s => s.StartedAt)
            .Select(s => new MockInterviewHistoryItemDto(
                s.Id,
                s.TargetRole,
                s.DifficultyLevel,
                s.Status.ToString(),
                s.TurnCount,
                s.Report != null ? s.Report.OverallScore : null,
                s.Report != null ? s.Report.ReadinessLevel : null,
                s.StartedAt,
                s.FinishedAt))
            .ToListAsync(ct);
    }
}

public record GetMockInterviewReportQuery(Guid SessionId) : IRequest<MockInterviewReportDto>;

public sealed class GetMockInterviewReportQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMockInterviewReportQuery, MockInterviewReportDto>
{
    public async Task<MockInterviewReportDto> Handle(GetMockInterviewReportQuery request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
            throw new ForbiddenException("Authentication is required.");

        var session = await db.MockInterviewSessions
            .AsNoTracking()
            .Include(s => s.DeveloperProfile)
            .Include(s => s.Report)
            .FirstOrDefaultAsync(s => s.Id == request.SessionId, ct);

        if (session is null)
            throw new NotFoundException("MockInterviewSession", request.SessionId);

        if (session.DeveloperProfile.UserId != currentUser.UserId.Value)
            throw new ForbiddenException("You cannot view another developer's mock interview report.");

        if (session.Report is null)
            throw new NotFoundException("MockInterviewReport", request.SessionId);

        return FinishMockInterviewCommandHandler.MapReportDto(session.Report);
    }
}
