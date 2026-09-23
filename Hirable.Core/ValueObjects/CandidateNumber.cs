namespace Hirable.Core.ValueObjects;

/// <summary>
/// Opaque, anonymous identifier assigned to every developer.
/// Exposed to HR users in search results instead of personal details.
/// Format: 32-character hex string (GUID without dashes), prefixed with "DEV-".
/// </summary>
public sealed record CandidateNumber
{
    public string Value { get; }

    public CandidateNumber(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("CandidateNumber cannot be empty.", nameof(value));

        Value = value;
    }

    /// <summary>Generates a new unique CandidateNumber.</summary>
    public static CandidateNumber New() =>
        new($"DEV-{Guid.NewGuid():N}".ToUpperInvariant());

    public override string ToString() => Value;

    public static implicit operator string(CandidateNumber cn) => cn.Value;
}
