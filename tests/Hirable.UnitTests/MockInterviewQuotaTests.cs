using Hirable.Application.Common.Exceptions;
using Hirable.Application.MockInterviews.Commands;
using Hirable.Application.MockInterviews.Policies;
using Xunit;

namespace Hirable.UnitTests;

public class MockInterviewQuotaTests
{
    [Fact]
    public void EnsureWithinMonthlyQuota_UnderLimit_AllowsSession()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

        MockInterviewQuotaPolicy.EnsureWithinMonthlyQuota(sessionsUsedThisMonth: 2, monthlyFreeQuota: 3, now);
    }

    [Fact]
    public void EnsureWithinMonthlyQuota_AtLimit_ThrowsWithNextRenewalDate()
    {
        var now = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

        var ex = Assert.Throws<BusinessRuleException>(
            () => MockInterviewQuotaPolicy.EnsureWithinMonthlyQuota(sessionsUsedThisMonth: 3, monthlyFreeQuota: 3, now));

        Assert.Contains("Monthly mock interview quota (3) reached", ex.Message);
        Assert.Contains("2027-01-01", ex.Message);
    }

    [Fact]
    public void SendInterviewMessageValidator_EmptyMessage_Fails()
    {
        var validator = new SendInterviewMessageCommandValidator();
        var result = validator.Validate(new SendInterviewMessageCommand(Guid.NewGuid(), "   "));

        Assert.False(result.IsValid);
    }
}
