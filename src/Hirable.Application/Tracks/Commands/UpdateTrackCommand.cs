using System.Text.RegularExpressions;
using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Application.Tracks.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Tracks.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

public record UpdateTrackCommand(
    int Id,
    string Name,
    string? Slug = null,
    string? Description = null,
    string? IconUrl = null,
    bool IsActive = true) : IRequest<TrackSummaryDto>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class UpdateTrackCommandValidator : AbstractValidator<UpdateTrackCommand>
{
    public UpdateTrackCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Invalid track ID.");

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

public sealed class UpdateTrackCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateTrackCommand, TrackSummaryDto>
{
    public async Task<TrackSummaryDto> Handle(UpdateTrackCommand request, CancellationToken ct)
    {
        var track = await db.LearningTracks
            .Include(t => t.TrackSkills)
            .FirstOrDefaultAsync(t => t.Id == request.Id, ct);

        if (track is null)
        {
            throw new NotFoundException("LearningTrack", request.Id);
        }

        var normalizedName = request.Name.Trim();
        var rawSlug = string.IsNullOrWhiteSpace(request.Slug) ? normalizedName : request.Slug.Trim();
        var slug = NormalizeSlug(rawSlug);

        var duplicate = await db.LearningTracks
            .AnyAsync(t => t.Id != request.Id && (t.Slug == slug || t.Name.ToLower() == normalizedName.ToLower()), ct);

        if (duplicate)
        {
            throw new BusinessRuleException($"Another track with name '{normalizedName}' or slug '{slug}' already exists.");
        }

        track.Name = normalizedName;
        track.Slug = slug;
        track.Description = request.Description?.Trim();
        track.IconUrl = request.IconUrl?.Trim();
        track.IsActive = request.IsActive;

        await db.SaveChangesAsync(ct);

        return new TrackSummaryDto(
            track.Id,
            track.Name,
            track.Slug,
            track.Description,
            track.IconUrl,
            track.TrackSkills.Count,
            track.IsActive);
    }

    private static string NormalizeSlug(string input)
    {
        var slug = input.Trim().ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"[\s-]+", "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
    }
}
