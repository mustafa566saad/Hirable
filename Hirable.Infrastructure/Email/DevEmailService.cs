using Hirable.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Hirable.Infrastructure.Email;

/// <summary>
/// Development-only email service that logs emails to the console instead of sending them.
/// This lets you click confirmation links locally without needing AWS SES credentials.
/// </summary>
public sealed class DevEmailService(ILogger<DevEmailService> logger) : IEmailService
{
    public Task SendEmailAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        // Extract the confirmation link from the HTML so it's easy to click in the terminal
        var linkStart = htmlBody.IndexOf("href=\"", StringComparison.Ordinal);
        string? link = null;
        if (linkStart >= 0)
        {
            linkStart += 6; // skip past href="
            var linkEnd = htmlBody.IndexOf('"', linkStart);
            if (linkEnd > linkStart)
                link = htmlBody[linkStart..linkEnd];
        }

        logger.LogInformation(
            """
            
            ╔══════════════════════════════════════════════════════════════════╗
            ║  📧 DEV EMAIL (not actually sent)                              ║
            ╠══════════════════════════════════════════════════════════════════╣
            ║  To:      {To}
            ║  Subject: {Subject}
            ╠══════════════════════════════════════════════════════════════════╣
            ║  🔗 Click this link to confirm:
            ║  {Link}
            ╚══════════════════════════════════════════════════════════════════╝
            """,
            to, subject, link ?? "(no link found)");

        return Task.CompletedTask;
    }
}
