using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// A <c>config.yaml</c> that exists but cannot be read as the team space's own UTF-8 text (a link out of its folder,
/// other bytes) makes the threshold invalid and allows no automatic acceptance (E4.3, E5.3); deny by default. Port of
/// AutomaticAcceptanceSettingTest.java.
/// </summary>
public sealed class AutomaticAcceptanceSettingTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public void AnUnreadableConfigurationMakesTheThresholdInvalidAndAllowsNothing()
    {
        var unreadable = new Files(null, true);

        var threshold = new RetrieveConfidenceThresholdUseCase(unreadable).Retrieve(Payments);
        var setting = new RetrieveAutomaticAcceptanceUseCase(unreadable).Handle(new RetrieveAutomaticAcceptanceQuery(Payments));

        Assert.False(threshold.Valid);
        Assert.False(setting.Allowed);
    }

    [Fact]
    public void AnAbsentConfigurationAllowsNothingWithAValidDefaultThreshold()
    {
        var setting = new RetrieveAutomaticAcceptanceUseCase(new Files(null, false))
            .Handle(new RetrieveAutomaticAcceptanceQuery(Payments));

        Assert.True(setting.Threshold.Valid);
        Assert.False(setting.Allowed);
    }

    [Fact]
    public void TheRuleExistsOnlyWhenAllowedWithAValidThreshold()
    {
        var ninety = new ReviewThreshold(new BigDecimal("0.90"), true);

        Assert.Equal(new AcceptanceRule(0.90m), new AcceptanceSetting(true, ninety).Rule());
        Assert.Null(new AcceptanceSetting(false, ninety).Rule());
        Assert.Null(new AcceptanceSetting(true, new ReviewThreshold(ninety.Value, false)).Rule());
        Assert.Null(ITeamAcceptanceRules.Denied.Of(Payments).Rule());
    }

    private sealed class Files(string? text, bool unreadable) : ITeamFolderFilesGateway
    {
        public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => null;

        public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => text;

        public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => unreadable;

        public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) => throw new NotSupportedException();

        public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => null;

        public ConfiguredSettings ReadConfiguration(string text) => ConfiguredSettings.Unread();
    }
}
