using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.MockInterviews.Commands;
using Hirable.Application.MockInterviews.Queries;
using Hirable.Core.Entities.Developer;
using Hirable.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Hirable.IntegrationTests;

public class MockInterviewFlowTests
{
    private static ApplicationDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task FullMockInterviewFlow_PersistsSessionMessagesReportAndHistory()
    {
        await using var db = CreateDbContext(nameof(FullMockInterviewFlow_PersistsSessionMessagesReportAndHistory));
        var userId = Guid.NewGuid();
        db.DeveloperProfiles.Add(new DeveloperProfile
        {
            UserId = userId,
            FirstName = "Sara",
            LastName = "Dev"
        });
        await db.SaveChangesAsync();

        var currentUser = new FakeCurrentUserService(userId);
        var aiService = new FakeAiInterviewService();
        var settings = Options.Create(new MockInterviewSettingsOptions
        {
            MonthlyFreeQuota = 3,
            MaxTurnsPerSession = 6,
            MaxOutputTokens = 600
        });

        var startHandler = new StartMockInterviewCommandHandler(db, currentUser, aiService, settings);
        var session = await startHandler.Handle(
            new StartMockInterviewCommand(TargetRole: "Backend Developer", DifficultyLevel: "Junior"),
            CancellationToken.None);

        Assert.Single(session.Messages);
        Assert.Equal("InProgress", session.Status);

        var sendHandler = new SendInterviewMessageCommandHandler(db, currentUser, aiService);
        var turn1 = await sendHandler.Handle(
            new SendInterviewMessageCommand(session.SessionId, "Dependency injection decouples abstractions from implementations."),
            CancellationToken.None);

        Assert.Equal(1, turn1.TurnCount);
        Assert.True(turn1.CanContinue);
        Assert.NotNull(turn1.InterviewerMessage);

        var finishHandler = new FinishMockInterviewCommandHandler(db, currentUser, aiService);
        var report = await finishHandler.Handle(new FinishMockInterviewCommand(session.SessionId), CancellationToken.None);

        Assert.Equal(82, report.OverallScore);
        Assert.Equal("Job Ready", report.ReadinessLevel);
        Assert.NotEmpty(report.Strengths);
        Assert.NotEmpty(report.Weaknesses);

        var reportQuery = new GetMockInterviewReportQueryHandler(db, currentUser);
        var fetchedReport = await reportQuery.Handle(new GetMockInterviewReportQuery(session.SessionId), CancellationToken.None);
        Assert.Equal(report.OverallScore, fetchedReport.OverallScore);

        var historyQuery = new GetMockInterviewHistoryQueryHandler(db, currentUser);
        var history = await historyQuery.Handle(new GetMockInterviewHistoryQuery(), CancellationToken.None);
        Assert.Single(history);
        Assert.Equal("Completed", history[0].Status);
        Assert.Equal(82, history[0].OverallScore);
    }

    [Fact]
    public async Task StartMockInterview_ExceedingMonthlyQuota_ThrowsBusinessRuleException()
    {
        await using var db = CreateDbContext(nameof(StartMockInterview_ExceedingMonthlyQuota_ThrowsBusinessRuleException));
        var userId = Guid.NewGuid();
        db.DeveloperProfiles.Add(new DeveloperProfile
        {
            UserId = userId,
            FirstName = "Omar",
            LastName = "Dev"
        });
        await db.SaveChangesAsync();

        var currentUser = new FakeCurrentUserService(userId);
        var aiService = new FakeAiInterviewService();
        var settings = Options.Create(new MockInterviewSettingsOptions { MonthlyFreeQuota = 2 });

        var startHandler = new StartMockInterviewCommandHandler(db, currentUser, aiService, settings);

        await startHandler.Handle(new StartMockInterviewCommand(TargetRole: "AI Engineer"), CancellationToken.None);
        await startHandler.Handle(new StartMockInterviewCommand(TargetRole: "AI Engineer"), CancellationToken.None);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => startHandler.Handle(new StartMockInterviewCommand(TargetRole: "AI Engineer"), CancellationToken.None));
    }

    private sealed class FakeCurrentUserService(Guid userId) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public string? Email => "dev@hirable.io";
        public bool EmailConfirmed => true;
        public IReadOnlyList<string> Roles => ["Developer"];
        public bool IsAuthenticated => true;
        public bool IsInRole(string role) => Roles.Contains(role);
    }

    private sealed class FakeAiInterviewService : IAiInterviewService
    {
        public Task<string> GenerateOpeningQuestionAsync(
            string targetRole, string difficultyLevel, IReadOnlyList<string> focusSkills, CancellationToken ct = default)
            => Task.FromResult($"Opening question for {targetRole} ({difficultyLevel}).");

        public Task<string> GenerateFollowUpAsync(
            string targetRole, string difficultyLevel, IReadOnlyList<AiInterviewTurnInput> history, CancellationToken ct = default)
            => Task.FromResult("Follow-up question: how do you test that in isolation?");

        public Task<AiInterviewEvaluation> EvaluateInterviewAsync(
            string targetRole, string difficultyLevel, IReadOnlyList<AiInterviewTurnInput> history, CancellationToken ct = default)
            => Task.FromResult(new AiInterviewEvaluation(
                OverallScore: 82,
                ReadinessLevel: "Job Ready",
                Summary: "Strong understanding of core backend concepts.",
                Strengths: ["Clear explanation of DI"],
                Weaknesses: ["Add more concrete production examples"],
                RecommendedSteps: ["Caching (CDN & Redis)"]));
    }
}
