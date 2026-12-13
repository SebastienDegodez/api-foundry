using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamFolderEditing;

public sealed class IntendedSettingsTests
{
    [Fact]
    public void AConfigurationReadBackWithTheIntendedSettingsIsAsIntended()
    {
        var intended = new IntendedSettings("en", "14");

        Assert.True(intended.ReadBackAs(true, "en", "14"));
    }

    [Fact]
    public void AConfigurationOfSeveralDocumentsIsNotAsIntended()
    {
        var intended = new IntendedSettings("en", "14");

        Assert.False(intended.ReadBackAs(false, "en", "14"));
    }

    [Fact]
    public void AnotherLanguageOrRetentionThanIntendedIsNotAsIntended()
    {
        var intended = new IntendedSettings("en", "14");

        Assert.False(intended.ReadBackAs(true, "fr", "14"));
        Assert.False(intended.ReadBackAs(true, "en", "7"));
        Assert.False(intended.ReadBackAs(true, null, "14"));
    }

    [Fact]
    public void ALanguageLeftOutKeepsTheOneRead()
    {
        var intended = IntendedSettings.Of(null, null, "fr", "14");

        Assert.True(intended.ReadBackAs(true, "fr", "14"));
        Assert.False(intended.ReadBackAs(true, "en", "14"));
    }

    [Fact]
    public void ARetentionLeftOutKeepsTheOneRead()
    {
        var intended = IntendedSettings.Of(new PullRequestLanguage("en"), null, "fr", "14");

        Assert.True(intended.ReadBackAs(true, "en", "14"));
        Assert.False(intended.ReadBackAs(true, "en", "7"));
    }

    [Fact]
    public void ASettingLeftAsItWasHoldsWhenNothingIsSet()
    {
        var intended = new IntendedSettings(null, null);

        Assert.True(intended.ReadBackAs(true, null, null));
        Assert.False(intended.ReadBackAs(true, "en", null));
    }
}
