using Hirable.Application.Exams.Commands;
using Xunit;

namespace Hirable.UnitTests;

public class PlacementExamTests
{
    private readonly StartPlacementExamCommandValidator _validator = new();

    [Fact]
    public void Validator_EmptySkillIds_Fails()
    {
        var result = _validator.Validate(new StartPlacementExamCommand([]));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_MoreThanTenDistinctSkills_Fails()
    {
        var ids = Enumerable.Range(1, 11).ToList();
        var result = _validator.Validate(new StartPlacementExamCommand(ids));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_NonPositiveSkillId_Fails()
    {
        var result = _validator.Validate(new StartPlacementExamCommand([1, 0]));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_ValidSkillIds_Passes()
    {
        var result = _validator.Validate(new StartPlacementExamCommand([1, 2, 3]));

        Assert.True(result.IsValid);
    }
}
