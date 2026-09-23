using Amazon.SimpleEmail;
using Amazon.SimpleEmail.Model;
using Hirable.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hirable.Infrastructure.Email;

/// <summary>
/// AWS SES implementation of <see cref="IEmailService"/>.
/// The <see cref="IAmazonSimpleEmailService"/> client is injected as a Singleton so its
/// underlying HTTP connection pool is reused across requests (eliminates per-request TCP handshake).
/// </summary>
public sealed class SesEmailService(
    IAmazonSimpleEmailService sesClient,
    IOptions<SesOptions> options,
    ILogger<SesEmailService> logger)
    : IEmailService
{
    private readonly SesOptions _opts = options.Value;

    /// <inheritdoc />
    public async Task SendEmailAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        var request = new SendEmailRequest
        {
            Source = _opts.FromAddress,
            Destination = new Destination { ToAddresses = [to] },
            Message = new Message
            {
                Subject = new Content(subject),
                Body = new Body
                {
                    Html = new Content { Charset = "UTF-8", Data = htmlBody }
                }
            }
        };

        try
        {
            await sesClient.SendEmailAsync(request, ct);
            logger.LogInformation("Email sent to {To}, subject: {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email to {To}", to);
            throw;
        }
    }
}

/// <summary>Configuration options for AWS SES, bound from appsettings.json "Ses" section.</summary>
public sealed class SesOptions
{
    public const string SectionName = "Ses";

    /// <summary>Verified sender email address in SES.</summary>
    public string FromAddress { get; init; } = string.Empty;

    /// <summary>AWS region where SES is configured (e.g. "us-east-1").</summary>
    public string Region { get; init; } = "us-east-1";
}
