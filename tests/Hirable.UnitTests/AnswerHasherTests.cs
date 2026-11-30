using Hirable.Application.Common.Security;
using Xunit;

namespace Hirable.UnitTests;

public class AnswerHasherTests
{
    [Fact]
    public void Hash_ShouldProduceDeterministicLowerHexOutput_ForSameQuestion()
    {
        var questionId = Guid.NewGuid();
        var hash1 = AnswerHasher.Hash("using", questionId);
        var hash2 = AnswerHasher.Hash("using", questionId);

        Assert.Equal(hash1, hash2);
        Assert.NotEmpty(hash1);
        Assert.Equal(hash1.ToLowerInvariant(), hash1);
    }

    [Fact]
    public void Hash_ShouldProduceDifferentOutput_ForDifferentQuestions()
    {
        var question1 = Guid.NewGuid();
        var question2 = Guid.NewGuid();

        var hash1 = AnswerHasher.Hash("using", question1);
        var hash2 = AnswerHasher.Hash("using", question2);

        Assert.NotEqual(hash1, hash2);
    }

    [Theory]
    [InlineData("using", "using", true)]
    [InlineData("USING", "using", true)]
    [InlineData("  using  ", "using", true)]
    [InlineData("different", "using", false)]
    [InlineData("", "using", false)]
    [InlineData(null, "using", false)]
    public void Verify_ShouldValidateAnswerIgnoringCaseAndWhitespace(string? submitted, string expectedPlaintext, bool expectedResult)
    {
        var questionId = Guid.NewGuid();
        var expectedHash = AnswerHasher.Hash(expectedPlaintext, questionId);
        var isValid = AnswerHasher.Verify(submitted, expectedHash, questionId);

        Assert.Equal(expectedResult, isValid);
    }

    [Fact]
    public void Verify_ShouldFail_WhenQuestionIdDoesNotMatch()
    {
        var question1 = Guid.NewGuid();
        var question2 = Guid.NewGuid();

        var expectedHash = AnswerHasher.Hash("using", question1);
        var isValid = AnswerHasher.Verify("using", expectedHash, question2);

        Assert.False(isValid);
    }
}
