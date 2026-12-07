using System.Security.Cryptography;
using System.Text;

namespace Hirable.Application.Common.Security;

/// <summary>
/// Utility to compute deterministic SHA-256 hashes of answers so correct answers are never stored in plaintext.
/// A per-question salt (the question ID) is mixed in to prevent pre-computation rainbow table attacks
/// against common short answers such as "A", "B", "True", "42", etc.
/// </summary>
public static class AnswerHasher
{
    /// <summary>
    /// Hashes <paramref name="answer"/> for a specific question.
    /// The question ID is used as a salt so identical answers produce different hashes per question.
    /// </summary>
    public static string Hash(string? answer, Guid questionId)
    {
        if (string.IsNullOrWhiteSpace(answer))
            return string.Empty;

        var normalized  = answer.Trim().ToLowerInvariant();
        var saltedInput = $"{questionId:N}:{normalized}";
        var bytes       = SHA256.HashData(Encoding.UTF8.GetBytes(saltedInput));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>
    /// Returns true when <paramref name="submittedAnswer"/> matches <paramref name="expectedHash"/>
    /// for the given <paramref name="questionId"/>.
    /// </summary>
    public static bool Verify(string? submittedAnswer, string? expectedHash, Guid questionId)
    {
        if (string.IsNullOrWhiteSpace(submittedAnswer) || string.IsNullOrWhiteSpace(expectedHash))
            return false;

        var submittedHash = Hash(submittedAnswer, questionId);
        // Use Ordinal comparison — both sides are already lowercase hex strings
        return string.Equals(submittedHash, expectedHash.Trim().ToLowerInvariant(), StringComparison.Ordinal);
    }
}
