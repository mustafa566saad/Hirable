namespace Hirable.Application.Tracks.Dtos;

/// <summary>
/// Summary representation of a learning track for list views.
/// </summary>
public record TrackSummaryDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? IconUrl,
    int SkillsCount,
    bool IsActive);

/// <summary>
/// Detailed learning track including ordered curriculum skills and resources.
/// </summary>
public record TrackDetailDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? IconUrl,
    bool IsActive,
    List<TrackSkillDetailDto> Skills);

/// <summary>
/// A skill within a learning track's curriculum sequence.
/// </summary>
public record TrackSkillDetailDto(
    int Id,
    int TrackId,
    int SkillId,
    string SkillName,
    string SkillSlug,
    string? SkillIconUrl,
    string CategoryName,
    int StageOrder,
    bool IsMandatory,
    int DifficultyTier,
    List<RoadmapResourceDto> Resources);

/// <summary>
/// Curated learning resource (article, video, course, docs) for a track skill.
/// </summary>
public record RoadmapResourceDto(
    int Id,
    int TrackSkillId,
    string Title,
    string Url,
    string ResourceType,
    int SortOrder);
