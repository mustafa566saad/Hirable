namespace Hirable.Application.MockInterviews.Dtos;

public record MockInterviewMessageDto(
    Guid Id,
    string Role,
    string Content,
    int TurnNumber,
    DateTimeOffset CreatedAt);

public record MockInterviewSessionDto(
    Guid SessionId,
    int? TrackId,
    string TargetRole,
    string DifficultyLevel,
    string Status,
    int TurnCount,
    int MaxTurns,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    List<MockInterviewMessageDto> Messages);

public record MockInterviewTurnResponseDto(
    Guid SessionId,
    int TurnCount,
    int MaxTurns,
    bool CanContinue,
    MockInterviewMessageDto CandidateMessage,
    MockInterviewMessageDto? InterviewerMessage);

public record MockInterviewReportDto(
    Guid SessionId,
    int OverallScore,
    string ReadinessLevel,
    string Summary,
    List<string> Strengths,
    List<string> Weaknesses,
    List<string> RecommendedSteps,
    DateTimeOffset CreatedAt);

public record MockInterviewHistoryItemDto(
    Guid SessionId,
    string TargetRole,
    string DifficultyLevel,
    string Status,
    int TurnCount,
    int? OverallScore,
    string? ReadinessLevel,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt);
