using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Dtos;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>
/// Claims a set of existing skills for an experienced developer and starts
/// verification exam sessions so passing skills unlock matching roadmap steps.
/// </summary>
public record StartPlacementExamCommand(List<int> SkillIds) : IRequest<PlacementExamPlanDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class StartPlacementExamCommandValidator : AbstractValidator<StartPlacementExamCommand>
{
    public StartPlacementExamCommandValidator()
    {
        RuleFor(x => x.SkillIds)
            .NotEmpty().WithMessage("At least one skill ID must be selected.");

        RuleFor(x => x.SkillIds)
            .Must(ids => ids.Distinct().Count() <= 10)
            .When(x => x.SkillIds is { Count: > 0 })
            .WithMessage("You can verify at most 10 skills per placement batch.");

        RuleForEach(x => x.SkillIds)
            .GreaterThan(0).WithMessage("All skill IDs must be positive integers.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class StartPlacementExamCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    ISender sender)
    : IRequestHandler<StartPlacementExamCommand, PlacementExamPlanDto>
{
    public async Task<PlacementExamPlanDto> Handle(StartPlacementExamCommand request, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw new ForbiddenException("Authentication is required.");
        }

        var profile = await db.DeveloperProfiles
            .Include(p => p.Skills)
            .FirstOrDefaultAsync(p => p.UserId == currentUser.UserId.Value, ct);

        if (profile is null)
        {
            throw new NotFoundException("DeveloperProfile", currentUser.UserId.Value);
        }

        var distinctSkillIds = request.SkillIds.Distinct().ToList();
        var skills = await db.Skills
            .Include(s => s.Exams)
                .ThenInclude(e => e.Questions)
            .Where(s => distinctSkillIds.Contains(s.Id) && s.IsActive)
            .ToDictionaryAsync(s => s.Id, ct);

        var items = new List<PlacementSkillSessionDto>();
        var newClaimsAdded = false;

        foreach (var skillId in distinctSkillIds)
        {
            if (!skills.TryGetValue(skillId, out var skill))
            {
                throw new NotFoundException("Skill", skillId);
            }

            var devSkill = profile.Skills.FirstOrDefault(ds => ds.SkillId == skillId);
            if (devSkill is null)
            {
                devSkill = new DeveloperSkill
                {
                    DeveloperProfileId = profile.Id,
                    SkillId = skillId,
                    VerificationStatus = VerificationStatus.Unverified
                };
                db.DeveloperSkills.Add(devSkill);
                newClaimsAdded = true;
            }
        }

        if (newClaimsAdded)
        {
            await db.SaveChangesAsync(ct);
        }

        foreach (var skillId in distinctSkillIds)
        {
            var skill = skills[skillId];
            var devSkill = profile.Skills.FirstOrDefault(ds => ds.SkillId == skillId);

            if (devSkill?.VerificationStatus == VerificationStatus.Passed)
            {
                items.Add(new PlacementSkillSessionDto(
                    skill.Id,
                    skill.Name,
                    "AlreadyVerified",
                    null,
                    "This skill is already verified."));
                continue;
            }

            var activeExam = skill.Exams.FirstOrDefault(e => e.IsActive && e.Questions.Any(q => q.IsActive));
            if (activeExam is null)
            {
                items.Add(new PlacementSkillSessionDto(
                    skill.Id,
                    skill.Name,
                    "NoExamAvailable",
                    null,
                    "No active verification exam is available for this skill yet."));
                continue;
            }

            try
            {
                var session = await sender.Send(new StartExamSessionCommand(activeExam.Id), ct);
                items.Add(new PlacementSkillSessionDto(skill.Id, skill.Name, "Started", session));
            }
            catch (BusinessRuleException ex)
            {
                items.Add(new PlacementSkillSessionDto(skill.Id, skill.Name, "Blocked", null, ex.Message));
            }
        }

        var startedCount = items.Count(i => i.Status == "Started");
        return new PlacementExamPlanDto(distinctSkillIds.Count, startedCount, items);
    }
}
