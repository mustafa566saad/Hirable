using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Exam;

namespace Hirable.Core.Entities.Catalog;

/// <summary>
/// Individual technology or skill (e.g. C#, React, Docker).
/// </summary>
public class Skill
{
    public int Id { get; set; }
    public int CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>URL-safe unique identifier, e.g. "csharp", "react".</summary>
    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }
    public string? IconUrl { get; set; }

    /// <summary>Difficulty tier from 1 (beginner) to 5 (expert).</summary>
    public int DifficultyTier { get; set; }

    public bool IsActive { get; set; } = true;

    // ── Navigation properties ─────────────────────────────────────────────────
    public SkillCategory Category { get; set; } = null!;
    public ICollection<DeveloperSkill> DeveloperSkills { get; set; } = [];
    public ICollection<Entities.Exam.Exam> Exams { get; set; } = [];
    public ICollection<TrackSkill> TrackSkills { get; set; } = [];
}
