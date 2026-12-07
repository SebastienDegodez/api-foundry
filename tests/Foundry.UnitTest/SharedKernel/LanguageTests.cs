using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>The languages, and the choice among a person's preferred languages.</summary>
public sealed class LanguageTests
{
    [Theory]
    [InlineData("de", "en")]
    public void TakesTheFirstSupportedLanguageAndEnglishOtherwise(string tag, string expected) =>
        Assert.Equal(expected, Language.PreferredAmong([tag]).Tag);

    [Fact]
    public void SkipsTheUnsupportedOnesInTheOrderOfPreference() =>
        Assert.Equal(Language.French, Language.PreferredAmong(["de", "fr", "en"]));
}
