using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Catalog.Commands;

public record DeleteSkillCommand(int Id) : IRequest;

public sealed class DeleteSkillCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteSkillCommand>
{
    public async Task Handle(DeleteSkillCommand request, CancellationToken ct)
    {
        var skill = await db.Skills
            .Include(s => s.DeveloperSkills)
            .Include(s => s.TrackSkills)
            .Include(s => s.Exams)
            .FirstOrDefaultAsync(s => s.Id == request.Id, ct);

        if (skill is null)
        {
            throw new NotFoundException("Skill", request.Id);
        }

        // If the skill is referenced by developers, tracks, or exams, soft delete
        var isReferenced = skill.DeveloperSkills.Count != 0 ||
                           skill.TrackSkills.Count != 0 ||
                           skill.Exams.Count != 0;

        if (isReferenced)
        {
            skill.IsActive = false;
        }
        else
        {
            db.Skills.Remove(skill);
        }

        await db.SaveChangesAsync(ct);
    }
}
