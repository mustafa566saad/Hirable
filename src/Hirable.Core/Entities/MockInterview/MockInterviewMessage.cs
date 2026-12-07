using Hirable.Core.Enums;

namespace Hirable.Core.Entities.MockInterview;

/// <summary>
/// Single message exchanged between the AI interviewer and the candidate.
/// </summary>
public class MockInterviewMessage
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public MockInterviewRole Role { get; set; }
    public string Content { get; set; } = string.Empty;
    public int TurnNumber { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public MockInterviewSession Session { get; set; } = null!;
}
