using System.Security.Cryptography;
using System.Text;
using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Commands;
using Hirable.Application.Roadmaps.Commands;
using Hirable.Core.Entities.Catalog;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Enums;
using Hirable.EF;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Hirable.IntegrationTests;

public class PlacementExamFlowTests
{
    private static ApplicationDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new ApplicationDbContext(options);
    }

    private static string HashAnswer(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim().ToLowerInvariant()));
        return Convert.ToHexStringLower(bytes);
    }

    [Fact]
    public async Task PlacementExam_PassingSkill_VerifiesSkill_AndAdvancesRoadmap()
    {
        await using var db = CreateDbContext(nameof(PlacementExam_PassingSkill_VerifiesSkill_AndAdvancesRoadmap));
        var userId = Guid.NewGuid();
        var profile = new DeveloperProfile { UserId = userId, FirstName = "Ali", LastName = "Dev" };
        db.DeveloperProfiles.Add(profile);

        var cat = new SkillCategory { Name = "Backend", SortOrder = 1 };
        db.SkillCategories.Add(cat);
        await db.SaveChangesAsync();

        var skill1 = new Skill { Name = "C#", Slug = "csharp", CategoryId = cat.Id };
        var skill2 = new Skill { Name = "SQL", Slug = "sql", CategoryId = cat.Id };
        db.Skills.AddRange(skill1, skill2);
        await db.SaveChangesAsync();

        var track = new LearningTrack { Name = "Backend", Slug = "backend", IsActive = true };
        db.LearningTracks.Add(track);
        await db.SaveChangesAsync();

        var ts1 = new TrackSkill { TrackId = track.Id, SkillId = skill1.Id, StageOrder = 1, IsMandatory = true };
        var ts2 = new TrackSkill { TrackId = track.Id, SkillId = skill2.Id, StageOrder = 2, IsMandatory = true };
        db.TrackSkills.AddRange(ts1, ts2);

        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            SkillId = skill1.Id,
            Title = "C# Placement",
            DurationMinutes = 15,
            PassingScorePercent = 70,
            TotalQuestions = 1,
            IsActive = true
        };
        db.Exams.Add(exam);

        var question = new ExamQuestion
        {
            Id = Guid.NewGuid(),
            ExamId = exam.Id,
            QuestionText = "Which keyword defines an async method?",
            QuestionType = QuestionType.MCQ,
            CorrectAnswerHash = HashAnswer("async"),
            Points = 10,
            SortOrder = 1,
            IsActive = true
        };
        db.ExamQuestions.Add(question);
        await db.SaveChangesAsync();

        var currentUser = new FakeCurrentUserService(userId);
        var cache = new FakeCacheService();

        // Enroll developer in roadmap first
        var enrollHandler = new EnrollInTrackCommandHandler(db, currentUser);
        var roadmap = await enrollHandler.Handle(new EnrollInTrackCommand(track.Id), CancellationToken.None);
        Assert.Equal("Available", roadmap.Steps[0].Status);
        Assert.Equal("Locked", roadmap.Steps[1].Status);

        // Start placement exam for skill1
        var startSessionHandler = new StartExamSessionCommandHandler(
            db, currentUser, cache, Options.Create(new ExamSettingsOptions()));
        var sender = new InlineStartExamSender(startSessionHandler);
        var placementHandler = new StartPlacementExamCommandHandler(db, currentUser, sender);

        var plan = await placementHandler.Handle(new StartPlacementExamCommand([skill1.Id]), CancellationToken.None);
        Assert.Equal(1, plan.SessionsStarted);
        var sessionId = plan.Items[0].Session!.SessionId;

        // Record correct answer & finish exam
        db.ExamAnswers.Add(new ExamAnswer
        {
            Id = Guid.NewGuid(),
            ExamSessionId = sessionId,
            QuestionId = question.Id,
            SubmittedAnswer = "async",
            IsCorrect = true,
            PointsAwarded = 10
        });
        await db.SaveChangesAsync();

        var finishHandler = new FinishExamSessionCommandHandler(db, currentUser, cache);
        var result = await finishHandler.Handle(new FinishExamSessionCommand(sessionId), CancellationToken.None);

        Assert.True(result.Passed);
        Assert.NotNull(result.Feedback);
        Assert.NotEmpty(result.Feedback!.Strengths);

        var verifiedSkill = await db.DeveloperSkills.FirstAsync(ds => ds.SkillId == skill1.Id);
        Assert.Equal(VerificationStatus.Passed, verifiedSkill.VerificationStatus);

        var updatedSteps = await db.RoadmapSteps
            .Include(rs => rs.TrackSkill)
            .OrderBy(rs => rs.TrackSkill.StageOrder)
            .ToListAsync();
        Assert.Equal(RoadmapStepStatus.Verified, updatedSteps[0].Status);
        Assert.Equal(RoadmapStepStatus.Available, updatedSteps[1].Status);
    }

    private sealed class InlineStartExamSender(StartExamSessionCommandHandler handler) : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request is StartExamSessionCommand cmd)
                return (Task<TResponse>)(object)handler.Handle(cmd, cancellationToken);

            throw new NotSupportedException();
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest
            => throw new NotSupportedException();

        public Task<object?> Send(object request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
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

    private sealed class FakeCacheService : ICacheService
    {
        public Task<string?> GetAsync(string key, CancellationToken ct = default) => Task.FromResult<string?>(null);
        public Task<string?> GetAndRemoveAsync(string key, CancellationToken ct = default) => Task.FromResult<string?>(null);
        public Task SetAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> TrySetIfNotExistsAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default) => Task.FromResult(true);
        public Task RemoveAsync(string key, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> ExistsAsync(string key, CancellationToken ct = default) => Task.FromResult(false);
    }
}
