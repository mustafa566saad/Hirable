using Hirable.Core.Entities.Company;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Messaging;
using Hirable.Core.Entities.System;
using Microsoft.AspNetCore.Identity;

namespace Hirable.Core.Entities.Identity;

/// <summary>
/// Extends ASP.NET Core Identity user with domain-specific fields.
/// Authentication record only — PII lives in DeveloperProfile / CompanyProfile.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastLoginAt { get; set; }

    // Navigation properties
    public DeveloperProfile? DeveloperProfile { get; set; }
    public CompanyProfile? CompanyProfile { get; set; }
    public ICollection<Notification> Notifications { get; set; } = [];
    public ICollection<AdminAuditLog> AdminAuditLogs { get; set; } = [];
}
