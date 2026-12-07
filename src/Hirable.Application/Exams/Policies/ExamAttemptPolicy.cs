using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Exceptions;

namespace Hirable.Application.Exams.Policies;

/// <summary>
/// Enforces configurable attempt limits and rolling cooldown windows for exams.
/// </summary>
public static class ExamAttemptPolicy
{
    public static void EnsureCanStart(
        IReadOnlyCollection<DateTimeOffset> attemptTimestamps,
        ExamSettingsOptions settings,
        DateTimeOffset now)
    {
        if (settings.MaxAttemptsPerExam <= 0)
            return;

        var windowHours = settings.CooldownHours > 0 ? settings.CooldownHours : 24;
        var windowStart = now.AddHours(-windowHours);

        var attemptsInWindow = attemptTimestamps
            .Where(ts => ts >= windowStart)
            .OrderBy(ts => ts)
            .ToList();

        if (attemptsInWindow.Count >= settings.MaxAttemptsPerExam)
        {
            var nextAvailableAt = attemptsInWindow[0].AddHours(windowHours);
            throw new BusinessRuleException(
                $"Maximum exam attempts ({settings.MaxAttemptsPerExam}) reached. You can retry after {nextAvailableAt:yyyy-MM-dd HH:mm} UTC.");
        }
    }
}
