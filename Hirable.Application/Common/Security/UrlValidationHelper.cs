namespace Hirable.Application.Common.Security;

/// <summary>
/// Shared URI validation helper permitting only absolute http/https URLs
/// and rejecting dangerous schemes such as javascript:, data:, vbscript:, or file:.
/// </summary>
public static class UrlValidationHelper
{
    public static bool IsValidHttpUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
