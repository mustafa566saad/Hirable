using Hirable.Core.Entities.Identity;
using Hirable.Core.Enums;

namespace Hirable.Core.Entities.System;

/// <summary>
/// In-app notification for any user type (developer, HR, admin).
/// </summary>
public class Notification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    /// <summary>Deep-link URL the user is taken to when they click the notification.</summary>
    public string? ActionUrl { get; set; }

    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public ApplicationUser User { get; set; } = null!;
}
