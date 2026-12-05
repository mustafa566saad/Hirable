using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Commands;
using Hirable.Application.Exams.Queries;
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

public class ExamSecurityIntegrationTests
{
    private static ApplicationDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new ApplicationDbContext(options);
    }

    private static string HashAnswer(Guid questionId, string value)
    {
        var normalized = $"{questionId:N}:{value.Trim().ToLowerInvariant()}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexStringLower(bytes);
    }

    private static async Task<(Guid UserId, DeveloperProfile Profile, Skill Skill, Exam Exam, List<ExamQuestion> Questions)> SeedExamAsync(
        ApplicationDbContext db,
        int questionCount = 5,
        int totalQuestions = 3,
        int passingPercent = 70,
        bool skillActive = true,
        bool examActive = true)
    {
        var userId = Guid.NewGuid();
        var profile = new DeveloperProfile { UserId = userId, FirstName = "Dev", LastName = "User" };
        db.DeveloperProfiles.Add(profile);

        var cat = new SkillCategory { Name = $"Cat-{Guid.NewGuid():N}", SortOrder = 1 };
        db.SkillCategories.Add(cat);
        await db.SaveChangesAsync();

        var skill = new Skill { Name = "C#", Slug = $"csharp-{Guid.NewGuid():N}", CategoryId = cat.Id, IsActive = skillActive };
        db.Skills.Add(skill);
        await db.SaveChangesAsync();

        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            Title = "Security Test Exam",
            DurationMinutes = 30,
            PassingScorePercent = passingPercent,
            TotalQuestions = totalQuestions,
            IsActive = examActive
        };
        db.Exams.Add(exam);

        var questions = new List<ExamQuestion>();
        for (var i = 0; i < questionCount; i++)
        {
            var qId = Guid.NewGuid();
            var q = new ExamQuestion
            {
                Id = qId,
                ExamId = exam.Id,
                QuestionText = $"Question {i + 1}",
                QuestionType = QuestionType.MCQ,
                CorrectAnswerHash = HashAnswer(qId, "correct"),
                Points = 10,
                SortOrder = i + 1,
                IsActive = true
            };
            questions.Add(q);
            db.ExamQuestions.Add(q);
        }

        await db.SaveChangesAsync();
        return (userId, profile, skill, exam, questions);
    }

    [Fact]
    public async Task GetSessionResult_WhileInProgress_IsBlocked_PreventingLiveOracle()
    {
        await using var db = CreateDbContext(nameof(GetSessionResult_WhileInProgress_IsBlocked_PreventingLiveOracle));
        var (userId, _, _, exam, _) = await SeedExamAsync(db, questionCount: 2, totalQuestions: 2);
        var currentUser = new FakeCurrentUserService(userId);
        var cache = new AtomicCacheService();

        var startHandler = new StartExamSessionCommandHandler(db, currentUser, cache, Options.Create(new ExamSettingsOptions()));
        var init = await startHandler.Handle(new StartExamSessionCommand(exam.Id), CancellationToken.None);

        var submitHandler = new SubmitAnswerCommandHandler(db, currentUser);
        await submitHandler.Handle(new SubmitAnswerCommand(init.SessionId, init.Questions[0].Id, "wrong"), CancellationToken.None);

        var resultHandler = new GetSessionResultQueryHandler(db, currentUser);
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => resultHandler.Handle(new GetSessionResultQuery(init.SessionId), CancellationToken.None));
    }

    [Fact]
    public async Task FinishExamSession_SingleAnsweredOutOfThree_UsesAllAssignedQuestionsDenominator()
    {
        await using var db = CreateDbContext(nameof(FinishExamSession_SingleAnsweredOutOfThree_UsesAllAssignedQuestionsDenominator));
        var (userId, _, _, exam, _) = await SeedExamAsync(db, questionCount: 3, totalQuestions: 3, passingPercent: 70);
        var currentUser = new FakeCurrentUserService(userId);
        var cache = new AtomicCacheService();

        var startHandler = new StartExamSessionCommandHandler(db, currentUser, cache, Options.Create(new ExamSettingsOptions()));
        var init = await startHandler.Handle(new StartExamSessionCommand(exam.Id), CancellationToken.None);

        var submitHandler = new SubmitAnswerCommandHandler(db, currentUser);
        await submitHandler.Handle(new SubmitAnswerCommand(init.SessionId, init.Questions[0].Id, "correct"), CancellationToken.None);

        var finishHandler = new FinishExamSessionCommandHandler(db, currentUser, cache);
        var result = await finishHandler.Handle(new FinishExamSessionCommand(init.SessionId), CancellationToken.None);

        // 10 out of 30 points = 33%, must NOT be 100% and must fail (< 70%)
        Assert.Equal(33, result.ScorePercent);
        Assert.False(result.Passed);
    }

    [Fact]
    public async Task FinishExamSession_TerminatedOrExpiredSession_CannotBeGradedOrPassed()
    {
        await using var db = CreateDbContext(nameof(FinishExamSession_TerminatedOrExpiredSession_CannotBeGradedOrPassed));
        var (userId, profile, _, exam, questions) = await SeedExamAsync(db, questionCount: 1, totalQuestions: 1);
        var currentUser = new FakeCurrentUserService(userId);
        var cache = new AtomicCacheService();

        var terminated = new ExamSession
        {
            Id = Guid.NewGuid(),
            DeveloperProfileId = profile.Id,
            ExamId = exam.Id,
            Status = ExamSessionStatus.Terminated,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            FinishedAt = DateTimeOffset.UtcNow,
            TerminationReason = "Anti-cheat violation",
            AssignedQuestionIdsJson = $"[\"{questions[0].Id}\"]"
        };
        db.ExamSessions.Add(terminated);
        db.ExamAnswers.Add(new ExamAnswer
        {
            Id = Guid.NewGuid(),
            ExamSessionId = terminated.Id,
            QuestionId = questions[0].Id,
            SubmittedAnswer = "correct",
            IsCorrect = true,
            PointsAwarded = 10
        });

        var expired = new ExamSession
        {
            Id = Guid.NewGuid(),
            DeveloperProfileId = profile.Id,
            ExamId = exam.Id,
            Status = ExamSessionStatus.Expired,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-40),
            FinishedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
            AssignedQuestionIdsJson = $"[\"{questions[0].Id}\"]"
        };
        db.ExamSessions.Add(expired);
        await db.SaveChangesAsync();

        var finishHandler = new FinishExamSessionCommandHandler(db, currentUser, cache);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => finishHandler.Handle(new FinishExamSessionCommand(terminated.Id), CancellationToken.None));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => finishHandler.Handle(new FinishExamSessionCommand(expired.Id), CancellationToken.None));

        Assert.Empty(await db.DeveloperSkills.ToListAsync());
    }

    [Fact]
    public async Task StartExamSession_Resume_ReturnsSameAssignedSubset_AndRejectsUnassignedQuestionSubmission()
    {
        await using var db = CreateDbContext(nameof(StartExamSession_Resume_ReturnsSameAssignedSubset_AndRejectsUnassignedQuestionSubmission));
        var (userId, _, _, exam, questions) = await SeedExamAsync(db, questionCount: 6, totalQuestions: 2);
        var currentUser = new FakeCurrentUserService(userId);
        var cache = new AtomicCacheService();

        var startHandler = new StartExamSessionCommandHandler(db, currentUser, cache, Options.Create(new ExamSettingsOptions()));
        var first = await startHandler.Handle(new StartExamSessionCommand(exam.Id), CancellationToken.None);
        var resumed = await startHandler.Handle(new StartExamSessionCommand(exam.Id), CancellationToken.None);

        Assert.Equal(2, first.Questions.Count);
        Assert.Equal(first.Questions.Select(q => q.Id), resumed.Questions.Select(q => q.Id));

        var assignedIds = first.Questions.Select(q => q.Id).ToHashSet();
        var unassignedQuestion = questions.First(q => !assignedIds.Contains(q.Id));

        var submitHandler = new SubmitAnswerCommandHandler(db, currentUser);
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => submitHandler.Handle(new SubmitAnswerCommand(first.SessionId, unassignedQuestion.Id, "correct"), CancellationToken.None));
    }

    [Fact]
    public async Task SubmitAnswer_DeactivatedQuestion_AndOversizedAnswer_AreRejected()
    {
        await using var db = CreateDbContext(nameof(SubmitAnswer_DeactivatedQuestion_AndOversizedAnswer_AreRejected));
        var (userId, _, _, exam, questions) = await SeedExamAsync(db, questionCount: 2, totalQuestions: 2);
        var currentUser = new FakeCurrentUserService(userId);
        var cache = new AtomicCacheService();

        var startHandler = new StartExamSessionCommandHandler(db, currentUser, cache, Options.Create(new ExamSettingsOptions()));
        var init = await startHandler.Handle(new StartExamSessionCommand(exam.Id), CancellationToken.None);

        // Deactivate assigned question
        var targetQ = questions.First(q => q.Id == init.Questions[0].Id);
        targetQ.IsActive = false;
        await db.SaveChangesAsync();

        var submitHandler = new SubmitAnswerCommandHandler(db, currentUser);
        await Assert.ThrowsAsync<NotFoundException>(
            () => submitHandler.Handle(new SubmitAnswerCommand(init.SessionId, targetQ.Id, "correct"), CancellationToken.None));

        var validator = new SubmitAnswerCommandValidator();
        var validationResult = validator.Validate(new SubmitAnswerCommand(init.SessionId, targetQ.Id, new string('a', 10_001)));
        Assert.False(validationResult.IsValid);
    }

    [Fact]
    public async Task InactiveSkillOrDeactivatedExam_BlocksPlacementStartResumeAndFinish()
    {
        await using var db = CreateDbContext(nameof(InactiveSkillOrDeactivatedExam_BlocksPlacementStartResumeAndFinish));
        var (userId, _, skill, exam, _) = await SeedExamAsync(db, questionCount: 2, totalQuestions: 2, skillActive: true, examActive: true);
        var currentUser = new FakeCurrentUserService(userId);
        var cache = new AtomicCacheService();

        // Inactive skill blocks StartPlacementExamCommand and StartExamSessionCommand
        skill.IsActive = false;
        await db.SaveChangesAsync();

        var startHandler = new StartExamSessionCommandHandler(db, currentUser, cache, Options.Create(new ExamSettingsOptions()));
        await Assert.ThrowsAsync<NotFoundException>(
            () => startHandler.Handle(new StartExamSessionCommand(exam.Id), CancellationToken.None));

        var placementHandler = new StartPlacementExamCommandHandler(db, currentUser, new NoopSender());
        await Assert.ThrowsAsync<NotFoundException>(
            () => placementHandler.Handle(new StartPlacementExamCommand([skill.Id]), CancellationToken.None));

        // UpdateExamCommand refuses reactivating an exam under an inactive skill
        var updateHandler = new UpdateExamCommandHandler(db);
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => updateHandler.Handle(new UpdateExamCommand(exam.Id, exam.Title, IsActive: true), CancellationToken.None));

        // Reactivate skill, start session, then deactivate exam -> in-flight session is Terminated
        skill.IsActive = true;
        await db.SaveChangesAsync();

        var init = await startHandler.Handle(new StartExamSessionCommand(exam.Id), CancellationToken.None);
        await updateHandler.Handle(new UpdateExamCommand(exam.Id, exam.Title, IsActive: false), CancellationToken.None);

        var session = await db.ExamSessions.FirstAsync(s => s.Id == init.SessionId);
        Assert.Equal(ExamSessionStatus.Terminated, session.Status);

        var submitHandler = new SubmitAnswerCommandHandler(db, currentUser);
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => submitHandler.Handle(new SubmitAnswerCommand(init.SessionId, init.Questions[0].Id, "correct"), CancellationToken.None));
    }

    [Fact]
    public async Task StartExamSession_ConcurrentLock_BlocksParallelStartRaces()
    {
        var dbName = nameof(StartExamSession_ConcurrentLock_BlocksParallelStartRaces);
        await using var setupDb = CreateDbContext(dbName);
        var (userId, _, _, exam, _) = await SeedExamAsync(setupDb, questionCount: 2, totalQuestions: 2);
        var currentUser = new FakeCurrentUserService(userId);
        var cache = new BlockingFirstLockCache();

        var handler1 = new StartExamSessionCommandHandler(CreateDbContext(dbName), currentUser, cache, Options.Create(new ExamSettingsOptions()));
        var handler2 = new StartExamSessionCommandHandler(CreateDbContext(dbName), currentUser, cache, Options.Create(new ExamSettingsOptions()));

        // Hold lock open manually to simulate simultaneous inflight start request
        await cache.TrySetIfNotExistsAsync($"exam:start-lock:{setupDb.DeveloperProfiles.First().Id}:{exam.Id}", "1", TimeSpan.FromSeconds(15));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => handler2.Handle(new StartExamSessionCommand(exam.Id), CancellationToken.None));

        // Once lock releases, start succeeds normally
        await cache.RemoveAsync($"exam:start-lock:{setupDb.DeveloperProfiles.First().Id}:{exam.Id}");
        var init = await handler1.Handle(new StartExamSessionCommand(exam.Id), CancellationToken.None);
        Assert.Equal(2, init.Questions.Count);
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

    private sealed class AtomicCacheService : ICacheService
    {
        private readonly ConcurrentDictionary<string, string> _store = new();
        public Task<string?> GetAsync(string key, CancellationToken ct = default)
            => Task.FromResult(_store.TryGetValue(key, out var v) ? v : null);
        public Task<string?> GetAndRemoveAsync(string key, CancellationToken ct = default)
            => Task.FromResult(_store.TryRemove(key, out var v) ? v : null);
        public Task SetAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default)
        {
            _store[key] = value;
            return Task.CompletedTask;
        }
        public Task<bool> TrySetIfNotExistsAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default)
            => Task.FromResult(_store.TryAdd(key, value));
        public Task RemoveAsync(string key, CancellationToken ct = default)
        {
            _store.TryRemove(key, out _);
            return Task.CompletedTask;
        }
        public Task<bool> ExistsAsync(string key, CancellationToken ct = default)
            => Task.FromResult(_store.ContainsKey(key));
    }

    private sealed class BlockingFirstLockCache : ICacheService
    {
        private readonly ConcurrentDictionary<string, string> _store = new();
        public Task<string?> GetAsync(string key, CancellationToken ct = default) => Task.FromResult<string?>(null);
        public Task<string?> GetAndRemoveAsync(string key, CancellationToken ct = default) => Task.FromResult<string?>(null);
        public Task SetAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> TrySetIfNotExistsAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default)
            => Task.FromResult(_store.TryAdd(key, value));
        public Task RemoveAsync(string key, CancellationToken ct = default)
        {
            _store.TryRemove(key, out _);
            return Task.CompletedTask;
        }
        public Task<bool> ExistsAsync(string key, CancellationToken ct = default)
            => Task.FromResult(_store.ContainsKey(key));
    }

    private sealed class NoopSender : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
