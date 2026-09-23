namespace Hirable.Core.Entities.Exam;

/// <summary>
/// Developer's answer to one question within a proctored exam session.
/// </summary>
public class ExamAnswer
{
    public Guid Id { get; set; }
    public Guid ExamSessionId { get; set; }
    public Guid QuestionId { get; set; }

    /// <summary>The raw answer text submitted by the developer.</summary>
    public string? SubmittedAnswer { get; set; }

    public bool IsCorrect { get; set; }
    public int PointsAwarded { get; set; }
    public DateTimeOffset AnsweredAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public ExamSession ExamSession { get; set; } = null!;
    public ExamQuestion Question { get; set; } = null!;
}
