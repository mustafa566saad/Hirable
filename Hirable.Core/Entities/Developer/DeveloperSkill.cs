using Hirable.Core.Entities.Catalog;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Enums;

namespace Hirable.Core.Entities.Developer;

/// <summary>
/// M:N join between DeveloperProfile and Skill, augmented with verification state.
/// </summary>
public class DeveloperSkill
{
    public Guid Id { get; set; }
    public Guid DeveloperProfileId { get; set; }
    public int SkillId { get; set; }

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Unverified;

    /// <summary>Highest score the developer achieved across all attempts for this skill.</summary>
    public int BestScore { get; set; }

    /// <summary>The exam session that produced the passing result (nullable until verified).</summary>
    public Guid? VerifiedByExamSessionId { get; set; }

    public DateTimeOffset? VerifiedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public DeveloperProfile DeveloperProfile { get; set; } = null!;
    public Skill Skill { get; set; } = null!;
    public ExamSession? VerifiedByExamSession { get; set; }
}
