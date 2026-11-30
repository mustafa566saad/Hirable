using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Tracks.Commands;

public record DeleteRoadmapResourceCommand(int Id) : IRequest;

public sealed class DeleteRoadmapResourceCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteRoadmapResourceCommand>
{
    public async Task Handle(DeleteRoadmapResourceCommand request, CancellationToken ct)
    {
        var resource = await db.RoadmapResources
            .FirstOrDefaultAsync(r => r.Id == request.Id, ct);

        if (resource is null)
        {
            throw new NotFoundException("RoadmapResource", request.Id);
        }

        db.RoadmapResources.Remove(resource);
        await db.SaveChangesAsync(ct);
    }
}
