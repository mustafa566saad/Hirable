namespace Hirable.Application.Common.Configuration;

public enum FeatureFlag
{
    B2B,
    Proctoring
}

public sealed class FeatureFlagsOptions
{
    public const string SectionName = "FeatureFlags";

    public bool EnableB2B { get; set; }
    public bool EnableProctoring { get; set; }

    public bool IsEnabled(FeatureFlag flag) => flag switch
    {
        FeatureFlag.B2B => EnableB2B,
        FeatureFlag.Proctoring => EnableProctoring,
        _ => false
    };
}
