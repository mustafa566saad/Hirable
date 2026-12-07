namespace Hirable.Core.Entities.MockInterview;

/// <summary>
/// Persisted realistic evaluation report produced when a mock interview finishes.
/// </summary>
public class MockInterviewReport
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public int OverallScore { get; set; }
    public string ReadinessLevel { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string StrengthsJson { get; set; } = "[]";
    public string WeaknessesJson { get; set; } = "[]";
    public string RecommendedStepsJson { get; set; } = "[]";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public MockInterviewSession Session { get; set; } = null!;
}
