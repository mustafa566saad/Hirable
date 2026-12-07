using Hirable.Application.Common.Interfaces;
using Hirable.Application.Tracks.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Tracks.Queries;

public record GetAllTracksQuery(bool IncludeInactive = false) : IRequest<List<TrackSummaryDto>>;

public sealed class GetAllTracksQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService? currentUser = null)
    : IRequestHandler<GetAllTracksQuery, List<TrackSummaryDto>>
{
    public async Task<List<TrackSummaryDto>> Handle(GetAllTracksQuery request, CancellationToken ct)
    {
        var allowInactive = request.IncludeInactive && currentUser?.IsInRole("Admin") == true;

        var query = db.LearningTracks
            .AsNoTracking()
            .AsQueryable();

        if (!allowInactive)
        {
            query = query.Where(t => t.IsActive);
        }

        return await query
            .OrderBy(t => t.Name)
            .Select(t => new TrackSummaryDto(
                t.Id,
                t.Name,
                t.Slug,
                t.Description,
                t.IconUrl,
                t.TrackSkills.Count,
                t.IsActive))
            .ToListAsync(ct);
    }
}
