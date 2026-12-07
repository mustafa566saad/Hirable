using System.Text.RegularExpressions;

namespace Hirable.Application.Common;

/// <summary>
/// URL-slug normalization shared across all command handlers.
/// Compiled regex patterns are generated at build-time (zero runtime overhead).
/// </summary>
public static partial class SlugHelper
{
    [GeneratedRegex(@"[^a-z0-9\s-]")]
    private static partial Regex InvalidCharsRegex();

    [GeneratedRegex(@"[\s-]+")]
    private static partial Regex WhitespaceRegex();

    /// <summary>
    /// Converts any string into a safe, lowercase, hyphenated URL slug.
    /// Falls back to an 8-character random identifier if the result would be empty.
    /// </summary>
    public static string Normalize(string input)
    {
        var slug = input.Trim().ToLowerInvariant();
        slug = InvalidCharsRegex().Replace(slug, "");
        slug = WhitespaceRegex().Replace(slug, "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
    }
}
