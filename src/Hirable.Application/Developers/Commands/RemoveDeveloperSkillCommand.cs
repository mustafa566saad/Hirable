using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Developers.Commands;

public record RemoveDeveloperSkillCommand(int SkillId) : IRequest;

public sealed class RemoveDeveloperSkillCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<RemoveDeveloperSkillCommand>
{
    public async Task Handle(RemoveDeveloperSkillCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var profile = await db.DeveloperProfiles
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        var developerSkill = await db.DeveloperSkills
            .FirstOrDefaultAsync(ds => ds.DeveloperProfileId == profile.Id && ds.SkillId == request.SkillId, ct);

        if (developerSkill is null)
        {
            throw new NotFoundException("DeveloperSkill", request.SkillId);
        }

        db.DeveloperSkills.Remove(developerSkill);
        await db.SaveChangesAsync(ct);
    }
}
