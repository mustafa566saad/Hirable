using System.Text.Json;

namespace Hirable.Application.Exams.Policies;

/// <summary>
/// Serializes and parses the list of question IDs assigned to an <see cref="Core.Entities.Exam.ExamSession"/>
/// so session resume, answer validation, and grading use the exact same question subset.
/// </summary>
public static class SessionQuestionHelper
{
    public static string SerializeQuestionIds(IEnumerable<Guid> questionIds)
        => JsonSerializer.Serialize(questionIds.ToList());

    public static IReadOnlyList<Guid>? ParseAssignedQuestionIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            var ids = JsonSerializer.Deserialize<List<Guid>>(json);
            return ids is { Count: > 0 } ? ids : null;
        }
        catch
        {
            return null;
        }
    }
}
