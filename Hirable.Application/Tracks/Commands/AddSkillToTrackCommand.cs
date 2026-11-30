using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Tracks.Dtos;
using Hirable.Core.Entities.Catalog;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Tracks.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record AddSkillToTrackCommand(
    int TrackId,
    int SkillId,
    int? StageOrder = null,
    bool IsMandatory = true) : IRequest<TrackSkillDetailDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class AddSkillToTrackCommandValidator : AbstractValidator<AddSkillToTrackCommand>
{
    public AddSkillToTrackCommandValidator()
    {
        RuleFor(x => x.TrackId)
            .GreaterThan(0).WithMessage("Valid track ID is required.");

        RuleFor(x => x.SkillId)
            .GreaterThan(0).WithMessage("Valid skill ID is required.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class AddSkillToTrackCommandHandler(IApplicationDbContext db)
    : IRequestHandler<AddSkillToTrackCommand, TrackSkillDetailDto>
{
    public async Task<TrackSkillDetailDto> Handle(AddSkillToTrackCommand request, CancellationToken ct)
    {
        var track = await db.LearningTracks
            .Include(t => t.TrackSkills)
            .FirstOrDefaultAsync(t => t.Id == request.TrackId, ct);

        if (track is null)
        {
            throw new NotFoundException("LearningTrack", request.TrackId);
        }

        var skill = await db.Skills
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == request.SkillId && s.IsActive, ct);

        if (skill is null)
        {
            throw new NotFoundException("Skill", request.SkillId);
        }

        var alreadyExists = track.TrackSkills.Any(ts => ts.SkillId == request.SkillId);
        if (alreadyExists)
        {
            throw new BusinessRuleException($"Skill '{skill.Name}' is already part of track '{track.Name}'.");
        }

        var maxOrder = track.TrackSkills.Count != 0 ? track.TrackSkills.Max(ts => ts.StageOrder) : 0;
        var order = request.StageOrder.HasValue && request.StageOrder.Value > 0
            ? request.StageOrder.Value
            : maxOrder + 1;

        var trackSkill = new TrackSkill
        {
            TrackId = track.Id,
            SkillId = skill.Id,
            StageOrder = order,
            IsMandatory = request.IsMandatory
        };

        db.TrackSkills.Add(trackSkill);
        await db.SaveChangesAsync(ct);

        return new TrackSkillDetailDto(
            trackSkill.Id,
            track.Id,
            skill.Id,
            skill.Name,
            skill.Slug,
            skill.IconUrl,
            skill.Category.Name,
            trackSkill.StageOrder,
            trackSkill.IsMandatory,
            skill.DifficultyTier,
            []);
    }
}
