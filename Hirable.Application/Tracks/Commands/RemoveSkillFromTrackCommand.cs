using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Tracks.Commands;

public record RemoveSkillFromTrackCommand(int TrackId, int SkillId) : IRequest;

public sealed class RemoveSkillFromTrackCommandHandler(IApplicationDbContext db)
    : IRequestHandler<RemoveSkillFromTrackCommand>
{
    public async Task Handle(RemoveSkillFromTrackCommand request, CancellationToken ct)
    {
        var trackSkill = await db.TrackSkills
            .Include(ts => ts.RoadmapSteps)
            .Include(ts => ts.Resources)
            .FirstOrDefaultAsync(ts => ts.TrackId == request.TrackId && ts.SkillId == request.SkillId, ct);

        if (trackSkill is null)
        {
            throw new NotFoundException("TrackSkill", $"{request.TrackId}:{request.SkillId}");
        }

        if (trackSkill.RoadmapSteps.Count != 0)
        {
            throw new BusinessRuleException(
                "Cannot remove skill from track because developers are currently enrolled and have roadmap steps linked to it.");
        }

        db.TrackSkills.Remove(trackSkill);
        await db.SaveChangesAsync(ct);
    }
}
