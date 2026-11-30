using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Tracks.Commands;

public record DeleteTrackCommand(int Id) : IRequest;

public sealed class DeleteTrackCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteTrackCommand>
{
    public async Task Handle(DeleteTrackCommand request, CancellationToken ct)
    {
        var track = await db.LearningTracks
            .Include(t => t.Enrollments)
            .Include(t => t.TrackSkills)
            .FirstOrDefaultAsync(t => t.Id == request.Id, ct);

        if (track is null)
        {
            throw new NotFoundException("LearningTrack", request.Id);
        }

        if (track.Enrollments.Count != 0)
        {
            // If users are enrolled, soft delete to preserve their progress
            track.IsActive = false;
        }
        else
        {
            db.LearningTracks.Remove(track);
        }

        await db.SaveChangesAsync(ct);
    }
}
