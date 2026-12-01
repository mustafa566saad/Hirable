using Hirable.Application.Common.Interfaces;

namespace Hirable.UnitTests.Fakes;

public sealed class FakeAiInterviewService : IAiInterviewService
{
    public Task<string> GenerateOpeningQuestionAsync(
        string targetRole,
        string difficultyLevel,
        IReadOnlyList<string> focusSkills,
        CancellationToken ct = default)
        => Task.FromResult($"[Fake Opening] Explain a core concept in {targetRole} ({difficultyLevel}).");

    public Task<string> GenerateFollowUpAsync(
        string targetRole,
        string difficultyLevel,
        IReadOnlyList<AiInterviewTurnInput> history,
        CancellationToken ct = default)
        => Task.FromResult($"[Fake FollowUp #{history.Count}] How would you handle edge cases or scale that?");

    public Task<AiInterviewEvaluation> EvaluateInterviewAsync(
        string targetRole,
        string difficultyLevel,
        IReadOnlyList<AiInterviewTurnInput> history,
        CancellationToken ct = default)
        => Task.FromResult(new AiInterviewEvaluation(
            OverallScore: 78,
            ReadinessLevel: "Needs Practice",
            Summary: $"Solid {targetRole} fundamentals with room to deepen production edge cases.",
            Strengths: ["Clear explanation of core concepts"],
            Weaknesses: ["Needs deeper coverage of failure modes"],
            RecommendedSteps: ["Review System Design & Caching in your roadmap"]));
}
