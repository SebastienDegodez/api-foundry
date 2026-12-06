using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>The name of an AI provider a team space chooses (E4.5). Port of AiProviderTest.java.</summary>
public sealed class AiProviderTests
{
    [Theory]
    [InlineData("copilot-cli")]
    [InlineData("openai")]
    [InlineData("a")]
    [InlineData("0local")]
    public void NamesAProviderOfLowerCaseLettersDigitsAndDashes(string name) =>
        Assert.Equal(new AiProvider(name), AiProvider.Named(name));

    [Fact]
    public void NamesAProviderOfFortyCharactersAtMost()
    {
        Assert.Equal(new AiProvider(new string('a', 40)), AiProvider.Named(new string('a', 40)));
        Assert.Null(AiProvider.Named(new string('a', 41)));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("")]
    [InlineData("Copilot")]
    [InlineData("-cli")]
    [InlineData("copilot cli")]
    [InlineData("copilot;rm")]
    [InlineData("../openai")]
    [InlineData("openai\n")]
    public void NamesNoProviderForNoneOrAnyOtherText(string text) => Assert.Null(AiProvider.Named(text));

    [Fact]
    public void NamesNoProviderWithoutText() => Assert.Null(AiProvider.Named(null));

    [Fact]
    public void RefusesAnotherName()
    {
        Assert.Equal(AiProvider.NotAnAiProvider, Assert.Throws<ArgumentException>(() => new AiProvider("Copilot CLI")).Message.Split(" (")[0]);
        Assert.Throws<ArgumentException>(() => new AiProvider(null!));
    }
}
