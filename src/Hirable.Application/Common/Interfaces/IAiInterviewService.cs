namespace Hirable.Application.Common.Interfaces;

public sealed record AiInterviewTurnInput(string Role, string Content);

public sealed record AiInterviewEvaluation(
    int OverallScore,
    string ReadinessLevel,
    string Summary,
    List<string> Strengths,
    List<string> Weaknesses,
    List<string> RecommendedSteps);

/// <summary>
/// Abstraction over the AI interview provider (Gemini in production, Fake in tests).
/// </summary>
public interface IAiInterviewService
{
    Task<string> GenerateOpeningQuestionAsync(
        string targetRole,
        string difficultyLevel,
        IReadOnlyList<string> focusSkills,
        CancellationToken ct = default);

    Task<string> GenerateFollowUpAsync(
        string targetRole,
        string difficultyLevel,
        IReadOnlyList<AiInterviewTurnInput> history,
        CancellationToken ct = default);

    Task<AiInterviewEvaluation> EvaluateInterviewAsync(
        string targetRole,
        string difficultyLevel,
        IReadOnlyList<AiInterviewTurnInput> history,
        CancellationToken ct = default);
}
