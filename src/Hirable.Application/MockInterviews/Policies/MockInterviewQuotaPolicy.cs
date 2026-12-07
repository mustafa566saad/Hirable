using Hirable.Application.Common.Exceptions;

namespace Hirable.Application.MockInterviews.Policies;

/// <summary>
/// Enforces the monthly free mock interview quota to protect AI API costs in V1.
/// </summary>
public static class MockInterviewQuotaPolicy
{
    public static void EnsureWithinMonthlyQuota(
        int sessionsUsedThisMonth,
        int monthlyFreeQuota,
        DateTimeOffset now)
    {
        if (monthlyFreeQuota <= 0)
            return;

        if (sessionsUsedThisMonth >= monthlyFreeQuota)
        {
            var nextRenewal = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero).AddMonths(1);
            throw new BusinessRuleException(
                $"Monthly mock interview quota ({monthlyFreeQuota}) reached. Your quota renews on {nextRenewal:yyyy-MM-dd}.");
        }
    }
}
