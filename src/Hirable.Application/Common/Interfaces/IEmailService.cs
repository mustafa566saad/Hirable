namespace Hirable.Application.Common.Interfaces;

/// <summary>
/// Transactional email service abstraction (AWS SES in production).
/// </summary>
public interface IEmailService
{
    /// <summary>Sends a transactional HTML email.</summary>
    Task SendEmailAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}
