namespace Hirable.Application.Catalog.Dtos;

/// <summary>
/// Data transfer object for skill categories.
/// </summary>
public record CategoryDto(
    int Id,
    string Name,
    string? IconUrl,
    int SortOrder,
    int SkillsCount);
