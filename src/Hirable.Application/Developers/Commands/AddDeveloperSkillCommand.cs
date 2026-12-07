using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Developers.Dtos;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Developers.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record AddDeveloperSkillCommand(int SkillId) : IRequest<DeveloperSkillDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class AddDeveloperSkillCommandValidator : AbstractValidator<AddDeveloperSkillCommand>
{
    public AddDeveloperSkillCommandValidator()
    {
        RuleFor(x => x.SkillId)
            .GreaterThan(0).WithMessage("Valid skill ID is required.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class AddDeveloperSkillCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<AddDeveloperSkillCommand, DeveloperSkillDto>
{
    public async Task<DeveloperSkillDto> Handle(AddDeveloperSkillCommand request, CancellationToken ct)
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

        var skill = await db.Skills
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == request.SkillId && s.IsActive, ct);

        if (skill is null)
        {
            throw new NotFoundException("Skill", request.SkillId);
        }

        var existingSkill = await db.DeveloperSkills
            .AnyAsync(ds => ds.DeveloperProfileId == profile.Id && ds.SkillId == skill.Id, ct);

        if (existingSkill)
        {
            throw new BusinessRuleException($"Skill '{skill.Name}' has already been added to your profile.");
        }

        var developerSkill = new DeveloperSkill
        {
            DeveloperProfileId = profile.Id,
            SkillId = skill.Id,
            VerificationStatus = VerificationStatus.Unverified,
            BestScore = 0
        };

        db.DeveloperSkills.Add(developerSkill);
        await db.SaveChangesAsync(ct);

        return new DeveloperSkillDto(
            developerSkill.Id,
            skill.Id,
            skill.Name,
            skill.Slug,
            skill.IconUrl,
            skill.Category.Name,
            developerSkill.VerificationStatus.ToString(),
            developerSkill.BestScore,
            developerSkill.VerifiedAt);
    }
}
