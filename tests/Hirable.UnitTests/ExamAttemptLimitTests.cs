using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Exams.Policies;
using Xunit;

namespace Hirable.UnitTests;

public class ExamAttemptLimitTests
{
    [Fact]
    public void EnsureCanStart_UnderLimit_AllowsAttempt()
    {
        var now = DateTimeOffset.UtcNow;
        var settings = new ExamSettingsOptions { MaxAttemptsPerExam = 3, CooldownHours = 24 };
        var attempts = new[] { now.AddHours(-5), now.AddHours(-2) };

        ExamAttemptPolicy.EnsureCanStart(attempts, settings, now);
    }

    [Fact]
    public void EnsureCanStart_AtLimitWithinCooldown_ThrowsWithRetryTime()
    {
        var now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        var settings = new ExamSettingsOptions { MaxAttemptsPerExam = 3, CooldownHours = 24 };
        var oldestInWindow = now.AddHours(-10);
        var attempts = new[] { oldestInWindow, now.AddHours(-5), now.AddHours(-1) };

        var ex = Assert.Throws<BusinessRuleException>(
            () => ExamAttemptPolicy.EnsureCanStart(attempts, settings, now));

        Assert.Contains("Maximum exam attempts (3) reached", ex.Message);
        Assert.Contains("2026-12-01 02:00 UTC", ex.Message);
    }

    [Fact]
    public void EnsureCanStart_OldAttemptsOutsideCooldown_AllowsAttempt()
    {
        var now = DateTimeOffset.UtcNow;
        var settings = new ExamSettingsOptions { MaxAttemptsPerExam = 2, CooldownHours = 24 };
        var attempts = new[] { now.AddHours(-30), now.AddHours(-25), now.AddHours(-2) };

        ExamAttemptPolicy.EnsureCanStart(attempts, settings, now);
    }
}
