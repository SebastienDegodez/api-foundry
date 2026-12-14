using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// A <c>config.yaml</c> that exists but cannot be read as the team space's own UTF-8 text (a link out of its folder,
/// other bytes) makes the threshold invalid and allows no automatic acceptance (E4.3, E5.3); deny by default.
/// </summary>
public sealed class AutomaticAcceptanceSettingTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public void TheRuleExistsOnlyWhenAllowedWithAValidThreshold()
    {
        var ninety = new ReviewThreshold(0.90m, true);

        Assert.Equal(new AcceptanceRule(0.90m), new AcceptanceSetting(true, ninety).Rule());
        Assert.Null(new AcceptanceSetting(false, ninety).Rule());
        Assert.Null(new AcceptanceSetting(true, new ReviewThreshold(ninety.Value, false)).Rule());
        Assert.Null(ITeamAcceptanceRules.Denied.Of(Payments).Rule());
    }

    private sealed class Files(string? text, bool unreadable) : ITeamFolderFilesGateway
    {
        public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
            ValueTask.FromResult(DictionaryText(teamSpaceId, dictionary));

        public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => null;

        public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationTextOf(teamSpaceId));

        public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => text;

        public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationUnreadable(teamSpaceId));

        public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => unreadable;

        public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionary(dictionary, text));

        public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) => throw new NotSupportedException();

        public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
            ValueTask.FromResult(MemoryText(teamSpaceId, file));

        public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => null;

        public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadConfiguration(text));

        public ConfiguredSettings ReadConfiguration(string text) => ConfiguredSettings.Unread();
    }
}
