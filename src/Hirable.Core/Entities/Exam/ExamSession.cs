using Hirable.Core.Entities.Developer;
using Hirable.Core.Enums;

namespace Hirable.Core.Entities.Exam;

/// <summary>
/// One proctored attempt by a developer on a specific exam.
/// IMMUTABLE after completion — no UPDATE/DELETE at the application level.
/// </summary>
public class ExamSession
{
    public Guid Id { get; set; }
    public Guid DeveloperProfileId { get; set; }
    public Guid ExamId { get; set; }

    public ExamSessionStatus Status { get; set; } = ExamSessionStatus.Started;

    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FinishedAt { get; set; }

    /// <summary>Final score percentage (0–100). Written once by the grading pipeline.</summary>
    public int? ScorePercent { get; set; }

    public bool? Passed { get; set; }

    /// <summary>Reason code when session was forcefully terminated by anti-cheat engine.</summary>
    public string? TerminationReason { get; set; }

    /// <summary>JSON array of QuestionIds assigned when this session was started.</summary>
    public string? AssignedQuestionIdsJson { get; set; }

    // ── Proctoring metadata ────────────────────────────────────────────────────
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? WebRtcSessionId { get; set; }

    // ── Navigation properties ─────────────────────────────────────────────────
    public DeveloperProfile DeveloperProfile { get; set; } = null!;
    public Entities.Exam.Exam Exam { get; set; } = null!;
    public ICollection<ExamAnswer> Answers { get; set; } = [];
    public ICollection<AntiCheatLog> AntiCheatLogs { get; set; } = [];
}
