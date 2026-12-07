using Hirable.Application.Tracks.Dtos;

namespace Hirable.Application.Roadmaps.Dtos;

/// <summary>
/// Overview of a developer's enrollment in a learning track.
/// </summary>
public record DeveloperEnrollmentSummaryDto(
    Guid EnrollmentId,
    int TrackId,
    string TrackName,
    string TrackSlug,
    string? TrackIconUrl,
    string Status,
    int ProgressPercent,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? CompletedAt,
    int TotalSteps,
    int VerifiedSteps);

/// <summary>
/// Full interactive roadmap view for an enrolled developer.
/// </summary>
public record DeveloperRoadmapDetailDto(
    Guid EnrollmentId,
    int TrackId,
    string TrackName,
    string TrackSlug,
    string? TrackDescription,
    string Status,
    int ProgressPercent,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? CompletedAt,
    List<RoadmapStepDetailDto> Steps);

/// <summary>
/// One sequential step within the developer's interactive roadmap.
/// </summary>
public record RoadmapStepDetailDto(
    Guid StepId,
    int TrackSkillId,
    int SkillId,
    string SkillName,
    string SkillSlug,
    string? SkillIconUrl,
    string CategoryName,
    int StageOrder,
    bool IsMandatory,
    string Status,
    int? ScorePercent,
    Guid? ExamSessionId,
    DateTimeOffset? UnlockedAt,
    DateTimeOffset? CompletedAt,
    List<RoadmapResourceDto> Resources,
    Guid? AvailableExamId);
