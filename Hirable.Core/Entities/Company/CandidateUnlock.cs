using Hirable.Core.Entities.Developer;

namespace Hirable.Core.Entities.Company;

/// <summary>
/// Records when a company spent a credit to reveal a developer's PII.
/// Composite unique constraint: (CompanyProfileId, DeveloperProfileId).
/// </summary>
public class CandidateUnlock
{
    public Guid Id { get; set; }
    public Guid CompanyProfileId { get; set; }
    public Guid DeveloperProfileId { get; set; }

    public int CreditsSpent { get; set; }
    public DateTimeOffset UnlockedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public CompanyProfile CompanyProfile { get; set; } = null!;
    public DeveloperProfile DeveloperProfile { get; set; } = null!;
}
