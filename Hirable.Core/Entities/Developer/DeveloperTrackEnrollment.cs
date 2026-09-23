using Hirable.Core.Entities.Catalog;
using Hirable.Core.Enums;

namespace Hirable.Core.Entities.Developer;

/// <summary>
/// Tracks a developer's enrollment in a LearningTrack and their overall progress.
/// </summary>
public class DeveloperTrackEnrollment
{
    public Guid Id { get; set; }
    public Guid DeveloperProfileId { get; set; }
    public int TrackId { get; set; }

    public TrackEnrollmentStatus Status { get; set; } = TrackEnrollmentStatus.Active;

    /// <summary>Computed percentage of completed/verified RoadmapSteps out of total.</summary>
    public int ProgressPercent { get; set; }

    public DateTimeOffset EnrolledAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }

    // ── Navigation properties ─────────────────────────────────────────────────
    public DeveloperProfile DeveloperProfile { get; set; } = null!;
    public LearningTrack Track { get; set; } = null!;
    public ICollection<RoadmapStep> RoadmapSteps { get; set; } = [];
}
