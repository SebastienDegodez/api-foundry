using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The pull request language and the retention of <c>.foundry/config.yaml</c> (PRD §19 Settings, §10), revised without
/// touching any other line (E5.3); a line it would not revise as written is refused. Port of SpaceSettingsTextTest.java.
/// </summary>
public sealed class SpaceSettingsTextTests
{
    private static readonly RetentionDays Fourteen = RetentionDays.Written("14");
    private static readonly PullRequestLanguage English = new("en");

    public static TheoryData<string, string> RevisedRetentions => new()
    {
        { "seed: 1\ntraffic:\n  retentionDays: 30\nai: none\n", "seed: 1\ntraffic:\n  retentionDays: 14\nai: none\n" },
        { "traffic:\r\n  retentionDays: \"30\" # team\r\n", "traffic:\r\n  retentionDays: 14 # team\r\n" },
        { "traffic:\n    enabled: true\nai: none\n", "traffic:\n    retentionDays: 14\n    enabled: true\nai: none\n" },
        { "traffic:\nai: none\n", "traffic:\n  retentionDays: 14\nai: none\n" },
        {
            "traffic:\n  enabled: true\nother:\n  retentionDays: 3\n",
            "traffic:\n  retentionDays: 14\n  enabled: true\nother:\n  retentionDays: 3\n"
        },
        {
            "monitoring:\n  traffic:\n    retentionDays: 3\n",
            "monitoring:\n  traffic:\n    retentionDays: 3\ntraffic:\n  retentionDays: 14\n"
        },
        { "seed: 1\n", "seed: 1\ntraffic:\n  retentionDays: 14\n" },
        { "seed: 1", "seed: 1\ntraffic:\n  retentionDays: 14\n" },
        { "seed: 1\r\n", "seed: 1\r\ntraffic:\r\n  retentionDays: 14\r\n" },
        { "", "traffic:\n  retentionDays: 14\n" },
        { "seed: 1\ntraffic:", "seed: 1\ntraffic:\n  retentionDays: 14\n" },
    };

    [Theory]
    [MemberData(nameof(RevisedRetentions))]
    public void RevisesOnlyTheRetentionLine(string configuration, string revised)
    {
        Assert.Equal(revised, new ConfigurationText(configuration).WithRetention(Fourteen).Value);
    }

    public static TheoryData<string, string> RevisedLanguages => new()
    {
        { "seed: 1\nprLanguage: fr\nai: none\n", "seed: 1\nprLanguage: en\nai: none\n" },
        { "seed: 1\n", "seed: 1\nprLanguage: en\n" },
        { "seed: 1", "seed: 1\nprLanguage: en\n" },
        { "seed: 1\r\n", "seed: 1\r\nprLanguage: en\r\n" },
        { "", "prLanguage: en\n" },
    };

    [Theory]
    [MemberData(nameof(RevisedLanguages))]
    public void RevisesOnlyTheLanguageLine(string configuration, string revised)
    {
        Assert.Equal(revised, new ConfigurationText(configuration).WithLanguage(English).Value);
    }

    [Theory]
    [InlineData("traffic: {retentionDays: 30}\n")]
    public void ATrafficBlockWrittenInlineIsNotEditable(string configuration)
    {
        var inline = new ConfigurationText(configuration);

        var refused = Assert.Throws<SettingNotEditableException>(() => inline.WithRetention(Fourteen));

        Assert.Equal("traffic.retentionDays", refused.Setting);
    }

    [Theory]
    [InlineData("traffic:\n  retentionDays: 30 days\n")]
    [InlineData("traffic:\n  retentionDays: !!int 30\n")]
    [InlineData("traffic:\n  retentionDays: &days 30\n")]
    [InlineData("traffic:\n  retentionDays: '30' extra\n")]
    public void ARetentionLineHoldingMoreThanItsValueAndACommentIsNotEditable(string configuration)
    {
        var text = new ConfigurationText(configuration);

        var refused = Assert.Throws<SettingNotEditableException>(() => text.WithRetention(Fourteen));

        Assert.Equal("traffic.retentionDays", refused.Setting);
    }

    [Theory]
    [InlineData("prLanguage: &l fr\n")]
    [InlineData("prLanguage: !!str fr\n")]
    [InlineData("prLanguage: fr fr\n")]
    public void ALanguageLineHoldingMoreThanItsValueAndACommentIsNotEditable(string configuration)
    {
        var text = new ConfigurationText(configuration);

        var refused = Assert.Throws<SettingNotEditableException>(() => text.WithLanguage(English));

        Assert.Equal("prLanguage", refused.Setting);
    }
}
