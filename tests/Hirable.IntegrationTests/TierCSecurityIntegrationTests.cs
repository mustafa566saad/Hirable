using System.Collections.Concurrent;
using Hirable.Application.Auth.Commands;
using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Commands;
using Hirable.Application.MockInterviews.Commands;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Identity;
using Hirable.Core.Enums;
using Hirable.EF;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Hirable.IntegrationTests;

public class TierCSecurityIntegrationTests
{
    private static ApplicationDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task UnconfirmedEmail_CannotStartMockInterviewOrExamSession()
    {
        await using var db = CreateDbContext(nameof(UnconfirmedEmail_CannotStartMockInterviewOrExamSession));
        var userId = Guid.NewGuid();
        db.DeveloperProfiles.Add(new DeveloperProfile { UserId = userId, FirstName = "Un", LastName = "Verified" });
        await db.SaveChangesAsync();

        var unconfirmedUser = new FakeCurrentUser(userId, emailConfirmed: false);
        var mockHandler = new StartMockInterviewCommandHandler(
            db, unconfirmedUser, new FakeAiService(), Options.Create(new MockInterviewSettingsOptions()));
        var examHandler = new StartExamSessionCommandHandler(
            db, unconfirmedUser, new InMemoryCache(), Options.Create(new ExamSettingsOptions()));

        await Assert.ThrowsAsync<ForbiddenException>(
            () => mockHandler.Handle(new StartMockInterviewCommand(), CancellationToken.None));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => examHandler.Handle(new StartExamSessionCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task StartMockInterview_ConcurrentLockAndAiFailure_ProtectsQuota()
    {
        await using var db = CreateDbContext(nameof(StartMockInterview_ConcurrentLockAndAiFailure_ProtectsQuota));
        var userId = Guid.NewGuid();
        var profile = new DeveloperProfile { UserId = userId, FirstName = "A", LastName = "B" };
        db.DeveloperProfiles.Add(profile);
        await db.SaveChangesAsync();

        var user = new FakeCurrentUser(userId, emailConfirmed: true);
        var cache = new InMemoryCache();
        var settings = Options.Create(new MockInterviewSettingsOptions { MonthlyFreeQuota = 3 });

        // Simulate held start-lock
        await cache.TrySetIfNotExistsAsync($"mock-interview:start-lock:{profile.Id}", "1", TimeSpan.FromSeconds(15));
        var handler = new StartMockInterviewCommandHandler(db, user, new FakeAiService(), settings, cache);
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => handler.Handle(new StartMockInterviewCommand(TargetRole: "Backend"), CancellationToken.None));

        // Release lock, simulate Gemini failure -> reserved session is rolled back
        await cache.RemoveAsync($"mock-interview:start-lock:{profile.Id}");
        var failingHandler = new StartMockInterviewCommandHandler(db, user, new ThrowingAiService(), settings, cache);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => failingHandler.Handle(new StartMockInterviewCommand(TargetRole: "Backend"), CancellationToken.None));

        Assert.Empty(await db.MockInterviewSessions.ToListAsync());
    }

    [Fact]
    public async Task FinishMockInterview_ConcurrentEvaluatingState_PreventsDuplicateGeminiCalls()
    {
        await using var db = CreateDbContext(nameof(FinishMockInterview_ConcurrentEvaluatingState_PreventsDuplicateGeminiCalls));
        var userId = Guid.NewGuid();
        var profile = new DeveloperProfile { UserId = userId, FirstName = "A", LastName = "B" };
        db.DeveloperProfiles.Add(profile);
        await db.SaveChangesAsync();

        var user = new FakeCurrentUser(userId, emailConfirmed: true);
        var ai = new FakeAiService();
        var startHandler = new StartMockInterviewCommandHandler(
            db, user, ai, Options.Create(new MockInterviewSettingsOptions()));
        var started = await startHandler.Handle(new StartMockInterviewCommand(TargetRole: "Backend"), CancellationToken.None);

        // Simulate session already claimed as Evaluating by an in-flight request
        var session = await db.MockInterviewSessions.FirstAsync(s => s.Id == started.SessionId);
        session.Status = MockInterviewStatus.Evaluating;
        await db.SaveChangesAsync();

        var finishHandler = new FinishMockInterviewCommandHandler(db, user, ai);
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => finishHandler.Handle(new FinishMockInterviewCommand(started.SessionId), CancellationToken.None));
        Assert.Equal(0, ai.EvaluateCalls);

        // If Gemini fails from InProgress, Status reverts cleanly to InProgress
        session.Status = MockInterviewStatus.InProgress;
        await db.SaveChangesAsync();
        var failingFinish = new FinishMockInterviewCommandHandler(db, user, new ThrowingAiService());
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => failingFinish.Handle(new FinishMockInterviewCommand(started.SessionId), CancellationToken.None));

        var reloaded = await db.MockInterviewSessions.FirstAsync(s => s.Id == started.SessionId);
        Assert.Equal(MockInterviewStatus.InProgress, reloaded.Status);
    }

    [Fact]
    public async Task RegisterDeveloper_AntiEnumeration_AndResendCooldown_ThrottleSes()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(nameof(RegisterDeveloper_AntiEnumeration_AndResendCooldown_ThrottleSes)));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddIdentityCore<ApplicationUser>(o => o.User.RequireUniqueEmail = true)
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        await using var sp = services.BuildServiceProvider();
        await sp.SeedRolesAsync();

        using var scope = sp.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var emailService = new CountingEmailService();
        var cache = new InMemoryCache();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["AppUrl"] = "https://hirable.io" })
            .Build();

        var regHandler = new RegisterDeveloperCommandHandler(
            userManager, emailService, db, config, NullLogger<RegisterDeveloperCommandHandler>.Instance, cache);

        var first = await regHandler.Handle(
            new RegisterDeveloperCommand("dev@example.invalid", "StrongPass1!", "Dev", "User"),
            CancellationToken.None);
        var duplicate = await regHandler.Handle(
            new RegisterDeveloperCommand("dev@example.invalid", "StrongPass1!", "Dev", "User"),
            CancellationToken.None);

        // Identical generic response (no 409 enumeration) and only 1 email sent
        Assert.Equal(first.Message, duplicate.Message);
        Assert.Equal(1, emailService.SentCount);

        // Resend within 60s cooldown is throttled
        var resendHandler = new ResendConfirmationEmailCommandHandler(userManager, emailService, config, cache);
        await resendHandler.Handle(new ResendConfirmationEmailCommand("dev@example.invalid"), CancellationToken.None);
        Assert.Equal(1, emailService.SentCount);
    }

    private sealed class FakeCurrentUser(Guid userId, bool emailConfirmed) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public string? Email => "dev@example.invalid";
        public bool EmailConfirmed => emailConfirmed;
        public IReadOnlyList<string> Roles => ["Developer"];
        public bool IsAuthenticated => true;
        public bool IsInRole(string role) => Roles.Contains(role);
    }

    private sealed class InMemoryCache : ICacheService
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

    private sealed class FakeAiService : IAiInterviewService
    {
        public int EvaluateCalls { get; private set; }
        public Task<string> GenerateOpeningQuestionAsync(string r, string d, IReadOnlyList<string> f, CancellationToken ct = default)
            => Task.FromResult("Opening?");
        public Task<string> GenerateFollowUpAsync(string r, string d, IReadOnlyList<AiInterviewTurnInput> h, CancellationToken ct = default)
            => Task.FromResult("FollowUp?");
        public Task<AiInterviewEvaluation> EvaluateInterviewAsync(string r, string d, IReadOnlyList<AiInterviewTurnInput> h, CancellationToken ct = default)
        {
            EvaluateCalls++;
            return Task.FromResult(new AiInterviewEvaluation(80, "Job Ready", "Solid", ["S"], ["W"], ["R"]));
        }
    }

    private sealed class ThrowingAiService : IAiInterviewService
    {
        public Task<string> GenerateOpeningQuestionAsync(string r, string d, IReadOnlyList<string> f, CancellationToken ct = default)
            => throw new InvalidOperationException("Gemini unavailable");
        public Task<string> GenerateFollowUpAsync(string r, string d, IReadOnlyList<AiInterviewTurnInput> h, CancellationToken ct = default)
            => throw new InvalidOperationException("Gemini unavailable");
        public Task<AiInterviewEvaluation> EvaluateInterviewAsync(string r, string d, IReadOnlyList<AiInterviewTurnInput> h, CancellationToken ct = default)
            => throw new InvalidOperationException("Gemini unavailable");
    }

    private sealed class CountingEmailService : IEmailService
    {
        public int SentCount { get; private set; }
        public Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
        {
            SentCount++;
            return Task.CompletedTask;
        }
    }
}
