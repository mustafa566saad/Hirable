using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Interfaces;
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
}
