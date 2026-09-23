using Hirable.Core.Entities.Identity;

namespace Hirable.Core.Entities.System;

/// <summary>
/// Immutable audit trail for all admin actions (KYC reviews, credit grants, bans, etc.).
/// Id is bigint for high-volume, sequential inserts.
/// </summary>
public class AdminAuditLog
{
    public long Id { get; set; }
    public Guid AdminUserId { get; set; }

    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;

    /// <summary>JSON snapshot of the entity state before the action.</summary>
    public string? OldValues { get; set; }

    /// <summary>JSON snapshot of the entity state after the action.</summary>
    public string? NewValues { get; set; }

    public DateTimeOffset PerformedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public ApplicationUser AdminUser { get; set; } = null!;
}
