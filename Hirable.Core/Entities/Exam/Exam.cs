using Hirable.Core.Entities.Catalog;

namespace Hirable.Core.Entities.Exam;

/// <summary>
/// Exam definition linked to a specific Skill.
/// </summary>
public class Exam
{
    public Guid Id { get; set; }
    public int SkillId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int DurationMinutes { get; set; }

    /// <summary>Minimum score percentage required to pass (e.g. 70).</summary>
    public int PassingScorePercent { get; set; }

    public int TotalQuestions { get; set; }

    /// <summary>e.g. "Junior", "Mid", "Senior"</summary>
    public string DifficultyLevel { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public Skill Skill { get; set; } = null!;
    public ICollection<ExamQuestion> Questions { get; set; } = [];
    public ICollection<ExamSession> Sessions { get; set; } = [];
}
