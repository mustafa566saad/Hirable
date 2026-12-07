using Hirable.Core.Enums;

namespace Hirable.Application.Developers.Dtos;

/// <summary>
/// Full profile representation for the authenticated developer.
/// </summary>
public record DeveloperProfileDto(
    Guid Id,
    Guid UserId,
    string CandidateNumber,
    string Email,
    string? FirstName,
    string? LastName,
    string? Phone,
    string? AvatarUrl,
    string? CountryCode,
    string? City,
    string? Bio,
    int YearsOfExperience,
    string? GithubUrl,
    string? LinkedInUrl,
    string? PortfolioUrl,
    bool IsProfilePublic,
    DateTimeOffset CreatedAt,
    List<DeveloperSkillDto> Skills);

/// <summary>
/// Public-facing developer profile (shareable URL).
/// </summary>
public record PublicProfileDto(
    string CandidateNumber,
    string? FirstName,
    string? LastName,
    string? AvatarUrl,
    string? CountryCode,
    string? City,
    string? Bio,
    int YearsOfExperience,
    string? GithubUrl,
    string? LinkedInUrl,
    string? PortfolioUrl,
    List<DeveloperSkillDto> Skills);

/// <summary>
/// Skill claimed or verified by the developer.
/// </summary>
public record DeveloperSkillDto(
    Guid Id,
    int SkillId,
    string SkillName,
    string SkillSlug,
    string? SkillIconUrl,
    string CategoryName,
    string VerificationStatus,
    int BestScore,
    DateTimeOffset? VerifiedAt);
