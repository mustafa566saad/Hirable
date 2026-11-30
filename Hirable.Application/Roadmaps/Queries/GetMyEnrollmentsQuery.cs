using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Roadmaps.Dtos;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Roadmaps.Queries;

public record GetMyEnrollmentsQuery : IRequest<List<DeveloperEnrollmentSummaryDto>>;

public sealed class GetMyEnrollmentsQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMyEnrollmentsQuery, List<DeveloperEnrollmentSummaryDto>>
{
    public async Task<List<DeveloperEnrollmentSummaryDto>> Handle(GetMyEnrollmentsQuery request, CancellationToken ct)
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

        return await db.DeveloperTrackEnrollments
            .AsNoTracking()
            .Where(e => e.DeveloperProfileId == profile.Id)
            .Include(e => e.Track)
            .Include(e => e.RoadmapSteps)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new DeveloperEnrollmentSummaryDto(
                e.Id,
                e.TrackId,
                e.Track.Name,
                e.Track.Slug,
                e.Track.IconUrl,
                e.Status.ToString(),
                e.ProgressPercent,
                e.EnrolledAt,
                e.CompletedAt,
                e.RoadmapSteps.Count,
                e.RoadmapSteps.Count(rs => rs.Status == RoadmapStepStatus.Verified)))
            .ToListAsync(ct);
    }
}
