using Hirable.Core.Enums;

namespace Hirable.Core.Entities.Company;

/// <summary>
/// Immutable ledger of all credit changes for a company.
/// Positive CreditsChange = added; negative = consumed.
/// </summary>
public class CreditTransaction
{
    public Guid Id { get; set; }
    public Guid CompanyProfileId { get; set; }

    public TransactionType TransactionType { get; set; }

    /// <summary>Signed delta, e.g. +50 for a purchase, -1 for an unlock.</summary>
    public int CreditsChange { get; set; }

    /// <summary>Running balance after this transaction was applied.</summary>
    public int BalanceAfter { get; set; }

    public string? Description { get; set; }

    /// <summary>FK to the CandidateUnlock that triggered this debit (nullable for purchases/grants).</summary>
    public Guid? RelatedUnlockId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public CompanyProfile CompanyProfile { get; set; } = null!;
    public CandidateUnlock? RelatedUnlock { get; set; }
}
