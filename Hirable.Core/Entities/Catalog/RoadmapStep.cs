using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Enums;

namespace Hirable.Core.Entities.Catalog;

/// <summary>
/// Auto-generated step inside a developer's roadmap for a given enrollment.
/// Maps 1:1 to a TrackSkill entry.
/// </summary>
public class RoadmapStep
{
    public Guid Id { get; set; }
    public Guid EnrollmentId { get; set; }
    public int TrackSkillId { get; set; }

    public RoadmapStepStatus Status { get; set; } = RoadmapStepStatus.Locked;

    /// <summary>Score achieved on the exam session linked to this step (if any).</summary>
    public int? ScorePercent { get; set; }

    /// <summary>The exam session used to verify/complete this step (nullable).</summary>
    public Guid? ExamSessionId { get; set; }

    public DateTimeOffset? UnlockedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    // ── Navigation properties ─────────────────────────────────────────────────
    public DeveloperTrackEnrollment Enrollment { get; set; } = null!;
    public TrackSkill TrackSkill { get; set; } = null!;
    public ExamSession? ExamSession { get; set; }
}
