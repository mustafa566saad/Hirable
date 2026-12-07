namespace Hirable.Core.Entities.Catalog;

/// <summary>
/// Top-level grouping of skills, e.g. Backend, Frontend, DevOps.
/// </summary>
public class SkillCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? IconUrl { get; set; }
    public int SortOrder { get; set; }

    // ── Navigation properties ─────────────────────────────────────────────────
    public ICollection<Skill> Skills { get; set; } = [];
}
