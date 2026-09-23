using Hirable.Core.Entities.Company;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Entities.Identity;
using Hirable.Core.Entities.Messaging;

namespace Hirable.Core.Entities.Developer;

/// <summary>
/// Stores all PII and public profile data for a developer.
/// Identified anonymously by CandidateNumber in search results.
/// </summary>
public class DeveloperProfile
{
    public Guid Id { get; set; }

    /// <summary>Foreign key to AspNetUsers — authentication record.</summary>
    public Guid UserId { get; set; }

    /// <summary>Opaque anonymous identifier used in HR search results (never PII).</summary>
    public string CandidateNumber { get; set; } = Guid.NewGuid().ToString("N");

    // ── PII (only projected after credit unlock) ──────────────────────────────
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Phone { get; set; }
    public string? AvatarUrl { get; set; }

    // ── Non-PII public profile fields ─────────────────────────────────────────
    public string? CountryCode { get; set; }
    public string? City { get; set; }
    public string? Bio { get; set; }
    public int YearsOfExperience { get; set; }
    public string? GithubUrl { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? PortfolioUrl { get; set; }
    public bool IsProfilePublic { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public ApplicationUser User { get; set; } = null!;
    public ICollection<DeveloperSkill> Skills { get; set; } = [];
    public ICollection<ExamSession> ExamSessions { get; set; } = [];
    public ICollection<DeveloperTrackEnrollment> TrackEnrollments { get; set; } = [];
    public ICollection<CandidateUnlock> CandidateUnlocks { get; set; } = [];
    public ICollection<Conversation> Conversations { get; set; } = [];
}
