using Hirable.Core.Entities.Company;
using Hirable.Core.Entities.Developer;

namespace Hirable.Core.Entities.Messaging;

/// <summary>
/// A messaging channel opened between a company and a developer after an unlock.
/// Only one conversation per company-developer pair is allowed.
/// </summary>
public class Conversation
{
    public Guid Id { get; set; }
    public Guid CompanyProfileId { get; set; }
    public Guid DeveloperProfileId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastMessageAt { get; set; }

    // ── Navigation properties ─────────────────────────────────────────────────
    public CompanyProfile CompanyProfile { get; set; } = null!;
    public DeveloperProfile DeveloperProfile { get; set; } = null!;
    public ICollection<Message> Messages { get; set; } = [];
}
