using FluentValidation.TestHelper;
using Hirable.Application.Catalog.Commands;
using Hirable.Application.Exams.Commands;
using Hirable.Application.Tracks.Commands;
using Hirable.Core.Enums;
using Xunit;

namespace Hirable.UnitTests;

public class ValidationTests
{
    private readonly CreateSkillCommandValidator _skillValidator = new();
    private readonly CreateTrackCommandValidator _trackValidator = new();
    private readonly CreateExamCommandValidator _examValidator = new();
    private readonly CreateQuestionCommandValidator _questionValidator = new();

    [Fact]
    public void CreateSkill_ShouldFail_WhenNameIsEmpty()
    {
        var command = new CreateSkillCommand(1, "");
        var result = _skillValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void CreateSkill_ShouldPass_WhenValid()
    {
        var command = new CreateSkillCommand(1, "C#", "csharp", "General C# programming", null, 2);
        var result = _skillValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CreateTrack_ShouldFail_WhenNameIsEmpty()
    {
        var command = new CreateTrackCommand("");
        var result = _trackValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void CreateExam_ShouldFail_WhenPassingScoreInvalid()
    {
        var command = new CreateExamCommand(1, "Test Exam", null, 30, 150, 10, "Mid");
        var result = _examValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.PassingScorePercent);
    }

    [Fact]
    public void CreateQuestion_MCQ_ShouldRequireAtLeastTwoOptions()
    {
        var command = new CreateQuestionCommand(
            Guid.NewGuid(),
            "What is X?",
            QuestionType.MCQ,
            ["Option A only"],
            "Option A only");

        var result = _questionValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Options);
    }
}
