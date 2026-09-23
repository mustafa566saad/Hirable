using Hirable.Core.Entities.Developer;

namespace Hirable.Core.Entities.Catalog;

/// <summary>
/// A named learning track, e.g. "Backend Developer", "Frontend Developer".
/// </summary>
public class LearningTrack
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>URL-safe unique identifier.</summary>
    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }
    public string? IconUrl { get; set; }
    public bool IsActive { get; set; } = true;

    // ── Navigation properties ─────────────────────────────────────────────────
    public ICollection<TrackSkill> TrackSkills { get; set; } = [];
    public ICollection<DeveloperTrackEnrollment> Enrollments { get; set; } = [];
}
