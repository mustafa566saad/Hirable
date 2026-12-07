using FluentValidation;
using Hirable.Application.Common;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Application.Tracks.Dtos;
using Hirable.Core.Entities.Catalog;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Tracks.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record CreateTrackCommand(
    string Name,
    string? Slug = null,
    string? Description = null,
    string? IconUrl = null) : IRequest<TrackSummaryDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class CreateTrackCommandValidator : AbstractValidator<CreateTrackCommand>
{
    public CreateTrackCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Track name is required.")
            .MaximumLength(150).WithMessage("Track name cannot exceed 150 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("Description cannot exceed 2000 characters.")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.IconUrl)
            .MaximumLength(500).WithMessage("Icon URL cannot exceed 500 characters.")
            .Must(UrlValidationHelper.IsValidHttpUrl).WithMessage("Icon URL must be a valid http/https URL.")
            .When(x => !string.IsNullOrEmpty(x.IconUrl));
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class CreateTrackCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateTrackCommand, TrackSummaryDto>
{
    public async Task<TrackSummaryDto> Handle(CreateTrackCommand request, CancellationToken ct)
    {
        var normalizedName = request.Name.Trim();
        var rawSlug = string.IsNullOrWhiteSpace(request.Slug) ? normalizedName : request.Slug.Trim();
        var slug = SlugHelper.Normalize(rawSlug);

        var duplicate = await db.LearningTracks
            .AnyAsync(t => t.Slug == slug || t.Name.ToLower() == normalizedName.ToLower(), ct);

        if (duplicate)
        {
            throw new BusinessRuleException($"Track with name '{normalizedName}' or slug '{slug}' already exists.");
        }

        var track = new LearningTrack
        {
            Name = normalizedName,
            Slug = slug,
            Description = request.Description?.Trim(),
            IconUrl = request.IconUrl?.Trim(),
            IsActive = true
        };

        db.LearningTracks.Add(track);
        await db.SaveChangesAsync(ct);

        return new TrackSummaryDto(
            track.Id,
            track.Name,
            track.Slug,
            track.Description,
            track.IconUrl,
            SkillsCount: 0,
            track.IsActive);
    }

}
