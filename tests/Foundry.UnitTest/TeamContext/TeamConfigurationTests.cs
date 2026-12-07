using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The PR language, the examples mode and the dictionary names of a team folder: branches no acceptance criterion of
/// stories #32 and #16 reaches (teamcontext.md § Value objects).
/// </summary>
public sealed class TeamConfigurationTests
{
    [Theory]
    [InlineData("fr")]
    public void ThePullRequestLanguageIsFrenchOrEnglish(string code) =>
        Assert.Equal(code, PullRequestLanguage.Configured(code).Code);

    [Theory]
    [InlineData("de")]
    [InlineData("FR")]
    [InlineData("")]
    public void AnyOtherPullRequestLanguageIsRefused(string code)
    {
        var refusal = Assert.Throws<PullRequestLanguageNotSupportedException>(() => PullRequestLanguage.Configured(code));

        Assert.Equal(code, refusal.Language);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void ADictionaryHasAName(string? name) => Assert.Throws<ArgumentException>(() => new DictionaryName(name!));

    [Fact]
    public void TheExamplesAreCompleteWhenTheConfigurationNamesNoMode()
    {
        Assert.Equal(ExamplesMode.Complete, ExamplesMode.Configured(null));
        Assert.Equal(
            ExamplesMode.Complete,
            new TeamConfiguration((Seed?)null, PullRequestLanguage.Configured("fr")).Examples);
    }

    [Theory]
    [InlineData("required-only")]
    [InlineData("complete")]
    public void TheExamplesModeIsRequiredOnlyOrComplete(string text) => Assert.Equal(text, ExamplesMode.Configured(text).Text);

    [Theory]
    [InlineData("minimal")]
    [InlineData("COMPLETE")]
    [InlineData("required_only")]
    [InlineData("")]
    public void AnyOtherExamplesModeIsRefused(string text)
    {
        var refusal = Assert.Throws<ExamplesModeNotSupportedException>(() => ExamplesMode.Configured(text));

        Assert.Equal(text, refusal.Mode);
    }
}
