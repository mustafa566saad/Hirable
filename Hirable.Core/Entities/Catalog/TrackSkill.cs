using Hirable.Core.Entities.Developer;

namespace Hirable.Core.Entities.Catalog;

/// <summary>
/// Ordered link between a LearningTrack and a Skill — defines the curriculum sequence.
/// </summary>
public class TrackSkill
{
    public int Id { get; set; }
    public int TrackId { get; set; }
    public int SkillId { get; set; }

    /// <summary>Sequential position of this skill within the track (1-based).</summary>
    public int StageOrder { get; set; }

    public bool IsMandatory { get; set; } = true;

    // ── Navigation properties ─────────────────────────────────────────────────
    public LearningTrack Track { get; set; } = null!;
    public Skill Skill { get; set; } = null!;
    public ICollection<RoadmapStep> RoadmapSteps { get; set; } = [];
    public ICollection<RoadmapResource> Resources { get; set; } = [];
}
