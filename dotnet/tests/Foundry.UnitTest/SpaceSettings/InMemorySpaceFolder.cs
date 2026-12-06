using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.SpaceSettings;

/// <summary>
/// In-memory team folders of the acceptance tests (internal gateway, in-memory by policy): each team space's
/// <c>config.yaml</c> as a text, no dictionary. The file read on disk is proven by the infrastructure tests. Port of
/// InMemorySpaceFolder.java.
/// </summary>
internal sealed class InMemorySpaceFolder : ITeamFolderFilesGateway
{
    private static readonly Regex LanguageLine = JavaPattern.Finding(@"(?m)^prLanguage: (\S+)$");
    private static readonly Regex RetentionLines = JavaPattern.Finding("(?m)^traffic:\n  retentionDays: (\\S+)$");
    private static readonly Regex Digits = JavaPattern.Matching(@"\d+");

    private readonly Dictionary<TeamSpaceId, string> configurations = [];

    public void Configure(TeamSpaceId teamSpaceId, string text) => configurations[teamSpaceId] = text;

    public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => null;

    public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => configurations.GetValueOrDefault(teamSpaceId);

    public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) => throw new DictionaryNotReadableException(dictionary);

    public ConfiguredSettings ReadConfiguration(string text)
    {
        var retention = Found(RetentionLines, text);
        return new ConfiguredSettings(!text.Contains("\n---", StringComparison.Ordinal), Found(LanguageLine, text), retention,
            retention is not null && Digits.IsMatch(retention) ? long.Parse(retention, CultureInfo.InvariantCulture) : null);
    }

    private static string? Found(Regex pattern, string text)
    {
        var matcher = pattern.Match(text);
        return matcher.Success ? matcher.Groups[1].Value : null;
    }

    /// <summary>The Java default: a configuration this double holds is never unreadable.</summary>
    public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => false;

    /// <summary>The Java default: no memory file.</summary>
    public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => null;
}
