using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Application.Tracks.Dtos;
using Hirable.Core.Entities.Catalog;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Tracks.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record AddRoadmapResourceCommand(
    int TrackSkillId,
    string Title,
    string Url,
    ResourceType ResourceType,
    int SortOrder = 0) : IRequest<RoadmapResourceDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class AddRoadmapResourceCommandValidator : AbstractValidator<AddRoadmapResourceCommand>
{
    public AddRoadmapResourceCommandValidator()
    {
        RuleFor(x => x.TrackSkillId)
            .GreaterThan(0).WithMessage("Valid TrackSkill ID is required.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Resource title is required.")
            .MaximumLength(200).WithMessage("Resource title cannot exceed 200 characters.");

        RuleFor(x => x.Url)
            .NotEmpty().WithMessage("Resource URL is required.")
            .MaximumLength(1000).WithMessage("URL cannot exceed 1000 characters.")
            .Must(UrlValidationHelper.IsValidHttpUrl).WithMessage("Resource URL must be a valid http/https URL.");
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class AddRoadmapResourceCommandHandler(IApplicationDbContext db)
    : IRequestHandler<AddRoadmapResourceCommand, RoadmapResourceDto>
{
    public async Task<RoadmapResourceDto> Handle(AddRoadmapResourceCommand request, CancellationToken ct)
    {
        var trackSkill = await db.TrackSkills
            .FirstOrDefaultAsync(ts => ts.Id == request.TrackSkillId, ct);

        if (trackSkill is null)
        {
            throw new NotFoundException("TrackSkill", request.TrackSkillId);
        }

        var resource = new RoadmapResource
        {
            TrackSkillId = trackSkill.Id,
            Title = request.Title.Trim(),
            Url = request.Url.Trim(),
            ResourceType = request.ResourceType,
            SortOrder = request.SortOrder
        };

        db.RoadmapResources.Add(resource);
        await db.SaveChangesAsync(ct);

        return new RoadmapResourceDto(
            resource.Id,
            resource.TrackSkillId,
            resource.Title,
            resource.Url,
            resource.ResourceType.ToString(),
            resource.SortOrder);
    }
}
