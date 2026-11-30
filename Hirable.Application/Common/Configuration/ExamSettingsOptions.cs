namespace Hirable.Application.Common.Configuration;

public sealed class ExamSettingsOptions
{
    public const string SectionName = "ExamSettings";

    /// <summary>Maximum number of attempts allowed per exam within the cooldown window.</summary>
    public int MaxAttemptsPerExam { get; set; } = 3;

    /// <summary>Rolling cooldown window in hours before attempts reset.</summary>
    public int CooldownHours { get; set; } = 24;
}
