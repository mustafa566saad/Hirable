using Hirable.Application.Common.Configuration;
using Xunit;

namespace Hirable.UnitTests;

public class FeatureFlagsTests
{
    [Fact]
    public void Defaults_DisableV2Features()
    {
        var options = new FeatureFlagsOptions();

        Assert.False(options.IsEnabled(FeatureFlag.B2B));
        Assert.False(options.IsEnabled(FeatureFlag.Proctoring));
    }

    [Theory]
    [InlineData(true, false, FeatureFlag.B2B, true)]
    [InlineData(true, false, FeatureFlag.Proctoring, false)]
    [InlineData(false, true, FeatureFlag.B2B, false)]
    [InlineData(false, true, FeatureFlag.Proctoring, true)]
    public void IsEnabled_ReturnsConfiguredFlagState(
        bool enableB2B,
        bool enableProctoring,
        FeatureFlag flag,
        bool expected)
    {
        var options = new FeatureFlagsOptions
        {
            EnableB2B = enableB2B,
            EnableProctoring = enableProctoring
        };

        Assert.Equal(expected, options.IsEnabled(flag));
    }
}
