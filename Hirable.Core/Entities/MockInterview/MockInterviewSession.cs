using Hirable.Core.Entities.Catalog;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Enums;

namespace Hirable.Core.Entities.MockInterview;

/// <summary>
/// Represents an interactive AI mock interview session for a developer.
/// </summary>
public class MockInterviewSession
{
    public Guid Id { get; set; }
    public Guid DeveloperProfileId { get; set; }
    public int? TrackId { get; set; }
    public string TargetRole { get; set; } = string.Empty;
    public string DifficultyLevel { get; set; } = "Junior";
    public MockInterviewStatus Status { get; set; } = MockInterviewStatus.InProgress;
    public int TurnCount { get; set; }
    public int MaxTurns { get; set; } = 6;
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FinishedAt { get; set; }

    // ── Navigation properties ─────────────────────────────────────────────────
    public DeveloperProfile DeveloperProfile { get; set; } = null!;
    public LearningTrack? Track { get; set; }
    public ICollection<MockInterviewMessage> Messages { get; set; } = [];
    public MockInterviewReport? Report { get; set; }
}
