using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.SpaceSettings;

/// <summary>
/// In-memory team folders of the acceptance tests (internal gateway, in-memory by policy): each team space's
/// <c>config.yaml</c> as a text, no dictionary. The file read on disk is proven by the infrastructure tests.
/// </summary>
internal sealed partial class InMemorySpaceFolder : ITeamFolderFilesGateway
{
    private readonly Dictionary<TeamSpaceId, string> configurations = [];

    public void Configure(TeamSpaceId teamSpaceId, string text) => configurations[teamSpaceId] = text;

    public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
        ValueTask.FromResult<string?>(null);

    public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ConfigurationTextOf(teamSpaceId));

    public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => configurations.GetValueOrDefault(teamSpaceId);

    public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
        throw new DictionaryNotReadableException(dictionary);

    public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadConfiguration(text));

    public static ConfiguredSettings ReadConfiguration(string text)
    {
        var retention = Found(RetentionLines(), text);
        return new ConfiguredSettings(!text.Contains("\n---", StringComparison.Ordinal), Found(LanguageLine(), text), retention,
            retention is not null && Digits().IsMatch(retention) ? long.Parse(retention, CultureInfo.InvariantCulture) : null);
    }

    private static string? Found(Regex pattern, string text)
    {
        var matcher = pattern.Match(text);
        return matcher.Success ? matcher.Groups[1].Value : null;
    }

    /// <summary>A configuration this double holds is never unreadable.</summary>
    public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<bool>(false);

    /// <summary>No memory file.</summary>
    public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
        ValueTask.FromResult<string?>(null);

    [GeneratedRegex(@"^prLanguage: (\S+)\r?$", RegexOptions.Multiline)]
    private static partial Regex LanguageLine();

    [GeneratedRegex(@"^traffic:\r?\n  retentionDays: (\S+)\r?$", RegexOptions.Multiline)]
    private static partial Regex RetentionLines();

    [GeneratedRegex(@"\A[0-9]+\z")]
    private static partial Regex Digits();
}
