using Hirable.Core.Enums;

namespace Hirable.Core.Entities.Exam;

/// <summary>
/// Append-only record of every proctoring event that occurred during an exam session.
/// Id is bigint for high-volume, sequential inserts.
/// </summary>
public class AntiCheatLog
{
    public long Id { get; set; }
    public Guid ExamSessionId { get; set; }

    public AntiCheatEventType EventType { get; set; }
    public AntiCheatSeverity Severity { get; set; }

    /// <summary>JSON payload with additional context (e.g. face count, monitor info).</summary>
    public string? Details { get; set; }

    /// <summary>S3 path to the captured webcam snapshot (only for Snapshot events).</summary>
    public string? SnapshotUrl { get; set; }

    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public ExamSession ExamSession { get; set; } = null!;
}
