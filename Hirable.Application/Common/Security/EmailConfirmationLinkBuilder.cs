using Microsoft.Extensions.Configuration;
using System.Net;

namespace Hirable.Application.Common.Security;

/// <summary>
/// Builds frontend email-confirmation URLs passing verification parameters in the URL fragment
/// rather than query parameters, paired with <c>POST /api/auth/confirm-email</c>.
/// </summary>
public static class EmailConfirmationLinkBuilder
{
    public static string Build(IConfiguration configuration, Guid userId, string token)
    {
        var appUrl = (configuration["AppUrl"] ?? "http://localhost:5148").TrimEnd('/');
        var encodedToken = WebUtility.UrlEncode(token);
        return $"{appUrl}/confirm-email#userId={userId}&token={encodedToken}";
    }
}
