using Hirable.Core.Entities.Identity;

namespace Hirable.Core.Entities.Messaging;

/// <summary>
/// Individual message within a conversation, sent by either party.
/// </summary>
public class Message
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }

    /// <summary>FK to AspNetUsers — identifies which user (developer or HR) sent this message.</summary>
    public Guid SenderUserId { get; set; }

    public string Body { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;

    // ── Navigation properties ─────────────────────────────────────────────────
    public Conversation Conversation { get; set; } = null!;
    public ApplicationUser Sender { get; set; } = null!;
}
