namespace Hirable.Application.Catalog.Dtos;

/// <summary>
/// Detailed skill information including category details.
/// </summary>
public record SkillDto(
    int Id,
    int CategoryId,
    string CategoryName,
    string Name,
    string Slug,
    string? Description,
    string? IconUrl,
    int DifficultyTier,
    bool IsActive);

/// <summary>
/// Compact skill summary for lists and search views.
/// </summary>
public record SkillSummaryDto(
    int Id,
    int CategoryId,
    string CategoryName,
    string Name,
    string Slug,
    string? IconUrl,
    int DifficultyTier);
