using Hirable.Application.Exams.Dtos;
using Hirable.Application.Exams.Policies;
using Xunit;

namespace Hirable.UnitTests;

public class ExamFeedbackTests
{
    [Fact]
    public void Build_AllCorrect_ReturnsStrengthsAndAdvancementRecommendation()
    {
        var questions = new List<QuestionResultDto>
        {
            new(Guid.NewGuid(), "What is dependency injection?", "Inversion of control", true, 10, 10, null),
            new(Guid.NewGuid(), "What is middleware?", "Pipeline component", true, 10, 10, null)
        };

        var feedback = ExamFeedbackCalculator.Build("ASP.NET Core", 100, 70, questions);

        Assert.Equal(3, feedback.Strengths.Count);
        Assert.Empty(feedback.Weaknesses);
        Assert.Contains(feedback.Recommendations, r => r.Contains("Proceed"));
    }

    [Fact]
    public void Build_WithMissedQuestions_PopulatesWeaknessesAndReviewRecommendation()
    {
        var questions = new List<QuestionResultDto>
        {
            new(Guid.NewGuid(), "What is EF Core?", "ORM", true, 10, 10, null),
            new(Guid.NewGuid(), "Explain AsNoTracking", "Tracks entities", false, 0, 10, "AsNoTracking disables change tracking for read-only queries.")
        };

        var feedback = ExamFeedbackCalculator.Build("ASP.NET Core", 50, 70, questions);

        Assert.Single(feedback.Strengths);
        Assert.Single(feedback.Weaknesses);
        Assert.Contains("Explain AsNoTracking", feedback.Weaknesses[0]);
        Assert.Contains("AsNoTracking disables change tracking", feedback.Weaknesses[0]);
        Assert.Contains(feedback.Recommendations, r => r.Contains("Review the 1 missed concept"));
    }

    [Fact]
    public void Build_NoQuestions_ReturnsEmptySessionWarning()
    {
        var feedback = ExamFeedbackCalculator.Build("C#", 0, 70, []);

        Assert.Empty(feedback.Strengths);
        Assert.Single(feedback.Weaknesses);
        Assert.Contains("No questions were answered", feedback.Weaknesses[0]);
    }
}
