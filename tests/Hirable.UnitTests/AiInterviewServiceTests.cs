using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Interfaces;
using Hirable.Infrastructure.AI;
using Hirable.UnitTests.Fakes;
using Xunit;

namespace Hirable.UnitTests;

public class AiInterviewServiceTests
{
    [Fact]
    public void MockInterviewSettings_DefaultsMatchV1CostControls()
    {
        var settings = new MockInterviewSettingsOptions();

        Assert.Equal(3, settings.MonthlyFreeQuota);
        Assert.Equal(6, settings.MaxTurnsPerSession);
        Assert.Equal(600, settings.MaxOutputTokens);
    }

    [Fact]
    public async Task FakeAiInterviewService_CompletesFullCycle()
    {
        IAiInterviewService service = new FakeAiInterviewService();

        var opening = await service.GenerateOpeningQuestionAsync("Backend Developer", "Junior", ["C#", "SQL"]);
        Assert.Contains("Backend Developer", opening);

        var followUp = await service.GenerateFollowUpAsync(
            "Backend Developer",
            "Junior",
            [new AiInterviewTurnInput("Interviewer", opening), new AiInterviewTurnInput("Candidate", "I use async/await.")]);
        Assert.Contains("FollowUp", followUp);

        var evaluation = await service.EvaluateInterviewAsync(
            "Backend Developer",
            "Junior",
            [new AiInterviewTurnInput("Interviewer", opening), new AiInterviewTurnInput("Candidate", "I use async/await.")]);

        Assert.InRange(evaluation.OverallScore, 0, 100);
        Assert.NotEmpty(evaluation.Strengths);
        Assert.NotEmpty(evaluation.Weaknesses);
        Assert.NotEmpty(evaluation.RecommendedSteps);
    }

    [Fact]
    public void ParseEvaluation_OversizedReadinessAndNullSummary_NormalizesSafely()
    {
        var oversized = new string('X', 250);
        var json = $$$"""{"overallScore": 140, "readinessLevel": "{{{oversized}}}", "summary": null}""";

        var eval = GeminiAiInterviewService.ParseEvaluation(json);

        Assert.Equal(100, eval.OverallScore);
        Assert.Equal("Strong", eval.ReadinessLevel);
        Assert.True(eval.ReadinessLevel.Length <= 100);
        Assert.False(string.IsNullOrWhiteSpace(eval.Summary));
        Assert.NotNull(eval.Strengths);
        Assert.NotNull(eval.Weaknesses);
        Assert.NotNull(eval.RecommendedSteps);
    }
}
