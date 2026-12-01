namespace Hirable.Application.Common.Configuration;

public sealed class MockInterviewSettingsOptions
{
    public const string SectionName = "MockInterviewSettings";

    /// <summary>Maximum free mock interview sessions allowed per developer per calendar month.</summary>
    public int MonthlyFreeQuota { get; set; } = 3;

    /// <summary>Maximum candidate turns allowed in a single mock interview session.</summary>
    public int MaxTurnsPerSession { get; set; } = 6;

    /// <summary>Maximum output tokens requested from Gemini per turn to control cost.</summary>
    public int MaxOutputTokens { get; set; } = 600;
}
