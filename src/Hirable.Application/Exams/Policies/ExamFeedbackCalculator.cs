using Hirable.Application.Exams.Dtos;

namespace Hirable.Application.Exams.Policies;

/// <summary>
/// Builds structured Strengths, Weaknesses, and Recommendations feedback from graded exam questions.
/// </summary>
public static class ExamFeedbackCalculator
{
    public static ExamFeedbackDto Build(
        string skillName,
        int scorePercent,
        int passingScorePercent,
        IReadOnlyCollection<QuestionResultDto> questions)
    {
        var strengths = new List<string>();
        var weaknesses = new List<string>();
        var recommendations = new List<string>();

        if (questions.Count == 0)
        {
            weaknesses.Add("No questions were answered in this session.");
            recommendations.Add($"Review {skillName} fundamentals in your roadmap before attempting the exam again.");
            return new ExamFeedbackDto(strengths, weaknesses, recommendations);
        }

        if (scorePercent >= passingScorePercent)
        {
            strengths.Add($"Passed {skillName} with {scorePercent}% (required: {passingScorePercent}%).");
        }

        foreach (var q in questions.Where(q => q.IsCorrect).Take(5))
        {
            strengths.Add($"Correct: {Truncate(q.QuestionText, 100)}");
        }

        var missed = questions.Where(q => !q.IsCorrect).ToList();
        foreach (var q in missed.Take(5))
        {
            var detail = !string.IsNullOrWhiteSpace(q.Explanation)
                ? $"{Truncate(q.QuestionText, 80)} — {Truncate(q.Explanation, 100)}"
                : Truncate(q.QuestionText, 120);
            weaknesses.Add($"Needs review: {detail}");
        }

        if (missed.Count > 0)
        {
            recommendations.Add($"Review the {missed.Count} missed concept(s) in {skillName} using the roadmap resources.");
        }
        else
        {
            recommendations.Add($"Strong mastery of {skillName}. Proceed to the next roadmap step or practice with an AI Mock Interview.");
        }

        return new ExamFeedbackDto(strengths, weaknesses, recommendations);
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : string.Concat(value.AsSpan(0, maxLength - 3), "...");
}
