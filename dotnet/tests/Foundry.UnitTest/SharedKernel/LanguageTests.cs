using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>Port of LanguageTest.java, plus the choice among a person's preferred languages.</summary>
public sealed class LanguageTests
{
    [Fact]
    public void EachLanguageHasTheTagOfItsMessageFile()
    {
        Assert.Equal("fr", Language.French.Tag);
        Assert.Equal("en", Language.English.Tag);
    }

    [Theory]
    [InlineData("fr-FR", "fr")]
    [InlineData(" EN-gb ", "en")]
    [InlineData("de", "en")]
    public void TakesTheFirstSupportedLanguageAndEnglishOtherwise(string tag, string expected) =>
        Assert.Equal(expected, Language.PreferredAmong([tag]).Tag);

    [Fact]
    public void SkipsTheUnsupportedOnesInTheOrderOfPreference() =>
        Assert.Equal(Language.French, Language.PreferredAmong(["de", "fr", "en"]));
}
