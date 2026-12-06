using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The PR language, the examples mode and the dictionary names of a team folder: branches no acceptance criterion of
/// stories #32 and #16 reaches (teamcontext.md § Value objects). Port of TeamConfigurationTest.java.
/// </summary>
public sealed class TeamConfigurationTests
{
    [Theory]
    [InlineData("fr")]
    [InlineData("en")]
    public void ThePullRequestLanguageIsFrenchOrEnglish(string code) =>
        Assert.Equal(code, PullRequestLanguage.Configured(code).Code);

    [Fact]
    public void ThePullRequestLanguageIsEnglishWhenTheConfigurationNamesNone() =>
        Assert.Equal(new PullRequestLanguage("en"), PullRequestLanguage.Configured(null));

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
    public void ADictionaryKeepsItsFileName() => Assert.Equal("iban-fr.csv", new DictionaryName("iban-fr.csv").Value);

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

    [Fact]
    public void TheSeedAGenerationDrawsFromIsRefusedWhenTheConfigurationHasNone()
    {
        var configuration = new TeamConfiguration((Seed?)null, PullRequestLanguage.Configured(null));

        var refusal = Assert.Throws<SeedMissingException>(configuration.GenerationSeed);

        Assert.Equal([".foundry/config.yaml", "seed"], [refusal.File, refusal.Key]);
    }

    [Fact]
    public void TheSeedAGenerationDrawsFromIsTheOneTheConfigurationSets()
    {
        var configuration = new TeamConfiguration(new Seed("4211"), PullRequestLanguage.Configured("en"), ExamplesMode.RequiredOnly);

        Assert.Equal(new Seed("4211"), configuration.GenerationSeed());
        Assert.Equal(new Seed("4211"), configuration.Seed);
        Assert.Equal(ExamplesMode.RequiredOnly, configuration.Examples);
    }
}
