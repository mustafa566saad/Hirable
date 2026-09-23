using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Identity;
using Hirable.Core.Entities.Messaging;
using Hirable.Core.Enums;

namespace Hirable.Core.Entities.Company;

/// <summary>
/// Stores company / HR user details, KYC verification state, and credit balance.
/// </summary>
public class CompanyProfile
{
    public Guid Id { get; set; }

    /// <summary>Foreign key to AspNetUsers — authentication record.</summary>
    public Guid UserId { get; set; }

    public string CompanyName { get; set; } = string.Empty;
    public string? CompanyWebsite { get; set; }

    // ── KYC verification ──────────────────────────────────────────────────────
    public string? TaxId { get; set; }
    public string? CommercialRegNumber { get; set; }

    /// <summary>S3 path to the uploaded KYC documents.</summary>
    public string? KycDocumentUrl { get; set; }

    public KycStatus KycStatus { get; set; } = KycStatus.Pending;
    public string? RejectionReason { get; set; }

    /// <summary>Admin user who reviewed the KYC application.</summary>
    public Guid? ApprovedByAdminId { get; set; }

    public DateTimeOffset? KycSubmittedAt { get; set; }
    public DateTimeOffset? KycReviewedAt { get; set; }

    // ── B2B Credits ───────────────────────────────────────────────────────────
    public int CreditBalance { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public ApplicationUser User { get; set; } = null!;
    public ApplicationUser? ApprovedByAdmin { get; set; }
    public ICollection<CreditTransaction> CreditTransactions { get; set; } = [];
    public ICollection<CandidateUnlock> CandidateUnlocks { get; set; } = [];
    public ICollection<Conversation> Conversations { get; set; } = [];
}
