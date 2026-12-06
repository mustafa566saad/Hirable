using Hirable.Application.Auth.Commands;
using Hirable.Application.Catalog.Commands;
using Hirable.Application.Developers.Commands;
using Hirable.Application.Tracks.Commands;
using Hirable.Core.Enums;
using Xunit;

namespace Hirable.UnitTests;

public class UrlValidationSecurityTests
{
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("file:///etc/passwd")]
    [InlineData("vbscript:msgbox(1)")]
    public void UnsafeUriSchemes_AreRejectedAcrossAllProfileCompanyResourceAndIconValidators(string unsafeUrl)
    {
        var profileValidator = new UpdateDeveloperProfileCommandValidator();
        Assert.False(profileValidator.Validate(
            new UpdateDeveloperProfileCommand("A", "B", null, unsafeUrl, null, null, null, 1, null, null, null, true)).IsValid);

        var resourceValidator = new AddRoadmapResourceCommandValidator();
        Assert.False(resourceValidator.Validate(
            new AddRoadmapResourceCommand(1, "Docs", unsafeUrl, ResourceType.Docs)).IsValid);

        var companyValidator = new RegisterCompanyCommandValidator();
        Assert.False(companyValidator.Validate(
            new RegisterCompanyCommand("hr@co.io", "StrongPass1!", "Acme", unsafeUrl, null, null, null)).IsValid);
        Assert.False(companyValidator.Validate(
            new RegisterCompanyCommand("hr@co.io", "StrongPass1!", "Acme", "https://acme.io", null, null, unsafeUrl)).IsValid);

        Assert.False(new CreateSkillCategoryCommandValidator().Validate(
            new CreateSkillCategoryCommand("Backend", unsafeUrl)).IsValid);
        Assert.False(new UpdateSkillCategoryCommandValidator().Validate(
            new UpdateSkillCategoryCommand(1, "Backend", unsafeUrl)).IsValid);
        Assert.False(new CreateSkillCommandValidator().Validate(
            new CreateSkillCommand(1, "C#", IconUrl: unsafeUrl)).IsValid);
        Assert.False(new UpdateSkillCommandValidator().Validate(
            new UpdateSkillCommand(1, 1, "C#", IconUrl: unsafeUrl)).IsValid);
        Assert.False(new CreateTrackCommandValidator().Validate(
            new CreateTrackCommand("Backend", IconUrl: unsafeUrl)).IsValid);
        Assert.False(new UpdateTrackCommandValidator().Validate(
            new UpdateTrackCommand(1, "Backend", IconUrl: unsafeUrl)).IsValid);
    }

    [Fact]
    public void ValidHttpsUrls_PassAllValidators()
    {
        const string validUrl = "https://cdn.hirable.io/assets/icon.png";

        Assert.True(new UpdateDeveloperProfileCommandValidator().Validate(
            new UpdateDeveloperProfileCommand("A", "B", null, validUrl, null, null, null, 1, null, null, null, true)).IsValid);
        Assert.True(new AddRoadmapResourceCommandValidator().Validate(
            new AddRoadmapResourceCommand(1, "Docs", validUrl, ResourceType.Docs)).IsValid);
        Assert.True(new RegisterCompanyCommandValidator().Validate(
            new RegisterCompanyCommand("hr@co.io", "StrongPass1!", "Acme", validUrl, null, null, validUrl)).IsValid);
        Assert.True(new CreateSkillCategoryCommandValidator().Validate(
            new CreateSkillCategoryCommand("Backend", validUrl)).IsValid);
        Assert.True(new UpdateSkillCategoryCommandValidator().Validate(
            new UpdateSkillCategoryCommand(1, "Backend", validUrl)).IsValid);
        Assert.True(new CreateSkillCommandValidator().Validate(
            new CreateSkillCommand(1, "C#", IconUrl: validUrl)).IsValid);
        Assert.True(new UpdateSkillCommandValidator().Validate(
            new UpdateSkillCommand(1, 1, "C#", IconUrl: validUrl)).IsValid);
        Assert.True(new CreateTrackCommandValidator().Validate(
            new CreateTrackCommand("Backend", IconUrl: validUrl)).IsValid);
        Assert.True(new UpdateTrackCommandValidator().Validate(
            new UpdateTrackCommand(1, "Backend", IconUrl: validUrl)).IsValid);
    }
}
