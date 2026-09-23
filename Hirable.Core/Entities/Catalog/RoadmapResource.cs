using Hirable.Core.Enums;

namespace Hirable.Core.Entities.Catalog;

/// <summary>
/// Curated learning resource (article, video, course) linked to a TrackSkill.
/// </summary>
public class RoadmapResource
{
    public int Id { get; set; }
    public int TrackSkillId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public ResourceType ResourceType { get; set; }
    public int SortOrder { get; set; }

    // ── Navigation properties ─────────────────────────────────────────────────
    public TrackSkill TrackSkill { get; set; } = null!;
}
